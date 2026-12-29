// <copyright file="GameController.cs" company="KinsonDigital">
// Copyright (c) KinsonDigital. All rights reserved.
// </copyright>

namespace Velaptor.Input;

using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Runtime.InteropServices;
using Carbonate;
using Silk.NET.SDL;
using Velaptor.Factories;
using Velaptor.NativeInterop.SDL;
using Velaptor.Services;
using Event = Silk.NET.SDL.Event;

/// <summary>
/// Provides functionality for game controllers.
/// </summary>
/// <remarks>
/// On top of buttons, thumb sticks, triggers, and rumble, this class reports the two motion
/// sensors a modern controller carries: the <c>gyro</c>, which says how fast the controller is
/// spinning, and the <c>accelerometer</c>, which says which way gravity is pulling. Those raw
/// values are handed out as <c>GyroX/Y/Z</c> and <c>AccelX/Y/Z</c>. This class also mixes the
/// two together into <c>TiltX/Y/Z</c>: the angle the controller is actually being held at.
/// See <c>UpdateSensorStates()</c> for how that mixing works.
/// </remarks>
internal sealed class GameController : IGameController
{
#pragma warning disable IDE1006 // Naming Styles
#pragma warning disable SA1303 // Const field names should begin with upper-case letter
    private const string iOSSection = "# iOS";
#pragma warning restore SA1303 // Const field names should begin with upper-case letter
#pragma warning restore IDE1006 // Naming Styles
    private const string WindowsSection = "# Windows";
    private const string MacOsSection = "# Mac OS X";
    private const string LinuxSection = "# Linux";
    private const string AndroidSection = "# Android";
    private const float MinStickThreshold = -0.15f;
    private const float MaxStickThreshold = 0.15f;
    private const float DegreesPerRadian = 180f / MathF.PI;
    private const float Gravity = 9.80665f;

    // The size limit for "the controller is being held still".
    //
    // Held still, the accelerometer only ever feels gravity, and gravity pulls with about
    // 9.81 no matter which way the controller is pointed. Shaking, swinging, or rumble
    // vibration get added on top of that pull and change its total size. So as long as the
    // total stays within this much of 9.81, the reading is taken to be pure gravity and its
    // "which way is down" answer is trusted; outside this range the controller is moving and
    // the tilt is left to the gyro alone until it settles again.
    private const float MaxStillDeviation = 1.5f;

    // The point at which gravity stops being useful for one axis - the "blind" angle.
    //
    // The tilt around an axis is read from how gravity splits between the other two axes.
    // If almost none of gravity lands on those two, then all of it is running straight along
    // the axis being measured, and the controller could be turned any amount around it
    // without changing the reading - like looking down a door hinge and trying to tell how
    // far the door is open. Below this fraction of the full 9.81 pull, that axis's
    // correction is skipped and the gyro carries the angle by itself.
    private const float BlindAxisThreshold = 0.3f;

    // How quickly, in seconds, the tilt angle eases back to the truth after drifting or
    // being knocked off.
    //
    // Correction is applied as a slice of the leftover difference each frame instead of one
    // jump, so the angle eases back. This number is roughly how long that easing takes to
    // close about two thirds of the gap, with the remainder trailing off after it. Because
    // each frame's slice is scaled by how long that frame was, the ease feels identical
    // whether the game runs at 30 or 144 frames per second.
    // Smaller = snaps back quickly but looks jittery; larger = smoother but slower to recover.
    private const float CorrectionTau = 0.5f;
    private readonly Dictionary<int, GameCtrlDevice> devices = [];
    private readonly Dictionary<(int DeviceId, ControllerButton Btn), bool> btnStates = [];
    private readonly ControllerButton[] controllerButtons = Enum.GetValues<ControllerButton>();
    private readonly ISdlInvoker sdlInvoker;
    private readonly IPlatform platform;
    private readonly IEmbeddedResourceLoaderService<string> resourceLoaderService;
    private readonly IStopWatchService stopWatchService; // Tracks how long each frame was - the gap between Update() calls.
    private readonly ILoggingService loggingService;
    private readonly IDisposable initUnsubscriber;
    private readonly IDisposable updateUnsubscriber;
    private readonly IDisposable shutDownUnsubscriber;
    private readonly Dictionary<int, GameCtrlThumbStickState> leftGameCtrlThumbstickState = [];
    private readonly Dictionary<int, GameCtrlThumbStickState> rightGameCtrlThumbstickState = [];
    private readonly Dictionary<int, GameCtrlTriggerState> leftGameCtrlTriggerState = [];
    private readonly Dictionary<int, GameCtrlTriggerState> rightGameCtrlTriggerState = [];

    // Holds the rumble intensities for all controllers with values between 0-100
    private readonly Dictionary<int,
    (float LightRumbleIntensity,
    float HeavyRumbleIntensity,
    float LightTimeElapsed,
    float HeavyTimeElapsed)>
        rumbleIntensities = []; // Key = Device/Instance ID
    private readonly Dictionary<int, GameControllerSensor> sensorStates = [];

    // Scratch buffers holding one controller's gyro and accelerometer readings while they are being
    // turned into tilt angles. Reused every frame so no memory is allocated during an update.
    private float[] gyroTempData = new float[3];
    private float[] accelTempData = new float[3];
    private int primaryDeviceId = -1;

    /// <summary>
    /// Initializes a new instance of the <see cref="GameController"/> class.
    /// </summary>
    /// <param name="sdlInvoker">Invokes SDL functions.</param>
    /// <param name="platform">Provides information about the current platform.</param>
    /// <param name="resourceLoaderService">Loads the embedded <c>game-controller-db</c> resource file.</param>
    /// <param name="reactableFactory">Creates reactables for sending and receiving notifications with or without data.</param>
    /// <param name="stopWatchService">Manages timing.</param>
    /// <param name="loggingService">Provides different types of logging services.</param>
    /// <exception cref="ArgumentNullException">n when one of the arguments is a null reference.</exception>
    public GameController(
        ISdlInvoker sdlInvoker,
        IPlatform platform,
        IEmbeddedResourceLoaderService<string> resourceLoaderService,
        IReactableFactory reactableFactory,
        IStopWatchService stopWatchService,
        ILoggingService loggingService)
    {
        ArgumentNullException.ThrowIfNull(sdlInvoker);
        ArgumentNullException.ThrowIfNull(platform);
        ArgumentNullException.ThrowIfNull(resourceLoaderService);
        ArgumentNullException.ThrowIfNull(reactableFactory);
        ArgumentNullException.ThrowIfNull(stopWatchService);
        ArgumentNullException.ThrowIfNull(loggingService);

        this.sdlInvoker = sdlInvoker;
        this.platform = platform;
        this.resourceLoaderService = resourceLoaderService;
        this.stopWatchService = stopWatchService;
        this.loggingService = loggingService;

        var eventsReactable = reactableFactory.CreateNoDataPushReactable();

        this.initUnsubscriber = eventsReactable.CreateNonReceiveOrRespond(
            PushNotifications.WgpuReady,
            Init,
            () => this.initUnsubscriber?.Dispose());

        this.updateUnsubscriber = eventsReactable.CreateNonReceiveOrRespond(
            PushNotifications.Update,
            Update,
            () => this.updateUnsubscriber?.Dispose());

        this.shutDownUnsubscriber = eventsReactable.CreateNonReceiveOrRespond(
            PushNotifications.SystemShuttingDownId,
            Shutdown,
            () => this.shutDownUnsubscriber?.Dispose());

        // Enable rumble for bluetooth PS5 controllers on Windows and macOS.
        // On Linux, PS5 rumble is handled directly, so this is not needed.
        if (this.platform.CurrentPlatform != OSPlatform.Linux)
        {
            this.sdlInvoker.SetHint("SDL_JOYSTICK_HIDAPI_PS5_RUMBLE", "1");
        }
    }

    /// <inheritdoc/>
    public int TotalDevices => this.devices.Count;

    /// <inheritdoc/>
    public FrozenSet<(int Id, string Name)> DeviceIdsAndNames { get; private set; } = [];

    /// <inheritdoc/>
    public string GetDeviceName(int id)
    {
        var exists = DeviceIdsAndNames.Any(d => d.Id == id);

        if (exists)
        {
            var (_, name) = DeviceIdsAndNames.FirstOrDefault(d => d.Id == id);

            return name;
        }

        return string.Empty;
    }

    /// <inheritdoc/>
    public GameControllerState GetPrimaryState() => GetState(this.primaryDeviceId);

    /// <inheritdoc/>
    public GameControllerState GetState(int id)
    {
        var exists = this.devices.TryGetValue(id, out GameCtrlDevice device);

        if (!exists)
        {
            return new GameControllerState
            {
                Name = string.Empty,
                InstanceId = -1,
            };
        }

        var isConnected = this.sdlInvoker.GameControllerGetAttached(device.DevicePtr);
        var sensorState = this.sensorStates.TryGetValue(id, out var s) ? s : default;

        var gameCtrlState = new GameControllerState();
        gameCtrlState = gameCtrlState with
        {
            IsConnected = isConnected,
            InstanceId = id,
            Name = this.devices[id].Name,
            Guid = device.Guid,
            Enabled = device.Enabled,
            HasRumble = device.HasRumble,
            HasSensors = device.HasSensors,
            SensorsEnabled = device.SensorsEnabled,
            Sensor = sensorState,
        };

        if (!gameCtrlState.IsConnected)
        {
            return gameCtrlState;
        }

        // Get the state for all of the buttons
        foreach (((var deviceId, ControllerButton key), var state) in this.btnStates)
        {
            if (deviceId == id)
            {
                // gameCtrlState.ButtonStates[key] = gameCtrlState.Enabled && state;
                gameCtrlState.SetButton(key, gameCtrlState.Enabled && state);
            }
        }

        // Get the state of the thumb sticks
        gameCtrlState.LeftGameCtrlThumbStick = gameCtrlState.Enabled ? this.leftGameCtrlThumbstickState[id] : default;
        gameCtrlState.RightGameCtrlThumbStick = gameCtrlState.Enabled ? this.rightGameCtrlThumbstickState[id] : default;

        // Get the state of the triggers
        gameCtrlState.LeftGameCtrlTrigger = gameCtrlState.Enabled ? this.leftGameCtrlTriggerState[id] : default;
        gameCtrlState.RightGameCtrlTrigger = gameCtrlState.Enabled ? this.rightGameCtrlTriggerState[id] : default;

        // Get the intensity of the rumble
        gameCtrlState.LightRumbleIntensity = gameCtrlState.Enabled ? this.rumbleIntensities[id].LightRumbleIntensity : 0;
        gameCtrlState.HeavyRumbleIntensity = gameCtrlState.Enabled ? this.rumbleIntensities[id].HeavyRumbleIntensity : 0;

        return gameCtrlState;
    }

    /// <inheritdoc/>
    public void EnableAll()
    {
        foreach (var (id, _) in DeviceIdsAndNames)
        {
            SetEnableState(id, true);
        }
    }

    /// <inheritdoc/>
    public void DisableAll()
    {
        foreach (var (id, _) in DeviceIdsAndNames)
        {
            SetEnableState(id, false);
        }
    }

    /// <inheritdoc/>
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

    /// <inheritdoc/>
    public void EnableSensors(int id)
    {
        var exists = this.devices.TryGetValue(id, out GameCtrlDevice device);

        if (!exists)
        {
            return;
        }

        if (!device.HasSensors)
        {
            return;
        }

        // Both sensors are switched on together, never one without the other. The gyro only
        // reports spinning speed, so an angle built from it alone slowly slides off the truth,
        // and the accelerometer is the one sensor that can tell which way is down and slide it
        // back. With no accelerometer there is nothing to double-check the gyro against, so a
        // gyro on its own would just drift forever.
        this.sdlInvoker.GameControllerSetSensorEnabled(device.DevicePtr, SensorType.Gyro, true);
        this.sdlInvoker.GameControllerSetSensorEnabled(device.DevicePtr, SensorType.Accel, true);
        device = device with { SensorsEnabled = true };
        this.devices[id] = device;

        // Start the tilt angles at the pose the controller is being held in right now, read
        // from the accelerometer. Skipping this would make every angle visibly swing up from
        // 0° over the first second, which reads as the game drifting rather than as starting
        // from a default.
        this.sdlInvoker.GameControllerGetSensorData(device.DevicePtr, SensorType.Accel, ref this.accelTempData);

        if (IsDualSense(device))
        {
            RemapSensorAxes(this.accelTempData);
        }

        var ax = this.accelTempData[0];
        var ay = this.accelTempData[1];
        var az = this.accelTempData[2];

        var tiltX = MathF.Atan2(ay, az) * DegreesPerRadian;
        var tiltZ = MathF.Atan2(ax, ay) * DegreesPerRadian;

        this.sensorStates[id] = new GameControllerSensor
        {
            TiltX = ((tiltX % 360f) + 360f) % 360f,
            TiltZ = ((tiltZ % 360f) + 360f) % 360f,
            TiltY = 0f,
        };
    }

    /// <inheritdoc/>
    public void DisableSensors(int id)
    {
        var exists = this.devices.TryGetValue(id, out GameCtrlDevice device);

        if (!exists)
        {
            return;
        }

        if (!device.HasSensors)
        {
            return;
        }

        this.sdlInvoker.GameControllerSetSensorEnabled(device.DevicePtr, SensorType.Gyro, false);
        this.sdlInvoker.GameControllerSetSensorEnabled(device.DevicePtr, SensorType.Accel, false);
        device = device with { SensorsEnabled = false };
        this.devices[id] = device;

        // Zero out the sensor data for the device
        this.sensorStates[id] = default;
    }

    /// <inheritdoc/>
    public void RumbleLight(float intensity) => RumbleLight(intensity, uint.MaxValue);

    /// <inheritdoc/>
    public void RumbleLight(float intensity, uint durationMs)
    {
        var firstEnabledDevice = this.devices.Where(d => d.Value.Enabled).Select(d => (int?)d.Key).FirstOrDefault();

        if (firstEnabledDevice is not null)
        {
            RumbleLight(firstEnabledDevice.Value, intensity, durationMs);
        }
    }

    /// <inheritdoc/>
    public void RumbleLight(int id, float intensity) => RumbleLight(id, intensity, uint.MaxValue);

    /// <inheritdoc/>
    public void RumbleLight(int id, float intensity, uint durationMs)
    {
        if (this.devices.Count <= 0 || !this.devices.Any(d => d.Key == id))
        {
            return;
        }

        if (!this.devices[id].Enabled)
        {
            return;
        }

        if (!this.devices[id].HasRumble)
        {
            return;
        }

        intensity = intensity < 0 ? 0 : intensity;
        intensity = intensity > 100 ? 100 : intensity;

        var intensities = this.rumbleIntensities[id];
        intensities.LightTimeElapsed = durationMs;
        intensities.LightRumbleIntensity = intensity;
        this.rumbleIntensities[id] = intensities;

        // Map the value from 0% to 100% to a value that the low level SDL API understands.
        var heavyIntensity = ToRumbleRaw(intensities.HeavyRumbleIntensity);
        var lightIntensity = ToRumbleRaw(intensities.LightRumbleIntensity);

        this.sdlInvoker.GameControllerRumble(this.devices[id].DevicePtr, heavyIntensity, lightIntensity, durationMs);
    }

    /// <inheritdoc/>
    public void RumbleHeavy(float intensity) => RumbleHeavy(intensity, uint.MaxValue);

    /// <inheritdoc/>
    public void RumbleHeavy(float intensity, uint durationMs)
    {
        var firstEnabledDevice = this.devices.Where(d => d.Value.Enabled).Select(d => (int?)d.Key).FirstOrDefault();

        if (firstEnabledDevice is not null)
        {
            RumbleHeavy(firstEnabledDevice.Value, intensity, durationMs);
        }
    }

    /// <inheritdoc/>
    public void RumbleHeavy(int id, float intensity) => RumbleHeavy(id, intensity, uint.MaxValue);

    /// <inheritdoc/>
    public void RumbleHeavy(int id, float intensity, uint durationMs)
    {
        if (this.devices.Count <= 0 || !this.devices.Any(d => d.Key == id))
        {
            return;
        }

        if (!this.devices[id].Enabled)
        {
            return;
        }

        if (!this.devices[id].HasRumble)
        {
            return;
        }

        intensity = intensity < 0 ? 0 : intensity;
        intensity = intensity > 100 ? 100 : intensity;

        var intensities = this.rumbleIntensities[id];
        intensities.HeavyTimeElapsed = durationMs;
        intensities.HeavyRumbleIntensity = intensity;
        this.rumbleIntensities[id] = intensities;

        // Map the value from 0% to 100% to a value that the low level SDL API understands.
        var heavyIntensity = ToRumbleRaw(intensities.HeavyRumbleIntensity);
        var lightIntensity = ToRumbleRaw(intensities.LightRumbleIntensity);

        this.sdlInvoker.GameControllerRumble(this.devices[id].DevicePtr, heavyIntensity, lightIntensity, durationMs);
    }

    /// <inheritdoc/>
    public void StopLightRumble(int id)
    {
        if (this.devices.Count <= 0)
        {
            this.loggingService.Error($"No controller device id '{id}' exists.");
            return;
        }

        if (!this.devices.TryGetValue(id, out GameCtrlDevice device))
        {
            this.loggingService.Error($"No controller device id '{id}' exists.");

            return;
        }

        if (!device.HasRumble)
        {
            return;
        }

        var intensities = this.rumbleIntensities[id];
        intensities.LightRumbleIntensity = 0;
        this.rumbleIntensities[id] = intensities;

        // Map the value from 0% to 100% to a value that the low level SDL API understands.
        var heavyIntensity = ToRumbleRaw(intensities.HeavyRumbleIntensity);

        this.sdlInvoker.GameControllerRumble(device.DevicePtr, heavyIntensity, 0, 0);
    }

    /// <inheritdoc/>
    public void StopHeavyRumble(int id)
    {
        if (this.devices.Count <= 0)
        {
            this.loggingService.Error($"No controller device id '{id}' exists.");
            return;
        }

        if (!this.devices.TryGetValue(id, out GameCtrlDevice device))
        {
            this.loggingService.Error($"No controller device id '{id}' exists.");

            return;
        }

        if (!device.HasRumble)
        {
            return;
        }

        var intensities = this.rumbleIntensities[id];
        intensities.HeavyRumbleIntensity = 0;
        this.rumbleIntensities[id] = intensities;

        // Map the value from 0% to 100% to a value that the low level SDL API understands.
        var lightIntensity = ToRumbleRaw(intensities.LightRumbleIntensity);

        this.sdlInvoker.GameControllerRumble(device.DevicePtr, 0, lightIntensity, 0);
    }

    /// <inheritdoc/>
    public void StopAllRumble()
    {
        foreach ((var id, GameCtrlDevice _) in this.devices)
        {
            StopAllRumble(id);
        }
    }

    /// <inheritdoc/>
    public void StopAllRumble(int id)
    {
        StopLightRumble(id);
        StopHeavyRumble(id);
    }

    /// <summary>
    /// Converts the given <paramref name="rumblePercentage"/> value to a raw value.
    /// </summary>
    /// <param name="rumblePercentage">The rumble percentage to convert.</param>
    /// <returns>The raw value.</returns>
    /// <remarks>A raw value is the original value 'range' that SDL deals with.</remarks>
    private static ushort ToRumbleRaw(float rumblePercentage) => (ushort)rumblePercentage.MapValue(0f, 100f, 0, ushort.MaxValue);

    /// <summary>
    /// Returns a value indicating whether the given <paramref name="device"/> is the DualSense
    /// build that hands over its sensor values tipped 90 degrees forward, meaning they have to
    /// be tipped back before they mean what SDL says they mean.
    /// </summary>
    /// <param name="device">The device to check.</param>
    /// <returns>True if the device's sensor values need to be tipped back.</returns>
    private static bool IsDualSense(GameCtrlDevice device) =>
        device.Name.Contains("DualSense", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Tips a set of sensor values back into SDL's documented layout, turning the reported
    /// (X, Y, Z) into the standard (X, -Z, Y).
    /// <param name="axes">
    /// The three values to fix, changed where they sit and not replaced: index 0 is X, index 1
    /// is Y, index 2 is Z. X is already in the right place, so only the other two move - they
    /// swap positions and the one landing on Y takes the opposite sign.
    /// </param>
    /// <para>
    /// Workaround: on Linux, the bundled SDL2 (Ultz.Native.SDL 2.32.10 via Silk.NET) hands over
    /// the DualSense's sensor values tipped 90 degrees forward compared to the layout SDL
    /// promises, so they get tipped back before use. Delete this if an SDL update ever reports
    /// AccelY ~= +9.8 for a pad lying flat with its screen facing up.
    /// </para>
    /// </summary>
    private static void RemapSensorAxes(float[] axes) => (axes[1], axes[2]) = (-axes[2], axes[1]);

    /// <summary>
    /// Initializes the game pad events.
    /// </summary>
    private void Init()
    {
        if (this.isSdlInitialized)
        {
            return;
        }

        LoadControllerMappings();

        this.isSdlInitialized = true;

        if (!this.sdlInvoker.Init())
        {
            this.loggingService.Error("Failed to initialize SDL for game controllers.");
        }
    }

    /// <summary>
    /// Loads the controller mappings.
    /// </summary>
    /// <exception cref="PlatformNotSupportedException">Thrown if the platform is not supported.</exception>
    private void LoadControllerMappings()
    {
        var dbData = this.resourceLoaderService.LoadResource("game-controller-db.txt");

        var platformSection = string.Empty;
        var otherSections = new List<string>([AndroidSection, iOSSection]);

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
            throw new PlatformNotSupportedException("The platform is not supported");
        }

        var foundPlatformSection = false;
        var totalMappingsAdded = 0;
        var totalMappingsUpdated = 0;

        foreach (var line in dbData.AsSpan().EnumerateLines())
        {
            if (line.Length <= 0)
            {
                continue;
            }

            var mapping = line.TrimStart();

            // If a command line has been found. This could also be a platform section
            if (mapping.StartsWith("#"))
            {
                foundPlatformSection = mapping.StartsWith(platformSection);
                continue;
            }

            // Move onto the next item if the platform section has not been found
            if (!foundPlatformSection)
            {
                continue;
            }

            var mappingStr = mapping.ToString();

            // If a new section has been detected, we are finished loading the OS specific controller db mappings
            if (otherSections.Any(mappingStr.StartsWith))
            {
                break;
            }

            var loadResult = this.sdlInvoker.GameControllerAddMapping(mappingStr);

            var resultMsg = loadResult switch
            {
                1 => "A new controller mapping has been added.",
                0 => "An existing controller mapping with the same GUID was updated.",
                -1 => "A controller mapping item is malformed which cannot be parsed.",
                _ => string.Empty,
            };

            switch (loadResult)
            {
                case 1:
                    totalMappingsAdded += 1;
                    break;
                case 0:
                    totalMappingsUpdated += 1;
                    break;
                case -1:
                    this.loggingService.Warning(resultMsg);
                    break;
            }
        }

        this.loggingService.DebugWriteLine($"Total Mappings Added: {totalMappingsAdded}");
        this.loggingService.DebugWriteLine($"Total Mappings Updated: {totalMappingsUpdated}");
    }

    private bool isSdlInitialized;

    /// <summary>
    /// Check for controller changes.
    /// </summary>
    private void Update()
    {
        Init();

        if (this.platform.CurrentPlatform != OSPlatform.OSX)
        {
            this.sdlInvoker.PumpEvents();
        }

        ProcessControllerEvents();

        // How long this frame was. The gyro turns that length into "how far it turned", so an
        // unusually long frame - a first frame, a dragged window, a paused debugger - would
        // otherwise jump the tilt angle a huge distance in one go. Clamped to a tenth of a
        // second to keep that impossible.
        var dtMs = (float)this.stopWatchService.Elapsed.TotalMilliseconds;
        var dtSec = (float)this.stopWatchService.Elapsed.TotalSeconds;
        this.stopWatchService.Restart();

        ProcessRumble(dtMs);

        foreach (ControllerButton button in this.controllerButtons)
        {
            foreach (var (instanceId, _) in this.devices)
            {
                var ctrlPtr = this.devices[instanceId].DevicePtr;
                var isButtonDown = this.sdlInvoker.GameControllerGetButton(ctrlPtr, (GameControllerButton)button) == 1;

                var btnStateKey = (Key: instanceId, Btn: button);
                this.btnStates[btnStateKey] = isButtonDown;
            }
        }

        // Collect the data from the axes (sticks and triggers)
        foreach (var (instanceId, _) in this.devices)
        {
            var devicePtr = this.devices[instanceId].DevicePtr;
            var leftXRaw = this.sdlInvoker.GameControllerGetAxis(devicePtr, GameControllerAxis.Leftx);
            var leftYRaw = this.sdlInvoker.GameControllerGetAxis(devicePtr, GameControllerAxis.Lefty);

            var rightXRaw = this.sdlInvoker.GameControllerGetAxis(devicePtr, GameControllerAxis.Rightx);
            var rightYRaw = this.sdlInvoker.GameControllerGetAxis(devicePtr, GameControllerAxis.Righty);

            // Map the value and ensure that values very close to center are not used to reduce sensitivity
            var leftX = ((float)leftXRaw).MapValue(short.MinValue, short.MaxValue, -1f, 1f);
            leftX = leftX is > MinStickThreshold and < MaxStickThreshold ? 0 : leftX;

            // Map the value and ensure that values very close to center are not used to reduce sensitivity
            var leftY = ((float)leftYRaw).MapValue(short.MinValue, short.MaxValue, -1f, 1f);
            leftY = leftY is > MinStickThreshold and < MaxStickThreshold ? 0 : leftY;

            // Map the value and ensure that values very close to center are not used to reduce sensitivity
            var rightX = ((float)rightXRaw).MapValue(short.MinValue, short.MaxValue, -1f, 1f);
            rightX = rightX is > MinStickThreshold and < MaxStickThreshold ? 0 : rightX;

            // Map the value and ensure that values very close to center are not used to reduce sensitivity
            var rightY = ((float)rightYRaw).MapValue(short.MinValue, short.MaxValue, -1f, 1f);
            rightY = rightY is > MinStickThreshold and < MaxStickThreshold ? 0 : rightY;

            var leftAngleRadians = MathF.Atan2(leftY, leftX); // 0 = top, CW positive
            var leftPos = MathF.Min(1f, MathF.Sqrt((leftX * leftX) + (leftY * leftY)));

            var rightAngleRadians = MathF.Atan2(rightY, rightX);
            var rightPos = MathF.Min(1f, MathF.Sqrt((rightX * rightX) + (rightY * rightY)));

            this.leftGameCtrlThumbstickState[instanceId] = new GameCtrlThumbStickState
            {
                XRaw = leftXRaw,
                YRaw = leftYRaw,
                X = leftX,
                Y = leftY,
                Direction = leftAngleRadians,
                Position = leftPos,
                IsLeftStick = true,
                IsRightStick = false,
            };

            this.rightGameCtrlThumbstickState[instanceId] = new GameCtrlThumbStickState
            {
                XRaw = rightXRaw,
                YRaw = rightYRaw,
                X = rightX,
                Y = rightY,
                Direction = rightAngleRadians,
                Position = rightPos,
                IsLeftStick = false,
                IsRightStick = true,
            };

            var leftTriggerValueRaw = this.sdlInvoker.GameControllerGetAxis(devicePtr, GameControllerAxis.Triggerleft);
            var rightTriggerValueRaw = this.sdlInvoker.GameControllerGetAxis(devicePtr, GameControllerAxis.Triggerright);

            var leftTriggerValue = ((float)leftTriggerValueRaw).MapValue(0, short.MaxValue, 0f, 1f);
            var rightTriggerValue = ((float)rightTriggerValueRaw).MapValue(0, short.MaxValue, 0f, 1f);

            this.leftGameCtrlTriggerState[instanceId] = new GameCtrlTriggerState
            {
                PositionRaw = leftTriggerValueRaw,
                Position = leftTriggerValue,
                IsLeftTrigger = true,
                IsRightTrigger = false,
            };

            this.rightGameCtrlTriggerState[instanceId] = new GameCtrlTriggerState
            {
                PositionRaw = rightTriggerValueRaw,
                Position = rightTriggerValue,
                IsLeftTrigger = false,
                IsRightTrigger = true,
            };
        }

        // Turn this frame's raw gyro and accelerometer readings into up-to-date tilt angles
        UpdateSensorStates(dtSec);
    }

    /// <summary>
    /// Processes rumble intensity and timeouts.
    /// </summary>
    /// <param name="dtMs">Total time passed this frame in milliseconds.</param>
    private void ProcessRumble(float dtMs)
    {
        // Process all of the rumble intensities
        foreach ((var key, var value) in this.rumbleIntensities)
        {
            var lightIntensity = value.LightRumbleIntensity;
            var heavyIntensity = value.HeavyRumbleIntensity;
            var lightTimeElapsed = value.LightTimeElapsed;
            var heavyTimeElapsed = value.HeavyTimeElapsed;

            if (lightTimeElapsed > 0)
            {
                lightTimeElapsed -= dtMs;
            }

            if (heavyTimeElapsed > 0)
            {
                heavyTimeElapsed -= dtMs;
            }

            if (lightTimeElapsed < 0)
            {
                lightIntensity = 0;
                lightTimeElapsed = 0;

                // If the time elapsed for the heavy rumble is set to expire after the light,
                // we need to make sure to fire off the heavy rumble again to prevent the
                // most recent call's duration from shutting off the heavy.
                if (heavyTimeElapsed > lightTimeElapsed)
                {
                    var heavyIntensityValue = ToRumbleRaw(heavyIntensity);
                    var lightIntensityValue = ToRumbleRaw(lightIntensity);
                    var leftOverHeavyTime = (uint)(heavyTimeElapsed - lightTimeElapsed);

                    var devicePtr = this.devices[key].DevicePtr;
                    this.sdlInvoker.GameControllerRumble(devicePtr, heavyIntensityValue, lightIntensityValue, leftOverHeavyTime);
                }
            }

            if (heavyTimeElapsed < 0)
            {
                heavyIntensity = 0;
                heavyTimeElapsed = 0;

                // If the time elapsed for the light rumble is set to expire after the heavy,
                // we need to make sure to fire off the light rumble again to prevent the
                // most recent call's duration from shutting off the light.
                if (lightTimeElapsed > heavyTimeElapsed)
                {
                    var heavyIntensityValue = ToRumbleRaw(heavyIntensity);
                    var lightIntensityValue = ToRumbleRaw(lightIntensity);

                    var devicePtr = this.devices[key].DevicePtr;
                    this.sdlInvoker.GameControllerRumble(devicePtr, heavyIntensityValue, lightIntensityValue, (uint)lightTimeElapsed);
                }
            }

            this.rumbleIntensities[key] =
                (lightIntensity,
                heavyIntensity,
                lightTimeElapsed,
                heavyTimeElapsed);
        }
    }

    /// <summary>
    /// Reads the gyro and accelerometer once per frame and works out the tilt angles for every
    /// connected controller.
    /// </summary>
    ///
    /// <param name="dtSeconds">Time in seconds since the previous update.</param>
    /// <remarks>
    ///     <para>
    ///         Mixing two weak measurements into one good one is normally called <i>sensor fusion</i>.
    ///         Here the two are the gyro and the accelerometer, and the reason they have to be mixed is
    ///         that neither one can produce a usable angle alone:
    ///     </para>
    ///
    ///     <list type="bullet">
    ///         <item>
    ///             <description>
    ///             The gyro notices motion the instant it happens, but it only reports speed, so the angle
    ///             has to be built by adding up that speed. Its small errors get added along with everything
    ///             else, and the finished angle slowly slides off the truth.
    ///             </description>
    ///         </item>
    ///         <item>
    ///             <description>
    ///             The accelerometer always knows which way is down, so it never slides - but the moment the
    ///             controller is moving its answer is polluted, and for one of the three angles it has no
    ///             answer at all.
    ///             </description>
    ///         </item>
    ///     </list>
    ///
    ///     <para>Each angle is built the same seven steps, and the whole set boils down to three:</para>
    ///     <list type="number">
    ///         <item>
    ///             <description>Move the angle by whatever the gyro felt during this frame.</description>
    ///         </item>
    ///         <item>
    ///              <description>
    ///              If the controller is being held still, find the gap between that angle and the one gravity
    ///              implies.
    ///              </description>
    ///         </item>
    ///         <item>
    ///             <description>
    ///             Close only a slice of that gap this frame, so the angle eases back instead of jumping.
    ///             </description>
    ///         </item>
    ///     </list>
    ///     <para>
    ///     Steps 3 through 6 are skipped whenever gravity cannot be read, which leaves the gyro in
    ///     charge, and for <c>TiltY</c> they never apply at all - see the note on it below.
    ///     </para>
    /// </remarks>
    private void UpdateSensorStates(float dtSeconds)
    {
        // Clamp the value to protect from huge jumps in time due to dragging/resizing
        // a window, GC collections, a paused debugger, etc.
        dtSeconds = Math.Clamp(dtSeconds, 0f, 0.1f);

        foreach (var (instanceId, device) in this.devices)
        {
            var sensorState = this.sensorStates.TryGetValue(instanceId, out var existing)
                ? existing
                : default;

            if (!device.SensorsEnabled)
            {
                continue;
            }

            /* THE TWO RAW READS, TAKEN ONCE PER FRAME
             *
             * Gyro:  how fast the controller is spinning, in radians per second, on each of the
             *        three axes. It reports a speed and never an angle, so an angle has to be
             *        built out of it by adding speed up over time.
             *
             * Accel: how hard the controller is being pushed, in meters per second squared, on
             *        each axis. Held still, the only push there is, is gravity, so the reading
             *        points straight down, measured from the controller's own point of view.
             *        That is what makes it usable as the true angle to compare against.
             */
            this.sdlInvoker.GameControllerGetSensorData(device.DevicePtr, SensorType.Gyro, ref this.gyroTempData);
            this.sdlInvoker.GameControllerGetSensorData(device.DevicePtr, SensorType.Accel, ref this.accelTempData);

            // On the DualSense build that reports its sensors tipped 90 degrees forward, tip both
            // readings back here so every step below sees the axes where SDL says they belong.
            if (IsDualSense(device))
            {
                RemapSensorAxes(this.gyroTempData);
                RemapSensorAxes(this.accelTempData);
            }

            sensorState = sensorState with
            {
                // The untouched readings are kept as well, for games that want spinning speed or raw
                // push instead of an angle.
                GyroX = device.Enabled ? this.gyroTempData[0] : 0,
                GyroY = device.Enabled ? this.gyroTempData[1] : 0,
                GyroZ = device.Enabled ? this.gyroTempData[2] : 0,
                AccelX = device.Enabled ? this.accelTempData[0] : 0,
                AccelY = device.Enabled ? this.accelTempData[1] : 0,
                AccelZ = device.Enabled ? this.accelTempData[2] : 0,

                // Below: the angles mixed out of the two readings above.
                TiltX = device.Enabled ? sensorState.TiltX : 0,
                TiltY = device.Enabled ? sensorState.TiltY : 0,
                TiltZ = device.Enabled ? sensorState.TiltZ : 0,
            };

            // Names for "how much of gravity's pull lands on each axis this frame".
            var ax = sensorState.AccelX;
            var ay = sensorState.AccelY;
            var az = sensorState.AccelZ;

            /* STEP 1 - CAN GRAVITY BE BELIEVED THIS FRAME?
             *
             * Gravity pulls with about 9.81, and tipping the controller only moves that pull
             * between the three axes - it does not change how much of it there is. So adding the
             * three readings up into one total size is a way of asking "is anything else shoving
             * this controller?". A total still near 9.81 means no: the reading is pure gravity and
             * its direction can be trusted. A total that has wandered off means the pad is being
             * shaken, swung, or buzzing, and its "which way is down" answer is wrong right now.
             */
            var accelMagnitude = MathF.Sqrt((ax * ax) + (ay * ay) + (az * az));
            var isStill = MathF.Abs(accelMagnitude - Gravity) < MaxStillDeviation;

            /* STEP 2 - TiltX: add whatever turned during this frame
             *
             * X runs straight across the face of the controller from grip to grip, so turning
             * around X is nodding the trigger edge towards or away from your face.
             * The gyro only reports a speed, and speed times time is distance, so
             *     radians per second, changed to degrees, times seconds since the last frame
             * gives the degrees actually turned during this frame. TiltX is a running total of
             * every frame since the sensors were turned on, so this line just adds its slice.
             */
            sensorState = sensorState with
            {
                TiltX = sensorState.TiltX + (sensorState.GyroX * DegreesPerRadian * dtSeconds),
            };

            /* STEP 3 - ASK GRAVITY WHAT TiltX SHOULD BE
             *
             * Nodding around X tips gravity sideways into the Y and Z axes, so how gravity splits
             * between those two says how far the nod has gone. The line below works out how much
             * of gravity landed on that pair at all, which doubles as the readability check in
             * step 4: with the right grip pointing straight at the floor, gravity runs along X,
             * nothing lands on Y or Z, and nodding changes nothing there.
             */
            var refX = MathF.Sqrt((ay * ay) + (az * az));

            /* STEP 4 - ONLY EASE BACK WHEN GRAVITY CAN ACTUALLY BE READ
             *
             *   isStill - the total stayed near 9.81, so this is gravity and not motion.
             *   refX    - enough gravity landed on Y and Z to be measured from.
             * If either one fails there is nothing dependable to correct toward, so the gyro
             * carries the angle by itself until conditions improve.
             */
            if (isStill && refX > Gravity * BlindAxisThreshold)
            {
                // Atan2 takes the two readings and returns the angle between them in radians,
                // which DegreesPerRadian then changes into the degrees everything else uses.
                var accelTiltX = MathF.Atan2(ay, az) * DegreesPerRadian;

                /* STEP 5 - MEASURE THE GAP THE SHORT WAY ROUND
                 *
                 * Angles come back around to where they started, so 359 and 1 are two apart, not
                 * 358. Plain subtraction would pick the long way and drag the angle backwards
                 * through 180 to get there. Shifting the gap by whole turns until it lands between
                 * -180 and 180 always leaves the shortest path, in whichever direction that is.
                 */
                var errorX = accelTiltX - sensorState.TiltX;
                errorX -= MathF.Round(errorX / 360f) * 360f; // wraps into [-180, 180]

                /* STEP 6 - CLOSE ONLY A SLICE OF THE GAP
                 *
                 * Jumping straight to gravity's answer would make the angle snap and jitter,
                 * because that answer is noisy frame to frame. Taking a slice of the leftover gap
                 * instead lets the angle ease back into place. The slice is this frame's share of
                 * CorrectionTau seconds, so a quick frame moves a little and a slow frame moves
                 * more, which keeps the ease identical at any framerate. Real motion is already
                 * covered by the gyro back in step 2.
                 */
                sensorState = sensorState with
                {
                    TiltX = sensorState.TiltX + (errorX * (dtSeconds / CorrectionTau)),
                };
            }

            /* STEP 7 - FOLD THE ANGLE BACK INTO 0 - 360
             *
             * The running total climbs past 360 while a player keeps spinning one way and dips
             * below zero spinning the other. Folding it into 0 up to 360 leaves a plain heading
             * that nothing downstream has to think about.
             */
            sensorState = sensorState with
            {
                TiltX = ((sensorState.TiltX % 360f) + 360f) % 360f,
            };

            /* TiltZ: the same seven steps for steering-wheel rotation
             *
             * Z sticks straight out of the face towards the player, so turning around Z is
             * twisting the controller like a steering wheel. Twisting that way tips gravity
             * between the X and Y axes instead of Y and Z, and that is the only real difference
             * from TiltX above.
             */
            sensorState = sensorState with
            {
                // step 2
                TiltZ = sensorState.TiltZ + (sensorState.GyroZ * DegreesPerRadian * dtSeconds),
            };

            // How much of gravity landed on X and Y, for the same readability test as step 4.
            var refZ = MathF.Sqrt((ax * ax) + (ay * ay));

            if (isStill && refZ > Gravity * BlindAxisThreshold)
            {
                var accelTiltZ = MathF.Atan2(ax, ay) * DegreesPerRadian; // step 3

                var errorZ = accelTiltZ - sensorState.TiltZ;
                errorZ -= MathF.Round(errorZ / 360f) * 360f; // step 5

                sensorState = sensorState with
                {
                    // step 6
                    TiltZ = sensorState.TiltZ + (errorZ * (dtSeconds / CorrectionTau)),
                };
            }

            sensorState = sensorState with
            {
                // step 7
                TiltZ = ((sensorState.TiltZ % 360f) + 360f) % 360f,
            };

            /* TiltY: gyro only, and it drifts - on purpose, not a bug
             *
             * Y runs from the grips up to the trigger edge, which in every ordinary pose is
             * straight up: the very direction gravity pulls. All of gravity's pull therefore
             * lands on Y with almost none left over for X or Z, so there is no split between
             * axes for it to give away. Worse, twisting the controller about gravity's own
             * direction is something an accelerometer cannot feel however perfectly still it is
             * held. A compass would settle it, and game pads do not carry one.
             *
             * So steps 3 through 6 have nothing to work with here: only the gyro contributes,
             * and the angle slides off the truth the longer it runs. Call EnableSensors to start
             * it back at zero, or treat it as "how much it has twisted" instead of an absolute
             * angle.
             */
            sensorState = sensorState with
            {
                TiltY = sensorState.TiltY + (sensorState.GyroY * DegreesPerRadian * dtSeconds),
            };

            sensorState = sensorState with
            {
                TiltY = ((sensorState.TiltY % 360f) + 360f) % 360f,
            };

            // Hand the readings and angles back so the next frame continues from this total.
            this.sensorStates[instanceId] = sensorState;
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
                    var deviceToAddGuid = this.sdlInvoker.GetGuidFromInstanceId(deviceToAddInstanceId);
                    var devicePtr = this.sdlInvoker.GameControllerOpen(deviceIndex);
                    var deviceName = this.sdlInvoker.GameControllerName(devicePtr);
                    var hasSensors = HasSensors(devicePtr);
                    var hasRumble = this.sdlInvoker.GameControllerHasRumble(devicePtr);
                    var sensorsEnabled = SensorsEnabled(devicePtr, hasSensors);

                    var gameCtrlDevice = new GameCtrlDevice
                    {
                        Name = deviceName,
                        Guid = deviceToAddGuid,
                        Enabled = true,
                        DevicePtr = devicePtr,
                        HasSensors = hasSensors,
                        HasRumble = hasRumble,
                        SensorsEnabled = sensorsEnabled,
                    };

                    this.devices.Add(deviceToAddInstanceId, gameCtrlDevice);

                    // If only one device exists, set it as the primary since no other
                    // devices existed before to be the primary.
                    if (this.devices.Count == 1)
                    {
                        this.primaryDeviceId = deviceToAddInstanceId;
                    }

                    // Add all of the button states for this device
                    foreach (var ctrlBtn in this.controllerButtons)
                    {
                        this.btnStates.Add((deviceToAddInstanceId, ctrlBtn), false);
                    }

                    // Create state items for both thumb sticks for the device
                    this.leftGameCtrlThumbstickState.Add(deviceToAddInstanceId, default);
                    this.rightGameCtrlThumbstickState.Add(deviceToAddInstanceId, default);

                    // Create state items for both triggers for the device
                    this.leftGameCtrlTriggerState.Add(deviceToAddInstanceId, default);
                    this.rightGameCtrlTriggerState.Add(deviceToAddInstanceId, default);

                    // Create the state items for the controller rumble
                    this.rumbleIntensities.Add(deviceToAddInstanceId, (0, 0, 0, 0));

                    if (hasSensors)
                    {
                        this.sensorStates.Add(deviceToAddInstanceId, default);
                    }

                    DeviceIdsAndNames = this.devices.Select(d => (d.Key, d.Value.Name)).ToFrozenSet();

                    if (!hasRumble)
                    {
                        this.loggingService.Warning($"The controller device id '{deviceToAddInstanceId}' does not have rumble capability.");
                    }

                    break;
                case EventType.Controllerdeviceremoved:
                    var deviceToRemoveInstanceId = ev.Cdevice.Which;

                    foreach (var btn in this.controllerButtons)
                    {
                        this.btnStates.Remove((deviceToRemoveInstanceId, btn));
                    }

                    // Remove state items for both thumb sticks for the device
                    this.leftGameCtrlThumbstickState.Remove(deviceToRemoveInstanceId);
                    this.rightGameCtrlThumbstickState.Remove(deviceToRemoveInstanceId);

                    // Remove state items for both triggers for the device
                    this.leftGameCtrlTriggerState.Remove(deviceToRemoveInstanceId);
                    this.rightGameCtrlTriggerState.Remove(deviceToRemoveInstanceId);

                    // Remove state items for rumble intensity values
                    this.rumbleIntensities.Remove(deviceToRemoveInstanceId);
                    this.sensorStates.Remove(deviceToRemoveInstanceId);

                    if (this.devices.ContainsKey(deviceToRemoveInstanceId))
                    {
                        this.sdlInvoker.GameControllerClose(this.devices[deviceToRemoveInstanceId].DevicePtr);

                        this.devices.Remove(deviceToRemoveInstanceId);

                        // Only re-pick the primary when the unplugged device IS the primary.
                        // A secondary controller being removed must not move the primary off
                        // of the device the player is actually using.
                        if (deviceToRemoveInstanceId == this.primaryDeviceId)
                        {
                            // Promote the oldest connected controller still present,
                            // or fall back to -1 when none are left.
                            this.primaryDeviceId = this.devices.Count >= 1 ? this.devices.Keys.Min() : -1;
                        }

                        DeviceIdsAndNames = this.devices.Select(d => (d.Key, d.Value.Name)).ToFrozenSet();
                    }

                    break;
            }
        }
    }

    /// <summary>
    /// Returns a value indicating whether or not a device with the given <paramref name="devicePtr"/> sensors.
    /// </summary>
    /// <param name="devicePtr">The pointer to the device.</param>
    /// <returns>True if the device has sensors.</returns>
    private bool HasSensors(nint devicePtr)
    {
        var hasGyro = this.sdlInvoker.GameControllerHasSensor(devicePtr, SensorType.Gyro);
        var hasAccel = this.sdlInvoker.GameControllerHasSensor(devicePtr, SensorType.Accel);

        return hasGyro && hasAccel;
    }

    /// <summary>
    /// Returns a value indicating whether or not a device with the given <paramref name="devicePtr"/> is enabled.
    /// </summary>
    /// <param name="devicePtr">The pointer to the device.</param>
    /// <param name="hasSensors">True if the controller/device has sensors.</param>
    /// <returns>True if the device has sensors and is enabled.</returns>
    /// <remarks>If no sensors exist, then a sensor enable check will not be performed.</remarks>
    private bool SensorsEnabled(nint devicePtr, bool hasSensors)
    {
        if (!hasSensors)
        {
            return false;
        }

        var gyroEnabled = this.sdlInvoker.GameControllerIsSensorEnabled(devicePtr, SensorType.Gyro);
        var accelEnabled = this.sdlInvoker.GameControllerIsSensorEnabled(devicePtr, SensorType.Accel);

        return gyroEnabled && accelEnabled;
    }

    /// <summary>
    /// Shuts down the game controller.
    /// </summary>
    private void Shutdown()
    {
        StopAllRumble();

        foreach (var (_, device) in this.devices)
        {
            this.sdlInvoker.GameControllerClose(device.DevicePtr);
        }

        this.sdlInvoker.QuitSubSystem();
        this.sdlInvoker.Dispose();
    }
}
