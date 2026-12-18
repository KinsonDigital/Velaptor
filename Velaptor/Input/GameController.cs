// <copyright file="GameController.cs" company="KinsonDigital">
// Copyright (c) KinsonDigital. All rights reserved.
// </copyright>

#pragma warning disable SA1129 // Do not use default value type constructor
namespace Velaptor.Input;

using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using Carbonate;
using Factories;
using NativeInterop.SDL;
using Services;
using Silk.NET.SDL;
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
    private const float DegreesPerRadian = 180f / MathF.PI;
    private const float Gravity = 9.81f;

    // When the controller is held still, the accelerometer reads only gravity, which is
    // always about 9.81 m/s^2 no matter how the controller is tilted. Shaking, swinging,
    // or even rumble vibration adds extra acceleration on top of gravity, pushing the
    // magnitude away from 9.81. So the tilt math only trusts the reading as gravity when
    // its magnitude stays within this range of 9.81. Otherwise the controller is moving,
    // and the tilt correction is skipped until it is still again.
    private const float MaxStillDeviation = 1.5f;

    // Tilt around an axis is computed from the two accel components PERPENDICULAR to
    // that axis. When both of those are near zero, that axis is currently aligned with
    // gravity and its tilt angle is unmeasurable (atan2 of noise). Below this fraction
    // of 1g, the correction for that axis is skipped and the gyro carries the angle.
    private const float BlindAxisThreshold = 0.3f;

    // "Tau" (τ) is a time constant, in seconds: it sets how fast the tilt angle pulls
    // itself back to the true gravity angle after drifting or getting knocked off.
    // After tau seconds it has closed about 63% of the gap, and the rest closes
    // exponentially. Each frame applies dt/tau of the remaining error, so the
    // behavior is the same at any framerate. Smaller = snappier but jumpy; larger =
    // smoother but slower to settle.
    private const float CorrectionTau = 0.5f;

    // Key = InstanceID | Tuple = (Ctrl name, Ctrl guid, Ctrl ptr)
    private readonly Dictionary<int, GameCtrlDevice> devices = new();
    private readonly Dictionary<(int deviceId, ControllerButton btn), bool> btnStates = new();
    private readonly ControllerButton[] controllerButtons = Enum.GetValues<ControllerButton>();
    private readonly ISdlInvoker sdlInvoker;
    private readonly IPlatform platform;
    private readonly IEmbeddedResourceLoaderService<string> resourceLoaderService;
    private readonly IDisposable initUnsubscriber;
    private readonly IDisposable updateUnsubscriber;
    private readonly IDisposable shutdownUnsubscriber;
    private readonly Dictionary<int, GameCtrlThumbstickState> leftGameCtrlThumbstickState = new(); // Key = Device/Instance ID
    private readonly Dictionary<int, GameCtrlThumbstickState> rightGameCtrlThumbstickState = new(); // Key = Device/Instance ID
    private readonly Dictionary<int, GameCtrlTriggerState> leftGameCtrlTriggerState = new(); // Key = Device/Instance ID
    private readonly Dictionary<int, GameCtrlTriggerState> rightGameCtrlTriggerState = new(); // Key = Device/Instance ID

    // Holds the rumble intensities for all controllers with values between 0-100
    private readonly Dictionary<int, (float lightRumbleIntensity, float heavyRumbleIntensity)>
        rumbleIntensities = new(); // Key = Device/Instance ID

    private readonly Dictionary<int, GameCtrlSensorState> sensorStates = new(); // Key = Device/Instance ID

    // Measures time between Update() calls. The gyro rate is integrated with this dt.
    private readonly Stopwatch updateTimer = new();

    private FrozenSet<string> nameNames = FrozenSet<string>.Empty;
    private FrozenSet<int> deviceIds = FrozenSet<int>.Empty;

    // Holds gyro and accelerometer data from a controller temporarily just for calculation purposes for
    // a specific device.
    private float[] gyroTempData = new float[3];
    private float[] accelTempData = new float[3];

    /// <summary>
    /// Initializes a new instance of the <see cref="GameController"/> class.
    /// </summary>
    /// <param name="sdlInvoker">Invokes SDL functions.</param>
    /// <param name="platform">Provides information about the current platform.</param>
    /// <param name="resourceLoaderService">Loads the embedded <c>game-controller-db</c> resource file.</param>
    /// <param name="reactableFactory">Creates reactables for sending and receiving notifications with or without data.</param>
    /// <exception cref="ArgumentNullException">Thrown when one of the arguments is a null reference.</exception>
    public GameController(
        ISdlInvoker sdlInvoker,
        IPlatform platform,
        IEmbeddedResourceLoaderService<string> resourceLoaderService,
        IReactableFactory reactableFactory)
    {
        ArgumentNullException.ThrowIfNull(sdlInvoker);
        ArgumentNullException.ThrowIfNull(platform);
        ArgumentNullException.ThrowIfNull(resourceLoaderService);
        ArgumentNullException.ThrowIfNull(reactableFactory);

        this.sdlInvoker = sdlInvoker;
        this.platform = platform;
        this.resourceLoaderService = resourceLoaderService;

        var eventsReactable = reactableFactory.CreateNoDataPushReactable();

        this.initUnsubscriber = eventsReactable.CreateNonReceiveOrRespond(
            PushNotifications.WgpuReady,
            Init,
            () => this.initUnsubscriber?.Dispose());

        this.updateUnsubscriber = eventsReactable.CreateNonReceiveOrRespond(
            PushNotifications.Update,
            Update,
            () => this.updateUnsubscriber?.Dispose());

        this.shutdownUnsubscriber = eventsReactable.CreateNonReceiveOrRespond(
            PushNotifications.SystemShuttingDownId,
            Shutdown,
            () => this.shutdownUnsubscriber?.Dispose());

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
    public uint TotalDevicesAloud { get; set; } = 2;

    /// <inheritdoc/>
    public IReadOnlyCollection<string> ConnectedDeviceNames => this.nameNames;

    /// <inheritdoc/>
    public IReadOnlyCollection<int> ConnectedDeviceIds => this.deviceIds;

    /// <inheritdoc/>
    public GameControllerState GetState()
    {
        var deviceId = this.devices.Keys.DefaultIfEmpty(-1).Min();

        return GetState(deviceId);
    }

    /// <inheritdoc/>
    public GameControllerState GetState(int id)
    {
        // TODO: This needs to change. All we are going to need to do here is to collect the state and
        // simply return.  The state will be populated by the Update() method.
        var exists = this.devices.TryGetValue(id, out GameCtrlDevice device);

        if (!exists)
        {
            // TODO: Do I want to throw and exception if the 'id' parameter does not exist, or do I return this struct below?
            return new GameControllerState
            {
                Enabled = false,
                HasSensors = false,
                SensorsEnabled = false,
                HasRumble = false,
                IsConnected = false,
                InstanceId = -1,
                Guid = Guid.Empty,
            };
        }

        var isConnected = this.sdlInvoker.GameControllerGetAttached(device.DevicePtr);
        var hasRumble = this.sdlInvoker.GameControllerHasRumble(device.DevicePtr);
        var hasGyro = this.sdlInvoker.GameControllerHasSensor(device.DevicePtr, SensorType.Gyro);
        var gyroEnabled = this.sdlInvoker.GameControllerIsSensorEnabled(device.DevicePtr, SensorType.Gyro);
        var hasAccel = this.sdlInvoker.GameControllerHasSensor(device.DevicePtr, SensorType.Accel);
        var accelEnabled = this.sdlInvoker.GameControllerIsSensorEnabled(device.DevicePtr, SensorType.Accel);

        var hasSensors = hasGyro && hasAccel;
        var sensorsEnabled = gyroEnabled && accelEnabled;

        var sensorState = this.sensorStates.TryGetValue(id, out var s) ? s : default;

        var gameCtrlState = new GameControllerState();
        gameCtrlState = gameCtrlState with
        {
            IsConnected = isConnected,
            InstanceId = id,
            Guid = device.Guid,
            Enabled = device.Enabled,
            HasRumble = hasRumble,
            HasSensors = hasSensors,
            SensorsEnabled = hasSensors && sensorsEnabled,
            GyroX = device.Enabled ? sensorState.GyroX : 0,
            GyroY = device.Enabled ? sensorState.GyroY : 0,
            GyroZ = device.Enabled ? sensorState.GyroZ : 0,
            AccelX = device.Enabled ? sensorState.AccelX : 0,
            AccelY = device.Enabled ? sensorState.AccelY : 0,
            AccelZ = device.Enabled ? sensorState.AccelZ : 0,
            TiltX = device.Enabled ? sensorState.TiltX : 0,
            TiltY = device.Enabled ? sensorState.TiltY : 0,
            TiltZ = device.Enabled ? sensorState.TiltZ : 0
        };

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

        gameCtrlState.LeftGameCtrlThumbstick = gameCtrlState.Enabled ? this.leftGameCtrlThumbstickState[id] : default;
        gameCtrlState.RightGameCtrlThumbstick = gameCtrlState.Enabled ? this.rightGameCtrlThumbstickState[id] : default;

        gameCtrlState.LeftGameCtrlTrigger = gameCtrlState.Enabled ? this.leftGameCtrlTriggerState[id] : default;
        gameCtrlState.RightGameCtrlTrigger = gameCtrlState.Enabled ? this.rightGameCtrlTriggerState[id] : default;

        gameCtrlState.LightRumbleIntensity = gameCtrlState.Enabled ? this.rumbleIntensities[id].lightRumbleIntensity : 0;
        gameCtrlState.HeavyRumbleIntensity = gameCtrlState.Enabled ? this.rumbleIntensities[id].heavyRumbleIntensity : 0;

        return gameCtrlState;
    }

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

    public void EnableSensors(int id)
    {
        var exists = this.devices.TryGetValue(id, out GameCtrlDevice device);

        if (!exists)
        {
            return;
        }

        // TODO: Check if the controller has a sensor before enabling it

        // The fusion needs the accelerometer as its absolute reference,
        // so both sensors are enabled together.
        this.sdlInvoker.GameControllerSetSensorEnabled(device.DevicePtr, SensorType.Gyro, true);
        this.sdlInvoker.GameControllerSetSensorEnabled(device.DevicePtr, SensorType.Accel, true);

        // Seed the tilt angles with the current attitude, so the filter starts at
        // truth instead of visibly swinging from 0° to wherever the controller
        // is being held.
        this.sdlInvoker.GameControllerGetSensorData(device.DevicePtr, SensorType.Accel, ref this.accelTempData, this.accelTempData.Length);

        var ax = this.accelTempData[0];
        var ay = this.accelTempData[1];
        var az = this.accelTempData[2];

        var tiltX = MathF.Atan2(ay, az) * DegreesPerRadian;
        var tiltZ = MathF.Atan2(ax, ay) * DegreesPerRadian;

        this.sensorStates[id] = new GameCtrlSensorState
        {
            TiltX = ((tiltX % 360f) + 360f) % 360f,
            TiltZ = ((tiltZ % 360f) + 360f) % 360f,
            TiltY = 0f,
        };
    }

    public void DisableSensors(int id)
    {
        var exists = this.devices.TryGetValue(id, out GameCtrlDevice device);

        if (!exists)
        {
            return;
        }

        // TODO: Check if the controller has a sensor before disabling it

        this.sdlInvoker.GameControllerSetSensorEnabled(device.DevicePtr, SensorType.Gyro, false);
        this.sdlInvoker.GameControllerSetSensorEnabled(device.DevicePtr, SensorType.Accel, false);
    }

    // Rumbles all controllers with the longest duration.
    // Only rumbles the first controller in the device list. Great for single player
    // games that will only ever have one controller plugged in.
    public void RumbleLight(float intensity)
    {
        if (this.devices.Count <= 0 || !this.devices[this.devices.Keys.Min(i => i)].Enabled)
        {
            return;
        }

        RumbleLight(intensity, uint.MaxValue);
    }

    public void RumbleLight(float intensity, uint durationMs)
    {
        if (this.devices.Count <= 0 || !this.devices[this.devices.Keys.Min(i => i)].Enabled)
        {
            return;
        }

        foreach (var value in this.devices)
        {
            RumbleLight(value.Key, intensity, durationMs);
            break;
        }
    }

    public void RumbleLight(int id, float intensity) => RumbleLight(id, intensity, uint.MaxValue);

    // TODO: Check if the id is valid before we check?
    public void RumbleLight(int id, float intensity, uint durationMs)
    {
        if (this.devices.Count <= 0 || !this.devices[this.devices.Keys.Min(i => i)].Enabled)
        {
            return;
        }

        if (!this.sdlInvoker.GameControllerHasRumble(this.devices[id].DevicePtr))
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
        if (this.devices.Count <= 0 || !this.devices[this.devices.Keys.Min(i => i)].Enabled)
        {
            return;
        }

        RumbleHeavy(intensity, uint.MaxValue);
    }

    public void RumbleHeavy(float intensity, uint durationMs)
    {
        if (this.devices.Count <= 0 || !this.devices[this.devices.Keys.Min(i => i)].Enabled)
        {
            return;
        }

        foreach (var value in this.devices)
        {
            RumbleHeavy(value.Key, intensity, durationMs);
            break;
        }
    }

    public void RumbleHeavy(int id, float intensity) => RumbleHeavy(id, intensity, uint.MaxValue);

    public void RumbleHeavy(int id, float intensity, uint durationMs)
    {
        // TODO: Should I throw an exception if the id is not valid?
        if (this.devices.Count <= 0 || !this.devices.ContainsKey(id) || !this.devices[id].Enabled)
        {
            return;
        }

        if (!this.sdlInvoker.GameControllerHasRumble(this.devices[id].DevicePtr))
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

        if (!this.sdlInvoker.GameControllerHasRumble(this.devices[id].DevicePtr))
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

        if (!this.sdlInvoker.GameControllerHasRumble(this.devices[id].DevicePtr))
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

        // Time since the previous Update() call, clamped so a first-frame gap,
        // window drag, or breakpoint cannot over-integrate the gyro.
        var dt = (float)this.updateTimer.Elapsed.TotalSeconds;
        this.updateTimer.Restart();
        dt = Math.Clamp(dt, 0f, 0.1f);

        foreach (ControllerButton button in this.controllerButtons)
        {
            foreach (var (instanceId, _) in this.devices)
            {
                var ctrlPtr = this.devices[instanceId].DevicePtr;
                var isButtonDown = this.sdlInvoker.GameControllerGetButton(ctrlPtr, (GameControllerButton)button) == 1;

                var btnStateKey = (key: instanceId, button);
                this.btnStates[btnStateKey] = isButtonDown;
            }
        }

        // Collect the data from the axes (sticks and triggers)
        foreach (var (instanceId, _) in this.devices)
        {
            var devicePtr = this.devices[instanceId].DevicePtr;
            var leftX = (float)this.sdlInvoker.GameControllerGetAxis(devicePtr, GameControllerAxis.Leftx);
            var leftY = (float)this.sdlInvoker.GameControllerGetAxis(devicePtr, GameControllerAxis.Lefty);

            var rightX = (float)this.sdlInvoker.GameControllerGetAxis(devicePtr, GameControllerAxis.Rightx);
            var rightY = (float)this.sdlInvoker.GameControllerGetAxis(devicePtr, GameControllerAxis.Righty);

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

            var leftTriggerValue = (float)this.sdlInvoker.GameControllerGetAxis(devicePtr, GameControllerAxis.Triggerleft);
            var rightTriggerValue = (float)this.sdlInvoker.GameControllerGetAxis(devicePtr, GameControllerAxis.Triggerright);

            leftTriggerValue = leftTriggerValue.MapValue(0, short.MaxValue, 0f, 1f);
            rightTriggerValue = rightTriggerValue.MapValue(0, short.MaxValue, 0f, 1f);

            this.leftGameCtrlTriggerState[instanceId] = new GameCtrlTriggerState
            {
                Position = leftTriggerValue,
                IsLeftTrigger = true,
                IsRightTrigger = false,
            };

            this.rightGameCtrlTriggerState[instanceId] = new GameCtrlTriggerState
            {
                Position = rightTriggerValue,
                IsLeftTrigger = false,
                IsRightTrigger = true,
            };
        }

        // Calculate all of the gyro, accelerometer, and tilt sensor data
        UpdateSensorStates(dt);
    }

    /// <summary>
    /// Reads the gyro and accelerometer once per frame and computes the raw sensor
    /// values and fused tilt angles for every connected device.
    /// </summary>
    /// <param name="dt">Time since the previous update, in seconds.</param>
    private void UpdateSensorStates(float dt)
    {
        foreach (var (instanceId, device) in this.devices)
        {
            var sensorState = this.sensorStates.TryGetValue(instanceId, out var existing)
                ? existing
                : default;

            var gyroEnabled = this.sdlInvoker.GameControllerIsSensorEnabled(device.DevicePtr, SensorType.Gyro);

            if (!gyroEnabled)
            {
                // Sensors are off: report nothing and park the tilt angles.
                this.sensorStates[instanceId] = default;
                continue;
            }

            /* RAW READS
             *
             * Gyro: angular velocity, radians per second. This is a RATE.
             * Accel: acceleration, meters per second squared. When the controller is
             *        still, this is literally the gravity vector pointing "which way
             *        is down" in the controller's own coordinate frame.
             */
            this.sdlInvoker.GameControllerGetSensorData(device.DevicePtr, SensorType.Gyro, ref this.gyroTempData, this.gyroTempData.Length);
            this.sdlInvoker.GameControllerGetSensorData(device.DevicePtr, SensorType.Accel, ref this.accelTempData, this.accelTempData.Length);

            sensorState.GyroX = this.gyroTempData[0];
            sensorState.GyroY = this.gyroTempData[1];
            sensorState.GyroZ = this.gyroTempData[2];

            sensorState.AccelX = this.accelTempData[0];
            sensorState.AccelY = this.accelTempData[1];
            sensorState.AccelZ = this.accelTempData[2];

            // Shorthands for the accel components.
            var ax = sensorState.AccelX;
            var ay = sensorState.AccelY;
            var az = sensorState.AccelZ;

            /* A pure gravity reading always has magnitude ~9.81 no matter how the
             * controller is tilted (rotating does not change |gravity|). Shaking or
             * swinging adds dynamic acceleration, which changes the magnitude — that
             * is the signal to stop trusting the gravity angle this frame.
             */
            var accelMagnitude = MathF.Sqrt((ax * ax) + (ay * ay) + (az * az));
            var isStill = MathF.Abs(accelMagnitude - Gravity) < MaxStillDeviation;

            /* (1) TiltX: rotation around the X axis
             * Integrate the gyro rate into the angle for this frame:
             *    rad/s * deg-per-rad * seconds = degrees contributed this frame.
             */
            sensorState.TiltX += sensorState.GyroX * DegreesPerRadian * dt;

            /* (2) Absolute angle from gravity: rotating around X moves gravity through
             *     the Y-Z plane, so the tilt is the angle of the gravity vector within
             *     that plane. atan2 returns radians in (-180, 180]; convert to degrees.
             */
            var refX = MathF.Sqrt((ay * ay) + (az * az));

            /* (3) Correct toward gravity, but only when gravity is actually readable:
             *     isStill — magnitude ~9.81 means the reading is pure gravity;
             *     refX    — the Y-Z components must not BOTH be near zero, because
             *               that means the X axis is aligned with gravity right now
             *               and TiltX is physically unmeasurable from the accel data.
             */
            if (isStill && refX > Gravity * BlindAxisThreshold)
            {
                var accelTiltX = MathF.Atan2(ay, az) * DegreesPerRadian;

                // (4) Blend by the SHORTEST angular distance. Naive subtraction would
                //     treat 359° vs 1° as a 358° error instead of the correct 2°.
                var errorX = accelTiltX - sensorState.TiltX;
                errorX -= MathF.Round(errorX / 360f) * 360f; // wraps into [-180, 180]

                /* (5) Apply a small fraction of the error per frame. dt/tau makes the
                 *     pull framerate-independent: the estimate re-locks to gravity
                 *     with a time constant of CorrectionTau seconds, while the gyro
                 *     handles fast motion in between corrections.
                 */
                sensorState.TiltX += errorX * (dt / CorrectionTau);
            }

            // (6) Normalize into [0, 360).
            sensorState.TiltX = ((sensorState.TiltX % 360f) + 360f) % 360f;

            // TiltZ: rotation around the Z axis (identical math, different plane)
            sensorState.TiltZ += sensorState.GyroZ * DegreesPerRadian * dt;

            // Rotating around Z moves gravity through the X-Y plane.
            var refZ = MathF.Sqrt((ax * ax) + (ay * ay));

            if (isStill && refZ > Gravity * BlindAxisThreshold)
            {
                var accelTiltZ = MathF.Atan2(ax, ay) * DegreesPerRadian;

                var errorZ = accelTiltZ - sensorState.TiltZ;
                errorZ -= MathF.Round(errorZ / 360f) * 360f;

                sensorState.TiltZ += errorZ * (dt / CorrectionTau);
            }

            sensorState.TiltZ = ((sensorState.TiltZ % 360f) + 360f) % 360f;

            /* TiltY: rotation around the Y axis
             * In every normal pose (facing you, or lying flat) gravity runs along the
             * Y axis, so the X-Z components are both ~0 and there is no gravity angle
             * to correct with. Gamepads have no magnetometer, so no absolute reference
             * exists at all. This angle can only be integrated from the gyro and WILL
             * drift over time.
             */
            sensorState.TiltY += sensorState.GyroY * DegreesPerRadian * dt;
            sensorState.TiltY = ((sensorState.TiltY % 360f) + 360f) % 360f;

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
                    // If the total devices allowed has already been reached, exit.
                    if (TotalDevices >= TotalDevicesAloud)
                    {
                        continue;
                    }

                    var deviceIndex = ev.Cdevice.Which;
                    var deviceToAddInstanceId = this.sdlInvoker.JoystickGetDeviceInstanceID(deviceIndex);
                    var deviceToAddGuid = new Guid(this.sdlInvoker.GetGuidFromInstanceId(deviceToAddInstanceId));
                    var controllerPtr = this.sdlInvoker.GameControllerOpen(deviceIndex);
                    var deviceName = this.sdlInvoker.GameControllerName(controllerPtr);

                    var gameCtrlDevice = new GameCtrlDevice
                    {
                        Name = deviceName,
                        Guid = deviceToAddGuid,
                        Enabled = true,
                        DevicePtr = controllerPtr,
                    };
                    this.devices.Add(deviceToAddInstanceId, gameCtrlDevice);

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
                    this.rumbleIntensities.Add(deviceToAddInstanceId, (0, 0));
                    this.sensorStates.Add(deviceToAddInstanceId, default);

                    this.nameNames = this.devices.Values.Select(d => d.Name).ToFrozenSet();
                    this.deviceIds = this.devices.Keys.ToFrozenSet();

                    break;
                case EventType.Controllerdeviceremoved:
                    var deviceToRemoveInstanceId = ev.Cdevice.Which;

                    // Remove state items for both thumb sticks for the device
                    this.leftGameCtrlThumbstickState.Remove(deviceToRemoveInstanceId);
                    this.rightGameCtrlThumbstickState.Remove(deviceToRemoveInstanceId);

                    // Remove state items for both triggers for the device
                    this.leftGameCtrlTriggerState.Remove(deviceToRemoveInstanceId);
                    this.rightGameCtrlTriggerState.Remove(deviceToRemoveInstanceId);

                    // Remove state items for rumble intensity values
                    this.rumbleIntensities.Remove(deviceToRemoveInstanceId);
                    this.sensorStates.Remove(deviceToRemoveInstanceId);

                    // TODO: Check if the instance id/dictionary key exist and throw exception if it does not?

                    if (this.devices.ContainsKey(deviceToRemoveInstanceId))
                    {
                        this.sdlInvoker.GameControllerClose(this.devices[deviceToRemoveInstanceId].DevicePtr);
                        this.devices.Remove(deviceToRemoveInstanceId);
                        this.nameNames = this.devices.Values.Select(d => d.Name).ToFrozenSet();
                        this.deviceIds = this.devices.Keys.ToFrozenSet();
                    }

                    break;
            }
        }
    }

    /// <summary>
    /// Shuts down the game controller.
    /// </summary>
    private void Shutdown() => StopAllRumble();
}
