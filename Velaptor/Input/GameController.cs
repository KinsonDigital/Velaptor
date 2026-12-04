// <copyright file="GameController.cs" company="KinsonDigital">
// Copyright (c) KinsonDigital. All rights reserved.
// </copyright>

#pragma warning disable SA1129 // Do not use default value type constructor
#pragma warning disable SA1013
namespace Velaptor.Input;

using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Carbonate;
using Factories;
using NativeInterop.GLFW;
using NativeInterop.SDL;
using Services;
using Silk.NET.Input;
using Silk.NET.SDL;
using Silk.NET.Vulkan;
using Event = Silk.NET.SDL.Event;

/// <summary>
/// Provides functionality for game controllers.
/// </summary>
internal sealed class GameController : IGameController
{
    private const string WindowsSection = "# Windows";
    private const string MacOsSection = "# Mac OS X";
    private const string LinuxSection = "# Linux";
    private const float MinStickThreshold = -0.15f;
    private const float MaxStickThreshold = 0.15f;

    // Key = InstanceID | Tuple = (Ctrl name, Ctrl guid, Ctrl ptr)
    private readonly Dictionary<int, GameCtrlDevice> devices = new ();
    private readonly Dictionary<(int deviceId, ControllerButton btn), bool> btnStates = new ();
    private readonly ControllerButton[] controllerButtons = Enum.GetValues<ControllerButton>();
    private readonly ISdlInvoker sdlInvoker;
    private readonly IPlatform platform;
    private readonly IEmbeddedResourceLoaderService<string> resourceLoaderService;
    private readonly IDisposable initUnsubscriber;
    private readonly IDisposable rescanUnsubscriber;
    private readonly IDisposable shutDownUnsubscriber;
    private readonly INativeInputFactory inputFactory;
    private readonly Dictionary<int, GameCtrlThumbstickState> leftGameCtrlThumbstickState = new (); // Key = Instance ID
    private readonly Dictionary<int, GameCtrlThumbstickState> rightGameCtrlThumbstickState = new (); // Key = Instance ID
    private readonly Dictionary<int, GameCtrlTriggerState> leftGameCtrlTriggerState = new (); // Key = Instance ID
    private readonly Dictionary<int, GameCtrlTriggerState> rightGameCtrlTriggerState = new (); // Key = Instance ID

    // Holds the rumble intensities for all controllers with values between 0-100 
    private readonly Dictionary<int, (float lightRumbleIntensity, float heavyRumbleIntensity)> rumbleIntensities = new (); // Key = Instance ID
    private FrozenSet<string> nameNames = FrozenSet<string>.Empty;
    private FrozenSet<int> deviceIds = FrozenSet<int>.Empty;

    /// <summary>
    /// Initializes a new instance of the <see cref="GameController"/> class.
    /// </summary>
    /// <param name="sdlInvoker">Invokes SDL functions.</param>
    /// <param name="platform">Provides information about the current platform.</param>
    /// <param name="resourceLoaderService">Loads the embedded <c>game-controller-db</c> resource file.</param>
    /// <param name="reactableFactory">Creates reactables for sending and receiving notifications with or without data.</param>
    /// <param name="inputFactory">Creates native input objects.</param>
    /// <exception cref="ArgumentNullException">Thrown when one of the arguments is a null reference.</exception>
    public GameController(
        ISdlInvoker sdlInvoker,
        IPlatform platform,
        IEmbeddedResourceLoaderService<string> resourceLoaderService,
        IReactableFactory reactableFactory,
        INativeInputFactory inputFactory // TODO: I think this is going to go away because this is GLFW
    )
    {
        // TODO: Test null params
        ArgumentNullException.ThrowIfNull(sdlInvoker);
        ArgumentNullException.ThrowIfNull(platform);
        ArgumentNullException.ThrowIfNull(resourceLoaderService);
        ArgumentNullException.ThrowIfNull(reactableFactory);
        ArgumentNullException.ThrowIfNull(inputFactory);

        this.sdlInvoker = sdlInvoker;
        this.platform = platform;
        this.resourceLoaderService = resourceLoaderService;

        var eventsReactable = reactableFactory.CreateNoDataPushReactable();

        this.inputFactory = inputFactory;

        this.initUnsubscriber = eventsReactable.CreateNonReceiveOrRespond(
            PushNotifications.WgpuReady,
            Init,
            () => this.initUnsubscriber?.Dispose());

        this.rescanUnsubscriber = eventsReactable.CreateNonReceiveOrRespond(
            PushNotifications.Update,
            Update,
            () => this.rescanUnsubscriber?.Dispose());

        this.shutDownUnsubscriber = eventsReactable.CreateNonReceiveOrRespond(
            PushNotifications.SystemShuttingDownId,
            ShutDown,
            () => this.shutDownUnsubscriber?.Dispose());
    }

    /// <inheritdoc/>
    public int TotalDevices => this.inputFactory.CreateInput().Gamepads.Where(i => i.IsConnected).ToArray().Length;

    /// <inheritdoc/>
    public IReadOnlyCollection<string> ConnectedDeviceNames => this.nameNames;

    public IReadOnlyCollection<int> ConnectedDeviceIds => this.deviceIds;

    public void EnableAll()
    {
        foreach (var deviceId in this.deviceIds)
        {
            SetEnableState(deviceId, true);
        }
    }

    public void DisableAll()
    {
        foreach (var deviceId in this.deviceIds)
        {
            SetEnableState(deviceId, false);
        }
    }

    public void SetEnableState(int id, bool enabled)
    {
        var exists = this.devices.TryGetValue(id, out GameCtrlDevice device);

        if (!exists)
        {
            return;
        }

        if (!enabled)
        {
            StopAllRumble(id);
        }

        device = device with { Enabled = enabled };
        this.devices[id] = device;
    }

    public bool GetEnableState(int id)
    {
        var exists = this.devices.TryGetValue(id, out GameCtrlDevice device);

        return exists && this.devices[id].Enabled;
    }

    /// <inheritdoc/>
    public GameControllerState GetState() => GetState(0);

    /// <inheritdoc/>
    public GameControllerState GetState(int id)
    {
        // TODO: This needs to change. All we are going to need to do here is to collect the state and
        // simply return.  The state will be populated by the Update() method.
        var exists = this.devices.TryGetValue(id, out GameCtrlDevice device);

        if (!exists)
        {
            // TODO: Do I want to throw and exception if the 'id' parameter does not exist, or do I return this struct below?
            return new GameControllerState { Enabled = false, IsConnected = false, InstanceId = -1, Guid = Guid.Empty };
        }

        // TODO: Store this state as well in the devices list so we don't have to call this in the hot path
        var isConnected = this.sdlInvoker.GameControllerGetAttached(device.DevicePtr);

        var gameCtrlState = new GameControllerState();
        gameCtrlState = gameCtrlState with { Enabled = device.Enabled, IsConnected = isConnected, InstanceId = id, Guid = device.Guid };

        if (!gameCtrlState.IsConnected)
        {
            return gameCtrlState;
        }

        foreach (((var deviceId, ControllerButton key), var state) in this.btnStates)
        {
            if (deviceId == id)
            {
                gameCtrlState.ButtonStates[key] = gameCtrlState.Enabled && state;
            }
        }

        gameCtrlState.InstanceId = id;
        gameCtrlState.Name = this.devices[id].Name;

        gameCtrlState.LightRumbleIntensity = gameCtrlState.Enabled ? this.rumbleIntensities[id].lightRumbleIntensity : 0;
        gameCtrlState.HeavyRumbleIntensity = gameCtrlState.Enabled ? this.rumbleIntensities[id].heavyRumbleIntensity : 0;

        gameCtrlState.LeftGameCtrlThumbstick = gameCtrlState.Enabled ? this.leftGameCtrlThumbstickState[id] : default;
        gameCtrlState.RightGameCtrlThumbstick = gameCtrlState.Enabled ? this.rightGameCtrlThumbstickState[id] : default;

        gameCtrlState.LeftGameCtrlTrigger = gameCtrlState.Enabled ? this.leftGameCtrlTriggerState[id] : default;
        gameCtrlState.RightGameCtrlTrigger = gameCtrlState.Enabled ? this.rightGameCtrlTriggerState[id] : default;

        return gameCtrlState;
    }

    // TODO: Check if the id is valid before we check?
    public bool HasRumble(int id)
    {
        if (this.devices.Count <= 0 && !this.devices.ContainsKey(id))
        {
            return false;
        }

        return this.sdlInvoker.GameControllerHasRumble(this.devices[id].DevicePtr);
    }

    // Rumbles all controllers with the longest duration
    public void RumbleLight(float intensity)
    {
        if (this.devices.Count <= 0 || !this.devices.ContainsKey(0) || !this.devices[0].Enabled)
        {
            return;
        }

        RumbleLight(intensity, uint.MaxValue);
    }

    public void RumbleLight(float intensity, uint durationMs)
    {
        if (this.devices.Count <= 0 || !this.devices.ContainsKey(0) || !this.devices[0].Enabled)
        {
            return;
        }

        foreach (var value in this.devices)
        {
            RumbleLight(value.Key, intensity, durationMs);
            break;
        }
    }

    // TODO: Check if the id is valid before we check?
    public void RumbleLight(int id, float intensity, uint durationMs)
    {
        if (this.devices.Count <= 0 || !this.devices.ContainsKey(0) || !this.devices[0].Enabled)
        {
            return;
        }

        intensity = intensity < 0 ? 0 : intensity;
        intensity = intensity > 100 ? 100 : intensity;

        var intensities = this.rumbleIntensities[id];
        intensities.lightRumbleIntensity = intensity;
        this.rumbleIntensities[id] = intensities;

        // Map the value from 0% to 100% to a value that the low level SDL API understands.
        var heavyIntensity = (ushort)intensities.heavyRumbleIntensity.MapValue(0f, 100f, 0, ushort.MaxValue);
        var lightIntensity = (ushort)intensities.lightRumbleIntensity.MapValue(0f, 100f, 0, ushort.MaxValue);

        this.sdlInvoker.GameControllerRumble(this.devices[id].DevicePtr, heavyIntensity, lightIntensity, durationMs);
    }

    public void RumbleHeavy(float intensity)
    {
        if (this.devices.Count <= 0 || !this.devices.ContainsKey(0) || !this.devices[0].Enabled)
        {
            return;
        }

        RumbleHeavy(intensity, uint.MaxValue);
    }

    public void RumbleHeavy(float intensity, uint durationMs)
    {
        if (this.devices.Count <= 0 || !this.devices.ContainsKey(0) || !this.devices[0].Enabled)
        {
            return;
        }

        foreach (var value in this.devices)
        {
            RumbleHeavy(value.Key, intensity, durationMs);
            break;
        }
    }

    public void RumbleHeavy(int id, float intensity, uint durationMs)
    {
        // TODO: Should I throw an exception if the id is not valid?
        if (this.devices.Count <= 0 || !this.devices.ContainsKey(id) || !this.devices[id].Enabled)
        {
            return;
        }

        intensity = intensity < 0 ? 0 : intensity;
        intensity = intensity > 100 ? 100 : intensity;

        var intensities = this.rumbleIntensities[id];
        intensities.heavyRumbleIntensity = intensity;
        this.rumbleIntensities[id] = intensities;

        // Map the value from 0% to 100% to a value that the low level SDL API understands.
        var heavyIntensity = (ushort)intensities.heavyRumbleIntensity.MapValue(0f, 100f, 0, ushort.MaxValue);
        var lightIntensity = (ushort)intensities.lightRumbleIntensity.MapValue(0f, 100f, 0, ushort.MaxValue);

        this.sdlInvoker.GameControllerRumble(this.devices[id].DevicePtr, heavyIntensity, lightIntensity, durationMs);
    }

    public void StopLightRumble(int id)
    {
        // TODO: Should I throw an exception if the id is not valid?
        if (this.devices.Count <= 0 || !this.devices.ContainsKey(id) || !this.devices[id].Enabled)
        {
            return;
        }

        var intensities = this.rumbleIntensities[id];
        intensities.lightRumbleIntensity = 0;
        this.rumbleIntensities[id] = intensities;

        // Map the value from 0% to 100% to a value that the low level SDL API understands.
        var heavyIntensity = (ushort)intensities.heavyRumbleIntensity.MapValue(0f, 100f, 0, ushort.MaxValue);

        this.sdlInvoker.GameControllerRumble(this.devices[id].DevicePtr, heavyIntensity, 0, 0);
    }

    public void StopHeavyRumble(int id)
    {
        // TODO: Should I throw an exception if the id is not valid?
        if (this.devices.Count <= 0 || !this.devices.ContainsKey(id) || !this.devices[id].Enabled)
        {
            return;
        }

        var intensities = this.rumbleIntensities[id];
        intensities.heavyRumbleIntensity = 0;
        this.rumbleIntensities[id] = intensities;

        // Map the value from 0% to 100% to a value that the low level SDL API understands.
        var lightIntensity = (ushort)intensities.lightRumbleIntensity.MapValue(0f, 100f, 0, ushort.MaxValue);

        this.sdlInvoker.GameControllerRumble(this.devices[id].DevicePtr, 0, lightIntensity, 0);
    }

    // stops rumble for all controllers
    public void StopAllRumble()
    {
        if (this.devices.Count <= 0 || !this.devices.ContainsKey(0) || !this.devices[0].Enabled)
        {
            return;
        }

        foreach ((var id, GameCtrlDevice value) in this.devices)
        {
            StopAllRumble(id);
        }
    }

    // stop rumble for a particular controller
    public void StopAllRumble(int id)
    {
        StopLightRumble(id);
        StopHeavyRumble(id);
    }

    /// <summary>
    /// Initializes the game pad events.
    /// </summary>
    private void Init()
    {
        this.sdlInvoker.Init();
        LoadControllerMappings();

        // return;
        // var totalJoysticks = this.sdlInvoker.NumJoysticks();
        //
        // for (var deviceIndex = 0; deviceIndex < totalJoysticks; deviceIndex++)
        // {
        //     var ctrlPtr = this.sdlInvoker.GameControllerOpen(deviceIndex);
        //     var deviceInstanceId = this.sdlInvoker.JoystickGetDeviceInstanceID(deviceIndex);
        //     var deviceName = this.sdlInvoker.GameControllerName(ctrlPtr);
        //
        //     this.devices.Add(deviceInstanceId, (deviceName, ctrlPtr));
        //
        //     // Add all of the button states for this device
        //     foreach (var ctrlBtn in this.controllerButtons)
        //     {
        //         this.btnStates.Add((deviceId, ctrlBtn), false);
        //     }
        //
        //     // Create state items for both thumbsticks for the device
        //     this.leftGameCtrlThumbstickState.Add(deviceInstanceId, default);
        //     this.rightGameCtrlThumbstickState.Add(deviceInstanceId, default);
        //
        //     // Create state items for both triggers for the device
        //     this.leftGameCtrlTriggerState.Add(deviceInstanceId, default);
        //     this.rightGameCtrlTriggerState.Add(deviceInstanceId, default);
        // }
        //
        // this.nameNames = this.devices.Values.Select(d => d.name).ToFrozenSet();
        // this.deviceIds = this.devices.Keys.ToFrozenSet();
    }

    private void LoadControllerMappings()
    {
        var dbData = this.resourceLoaderService.LoadResource("game-controller-db.txt");

        var platformSection = string.Empty;
        var otherSections = new List<string>();

        if (this.platform.CurrentPlatform == OSPlatform.Windows)
        {
            platformSection = WindowsSection;
            otherSections.Add(MacOsSection);
            otherSections.Add(LinuxSection);
        }
        else if (this.platform.CurrentPlatform == OSPlatform.OSX)
        {
            platformSection = MacOsSection;
            otherSections.Add(WindowsSection);
            otherSections.Add(LinuxSection);
        }
        else if (this.platform.CurrentPlatform == OSPlatform.Linux)
        {
            platformSection = LinuxSection;
            otherSections.Add(MacOsSection);
            otherSections.Add(WindowsSection);
        }
        else
        {
            // TODO: THROW EXCEPTION
        }

        var ifSectionReached = false;

        foreach (var line in dbData.AsSpan().EnumerateLines())
        {
            if (line.Length <= 0)
            {
                continue;
            }

            // If the section has been reached
            if (line.StartsWith(platformSection))
            {
                ifSectionReached = true;
                continue;
            }

            if (!ifSectionReached)
            {
                continue;
            }

            var lineStr = line.ToString();

            // If a new section has been detected, we are finished loading the OS specific
            // controller db mappings
            if (otherSections.Any(lineStr.StartsWith))
            {
                break;
            }

            this.sdlInvoker.GameControllerAddMapping(lineStr);
        }
    }

    /// <summary>
    /// Check for controller changes.
    /// </summary>
    private void Update()
    {
        if (this.platform.CurrentPlatform != OSPlatform.OSX)
        {
            this.sdlInvoker.PumpEvents();
        }

        ProcessControllerEvents();

        foreach (ControllerButton button in this.controllerButtons)
        {
            foreach (var (instanceId, _) in this.devices)
            {
                var ctrlPtr = this.devices[instanceId].DevicePtr;
                var isButtonDown = this.sdlInvoker.GameControllerGetButton(ctrlPtr, (GameControllerButton)button) == 1;

                var btnStateKey = (key: instanceId, button);
                this.btnStates[btnStateKey] = isButtonDown;

                var leftX = (float)this.sdlInvoker.GameControllerGetAxis(ctrlPtr, GameControllerAxis.Leftx);
                var leftY = (float)this.sdlInvoker.GameControllerGetAxis(ctrlPtr, GameControllerAxis.Lefty);

                var rightX = (float)this.sdlInvoker.GameControllerGetAxis(ctrlPtr, GameControllerAxis.Rightx);
                var rightY = (float)this.sdlInvoker.GameControllerGetAxis(ctrlPtr, GameControllerAxis.Righty);

                // Map the value and ensure that values very close to center are not used to reduce sensitivity
                leftX = leftX.MapValue(short.MinValue, short.MaxValue, -1f, 1f);
                leftX = leftX is < MaxStickThreshold and > MinStickThreshold ? 0 : leftX;

                // Map the value and ensure that values very close to center are not used to reduce sensitivity
                leftY = leftY.MapValue(short.MinValue, short.MaxValue, -1f, 1f);
                leftY = leftY is < MaxStickThreshold and > MinStickThreshold ? 0 : leftY;

                // Map the value and ensure that values very close to center are not used to reduce sensitivity
                rightX = rightX.MapValue(short.MinValue, short.MaxValue, -1f, 1f);
                rightX = rightX is < MaxStickThreshold and > MinStickThreshold ? 0 : rightX;

                // Map the value and ensure that values very close to center are not used to reduce sensitivity
                rightY = rightY.MapValue(short.MinValue, short.MaxValue, -1f, 1f);
                rightY = rightY is < MaxStickThreshold and > MinStickThreshold ? 0 : rightY;

                var leftAngleRadians = MathF.Atan2(leftY, leftX); // 0 = top, CW positive
                var leftPos = MathF.Min(1f, MathF.Sqrt((leftX * leftX) + (leftY * leftY)));

                var rightAngleRadians = MathF.Atan2(rightY, rightX);
                var rightPos = MathF.Min(1f, MathF.Sqrt((rightX * rightX) + (rightY * rightY)));

                this.leftGameCtrlThumbstickState[instanceId] = new GameCtrlThumbstickState
                {
                    X = leftX,
                    Y = leftY,
                    Direction = leftAngleRadians,
                    Position = leftPos,
                    IsLeftStick = true,
                    IsRightStick = false,
                };

                this.rightGameCtrlThumbstickState[instanceId] = new GameCtrlThumbstickState
                {
                    X = rightX,
                    Y = rightY,
                    Direction = rightAngleRadians,
                    Position = rightPos,
                    IsLeftStick = false,
                    IsRightStick = true,
                };

                var leftTriggerValue = (float)this.sdlInvoker.GameControllerGetAxis(ctrlPtr, GameControllerAxis.Triggerleft);
                var rightTriggerValue = (float)this.sdlInvoker.GameControllerGetAxis(ctrlPtr, GameControllerAxis.Triggerright);

                leftTriggerValue = leftTriggerValue.MapValue(0, short.MaxValue, 0f, 1f);
                rightTriggerValue = rightTriggerValue.MapValue(0, short.MaxValue, 0f, 1f);

                this.leftGameCtrlTriggerState[instanceId] = new GameCtrlTriggerState
                {
                    Position = leftTriggerValue, IsLeftTrigger = true, IsRightTrigger = false,
                };

                this.rightGameCtrlTriggerState[instanceId] = new GameCtrlTriggerState
                {
                    Position = rightTriggerValue, IsLeftTrigger = false, IsRightTrigger = true,
                };
            }
        }
    }

    private void ProcessControllerEvents()
    {
        Event ev = default;

        // Look for SDL events for connecting and disconnecting controllers
        while (this.sdlInvoker.PollEvent(ref ev) == 1)
        {
            switch ((EventType)ev.Type)
            {
                case EventType.Controllerdeviceadded:
                    var deviceIndex = ev.Cdevice.Which;
                    var deviceToAddInstanceId = this.sdlInvoker.JoystickGetDeviceInstanceID(deviceIndex);
                    var deviceToAddGuid = new Guid(this.sdlInvoker.GetGuidFromInstanceId(deviceToAddInstanceId));
                    var controllerPtr = this.sdlInvoker.GameControllerOpen(deviceIndex);
                    var deviceName = this.sdlInvoker.GameControllerName(controllerPtr);

                    var gameCtrlDevice = new GameCtrlDevice
                    {
                        Name = deviceName, Guid = deviceToAddGuid, Enabled = true, DevicePtr = controllerPtr,
                    };
                    this.devices.Add(deviceToAddInstanceId, gameCtrlDevice);

                    // Add all of the button states for this device
                    foreach (var ctrlBtn in this.controllerButtons)
                    {
                        this.btnStates.Add((deviceToAddInstanceId, ctrlBtn), false);
                    }

                    // Create state items for both thumbsticks for the device
                    this.leftGameCtrlThumbstickState.Add(deviceToAddInstanceId, default);
                    this.rightGameCtrlThumbstickState.Add(deviceToAddInstanceId, default);

                    // Create state items for both triggers for the device
                    this.leftGameCtrlTriggerState.Add(deviceToAddInstanceId, default);
                    this.rightGameCtrlTriggerState.Add(deviceToAddInstanceId, default);

                    // Create the state items for the controller rumble
                    this.rumbleIntensities.Add(deviceToAddInstanceId, (0, 0));

                    this.nameNames = this.devices.Values.Select(d => d.Name).ToFrozenSet();
                    this.deviceIds = this.devices.Keys.ToFrozenSet();

                    break;
                case EventType.Controllerdeviceremoved:
                    var deviceToRemoveInstanceId = ev.Cdevice.Which;

                    // Remove state items for both thumbsticks for the device
                    this.leftGameCtrlThumbstickState.Remove(deviceToRemoveInstanceId);
                    this.rightGameCtrlThumbstickState.Remove(deviceToRemoveInstanceId);

                    // Remove state items for both triggers for the device
                    this.leftGameCtrlTriggerState.Remove(deviceToRemoveInstanceId);
                    this.rightGameCtrlTriggerState.Remove(deviceToRemoveInstanceId);

                    // Remove state items for rumble intensity values
                    this.rumbleIntensities.Remove(deviceToRemoveInstanceId);

                    // TODO: Check if the instanceid/dictionary key exist and throw exception if it does not?

                    this.sdlInvoker.GameControllerClose(this.devices[deviceToRemoveInstanceId].DevicePtr);
                    this.devices.Remove(deviceToRemoveInstanceId);

                    this.nameNames = this.devices.Values.Select(d => d.Name).ToFrozenSet();
                    this.deviceIds = this.devices.Keys.ToFrozenSet();
                    break;
            }
        }
    }

    /// <summary>
    /// Unsubscribes from all of the game pad events.
    /// </summary>
    private void ShutDown()
    {
        // TODO: Need to figure out what to dispose/close.  sdl game controllers im sure.
        // var inputContext = this.inputFactory.CreateInput();

        // foreach (IGamepad gamepad in inputContext.Gamepads)
        // {
        //     gamepad.ButtonDown -= GameCtrl_OnButtonDown;
        //     gamepad.ButtonUp -= GameCtrl_OnButtonUp;
        //     gamepad.ThumbstickMoved -= GameCtrl_OnThumbstickMoved;
        //     gamepad.TriggerMoved -= GameCtrl_OnTriggerMoved;
        // }

        // this.gameCtrlRumble.Dispose();
    }

    /// <summary>
    /// Invoked when a device is connected or disconnected.
    /// </summary>
    private void InputContext_OnConnectionChanged(IInputDevice device, bool isConnected)
    {
        // TODO: This is going to go away
        return;
        // if (device is not IGamepad gamepad)
        // {
        //     return;
        // }
        //
        // var ctrlGuid = this.glfwInvoker.GetJoystickGUID(gamepad.Index);
        //
        // if (isConnected)
        // {
        //     if (gamepad.IsConnected)
        //     {
        //         this.devices.Add(ctrlGuid, gamepad.Name);
        //     }
        //
        //     // Add all of the button states for this device
        //     foreach (var ctrlBtn in this.controllerButtons)
        //     {
        //         this.btnStates.Add((ctrlGuid, ctrlBtn), false);
        //     }
        //
        //     // Create state items for both thumbsticks for the device
        //     this.leftGameCtrlThumbstickState.Add(ctrlGuid, default);
        //     this.rightGameCtrlThumbstickState.Add(ctrlGuid, default);
        //
        //     // Create state items for both triggers for the device
        //     this.leftGameCtrlTriggerState.Add(ctrlGuid, default);
        //     this.rightGameCtrlTriggerState.Add(ctrlGuid, default);
        //
        //     gamepad.ButtonDown += GameCtrl_OnButtonDown;
        //     gamepad.ButtonUp += GameCtrl_OnButtonUp;
        //     gamepad.ThumbstickMoved += GameCtrl_OnThumbstickMoved;
        //     gamepad.TriggerMoved += GameCtrl_OnTriggerMoved;
        // }
        // else
        // {
        //     if (!gamepad.IsConnected)
        //     {
        //         this.devices.Remove(ctrlGuid);
        //     }
        //
        //     gamepad.ButtonDown -= GameCtrl_OnButtonDown;
        //     gamepad.ButtonUp -= GameCtrl_OnButtonUp;
        //     gamepad.ThumbstickMoved -= GameCtrl_OnThumbstickMoved;
        //     gamepad.TriggerMoved -= GameCtrl_OnTriggerMoved;
        //
        //     foreach (var ctrlBtn in this.controllerButtons)
        //     {
        //         if (this.btnStates.ContainsKey((ctrlGuid, ctrlBtn)))
        //         {
        //             this.btnStates.Remove((ctrlGuid, ctrlBtn));
        //         }
        //     }
        //
        //     // Remove state items for both thumbsticks for the device
        //     this.leftGameCtrlThumbstickState.Remove(ctrlGuid);
        //     this.rightGameCtrlThumbstickState.Remove(ctrlGuid);
        //
        //     // Remove state items for both triggers for the device
        //     this.leftGameCtrlTriggerState.Remove(ctrlGuid);
        //     this.rightGameCtrlTriggerState.Remove(ctrlGuid);
        // }
        //
        // // TODO: Call rumble update controllers here
        // this.gameCtrlRumble.UpdateControllers(this.devices.Keys.ToArray());
        //
        // this.nameNames = this.devices.Values.Select(d => d).ToFrozenSet();
        // this.deviceIds = this.devices.Keys.ToFrozenSet();
    }

    /// <summary>
    /// Invoked when the game controller thumbstick states have changed.
    /// </summary>
    // private void GameCtrl_OnThumbstickMoved(IGamepad pad, Thumbstick stick)
    // {
    //     var gameCtrlStickData = new GameCtrlThumbstickState
    //     {
    //         Direction = stick.Direction, Position = stick.Position, X = stick.X, Y = stick.Y,
    //     };
    //
    //     if (pad.LeftThumbstick().Index != stick.Index && pad.RightThumbstick().Index != stick.Index)
    //     {
    //         return;
    //     }
    //
    //     var guid = this.glfwInvoker.GetJoystickGUID(pad.Index);
    //
    //     // If the thumbstick is the left thumbstick
    //     if (pad.LeftThumbstick().Index == stick.Index)
    //     {
    //         this.leftGameCtrlThumbstickState[guid] = gameCtrlStickData with { IsLeftStick = true, IsRightStick = false, };
    //     }
    //
    //     if (pad.RightThumbstick().Index == stick.Index)
    //     {
    //         this.rightGameCtrlThumbstickState[guid] = gameCtrlStickData with { IsRightStick = true, IsLeftStick = false };
    //     }
    // }

    /// <summary>
    /// Invoked when game controller trigger states have changed.
    /// </summary>
    // private void GameCtrl_OnTriggerMoved(IGamepad pad, Trigger trigger)
    // {
    //     var gameCtrlTriggerData = new GameCtrlTriggerState { Position = trigger.Position, };
    //
    //     if (trigger.Index is not (0 or 1))
    //     {
    //         return;
    //     }
    //
    //     var guid = this.glfwInvoker.GetJoystickGUID(pad.Index);
    //
    //     switch (trigger.Index)
    //     {
    //         case 0:
    //             this.leftGameCtrlTriggerState[guid] = gameCtrlTriggerData with { IsLeftTrigger = true, IsRightTrigger = false };
    //             break;
    //         case 1:
    //             this.rightGameCtrlTriggerState[guid] = gameCtrlTriggerData with { IsRightTrigger = true, IsLeftTrigger = false };
    //             break;
    //     }
    // }
}
