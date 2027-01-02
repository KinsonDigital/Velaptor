// <copyright file="GameControllerTests.cs" company="KinsonDigital">
// Copyright (c) KinsonDigital. All rights reserved.
// </copyright>

namespace VelaptorTests.Input;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Carbonate.Core.NonDirectional;
using Carbonate.NonDirectional;
using NSubstitute;
using Shouldly;
using Silk.NET.SDL;
using Velaptor;
using Velaptor.Factories;
using Velaptor.Input;
using Velaptor.NativeInterop.SDL;
using Velaptor.Services;
using Xunit;
using VGameController = Velaptor.Input.GameController;

/// <summary>
/// Tests the <see cref="GameController"/> class.
/// </summary>
public class GameControllerTests
{
    private const int DEVICEINDEX1 = 1;
    private const int DEVICEINSTANCEID1 = 11;
    private const nint DEVICEPTR1 = 123;
    private const string DEVICENAME1 = "Game Controller 1";
    private const int DEVICEINDEX2 = 2;
    private const int DEVICEINSTANCEID2 = 22;
    private const nint DEVICEPTR2 = 456;
    private const int INVALIDDEVICEINSTANCEID = 987;
    private const string DEVICENAME2 = "Game Controller 2";
    private const string DUALSENSENAME = "DualSense Wireless Controller";
    private readonly Guid deviceGuid1 = new("11117b83-b7f2-4d46-b9af-3cd4f645e3ae");
    private readonly Guid deviceGuid2 = new("22221189-85b0-40f0-8f96-ba45b0454d9a");
    private readonly Guid dualSenseGuid = new("03005756-4c05-0000-e60c-000000016800");
    private readonly ISdlInvoker mockSdlInvoker;
    private readonly IPlatform mockPlatform;
    private readonly IEmbeddedResourceLoaderService<string> mockResourceLoaderService;
    private readonly IReactableFactory mockReactableFactory;
    private readonly IStopWatchService mockStopWatch;
    private readonly ILoggingService mockLoggingService;
    private readonly IPushReactable eventsReactable;
    private readonly IDisposable initUnsubscriber;
    private readonly IDisposable updateUnsubscriber;
    private readonly IDisposable shutDownUnsubscriber;
    private readonly Queue<Event> sdlEvents;
    private IReceiveSubscription? initSubscription;
    private IReceiveSubscription? updateSubscription;
    private IReceiveSubscription? shutDownSubscription;

    /// <summary>
    /// Initializes a new instance of the <see cref="GameControllerTests"/> class.
    /// </summary>
    public GameControllerTests()
    {
        this.initUnsubscriber = Substitute.For<IDisposable>();
        this.updateUnsubscriber = Substitute.For<IDisposable>();
        this.shutDownUnsubscriber = Substitute.For<IDisposable>();

        this.eventsReactable = Substitute.For<IPushReactable>();

        this.eventsReactable.Subscribe(Arg.Any<IReceiveSubscription>())
            .Returns(callInfo =>
            {
                var subscription = callInfo.Arg<IReceiveSubscription>();

                if (subscription.Id == PushNotifications.WgpuReady)
                {
                    return this.initUnsubscriber;
                }
                else if (subscription.Id == PushNotifications.Update)
                {
                    return this.updateUnsubscriber;
                }
                else if (subscription.Id == PushNotifications.SystemShuttingDownId)
                {
                    return this.shutDownUnsubscriber;
                }

                throw new Exception($"The ID '{subscription.Id}' is incorrect or not setup for proper testing.");
            });

        this.eventsReactable.When(x => x.Subscribe(Arg.Any<IReceiveSubscription>()))
            .Do(callInfo =>
            {
                var subscription = callInfo.Arg<IReceiveSubscription>();

                if (subscription.Id == PushNotifications.WgpuReady)
                {
                    this.initSubscription = subscription;
                }
                else if (subscription.Id == PushNotifications.Update)
                {
                    this.updateSubscription = subscription;
                }
                else if (subscription.Id == PushNotifications.SystemShuttingDownId)
                {
                    this.shutDownSubscription = subscription;
                }
                else
                {
                    throw new Exception($"The ID '{subscription.Id}' is incorrect or not setup for proper testing.");
                }
            });

        this.mockSdlInvoker = Substitute.For<ISdlInvoker>();
        this.mockSdlInvoker.Init().Returns(true);

        // Mock both controllers to have rumble
        this.mockSdlInvoker.GameControllerHasRumble(DEVICEPTR1).Returns(true);
        this.mockSdlInvoker.GameControllerHasRumble(DEVICEPTR2).Returns(true);

        // Mock both controllers to be connected
        this.mockSdlInvoker.GameControllerGetAttached(DEVICEPTR1).Returns(true);
        this.mockSdlInvoker.GameControllerGetAttached(DEVICEPTR2).Returns(true);

        // Mock both controllers to have gyro and accelerometer sensors
        this.mockSdlInvoker.GameControllerHasSensor(DEVICEPTR1, SensorType.Gyro).Returns(true);
        this.mockSdlInvoker.GameControllerHasSensor(DEVICEPTR1, SensorType.Accel).Returns(true);
        this.mockSdlInvoker.GameControllerHasSensor(DEVICEPTR2, SensorType.Gyro).Returns(true);
        this.mockSdlInvoker.GameControllerHasSensor(DEVICEPTR2, SensorType.Accel).Returns(true);

        // Mock both controllers to have sensors enabled
        this.mockSdlInvoker.GameControllerIsSensorEnabled(DEVICEPTR1, SensorType.Gyro).Returns(true);
        this.mockSdlInvoker.GameControllerIsSensorEnabled(DEVICEPTR1, SensorType.Accel).Returns(true);
        this.mockSdlInvoker.GameControllerIsSensorEnabled(DEVICEPTR2, SensorType.Gyro).Returns(true);
        this.mockSdlInvoker.GameControllerIsSensorEnabled(DEVICEPTR2, SensorType.Accel).Returns(true);

        // Mock the trigger and stick data
        this.mockSdlInvoker.GameControllerGetAxis(DEVICEPTR1, GameControllerAxis.Triggerleft).Returns((short)(short.MaxValue / 4 * 1));
        this.mockSdlInvoker.GameControllerGetAxis(DEVICEPTR1, GameControllerAxis.Triggerright).Returns((short)(short.MaxValue / 4 * 2));
        this.mockSdlInvoker.GameControllerGetAxis(DEVICEPTR1, GameControllerAxis.Leftx).Returns((short)(short.MaxValue / 8 * 2));
        this.mockSdlInvoker.GameControllerGetAxis(DEVICEPTR1, GameControllerAxis.Lefty).Returns((short)(short.MaxValue / 8 * 3));
        this.mockSdlInvoker.GameControllerGetAxis(DEVICEPTR1, GameControllerAxis.Rightx).Returns((short)(short.MaxValue / 8 * 4));
        this.mockSdlInvoker.GameControllerGetAxis(DEVICEPTR1, GameControllerAxis.Righty).Returns((short)(short.MaxValue / 8 * 5));

        this.mockPlatform = Substitute.For<IPlatform>();
        this.mockPlatform.CurrentPlatform.Returns(OSPlatform.Linux);

        this.mockResourceLoaderService = Substitute.For<IEmbeddedResourceLoaderService<string>>();

        this.mockStopWatch = Substitute.For<IStopWatchService>();
        this.mockStopWatch.Elapsed.Returns(TimeSpan.FromSeconds(0.016));

        this.mockLoggingService = Substitute.For<ILoggingService>();

        this.mockReactableFactory = Substitute.For<IReactableFactory>();
        this.mockReactableFactory.CreateNoDataPushReactable().Returns(this.eventsReactable);

        this.sdlEvents = new Queue<Event>();

        MockControllerDevices();
        MockGyroData();
        MockAccelData();
    }

    #region Ctor Tests
    [Fact]
    public void Ctor_WithNullSdlInvokerParam_ThrowsException()
    {
        // Arrange & Act
        var act = () =>
        {
            _ = new VGameController(
                null,
                this.mockPlatform,
                this.mockResourceLoaderService,
                this.mockReactableFactory,
                this.mockStopWatch,
                this.mockLoggingService);
        };

        // Assert
        var exception = act.ShouldThrow<ArgumentNullException>();
        exception.Message.ShouldBe("Value cannot be null. (Parameter 'sdlInvoker')");
    }

    [Fact]
    public void Ctor_WithNullPlatformParam_ThrowsException()
    {
        // Arrange & Act
        var act = () =>
        {
            _ = new VGameController(
                this.mockSdlInvoker,
                null,
                this.mockResourceLoaderService,
                this.mockReactableFactory,
                this.mockStopWatch,
                this.mockLoggingService);
        };

        // Assert
        var exception = act.ShouldThrow<ArgumentNullException>();
        exception.Message.ShouldBe("Value cannot be null. (Parameter 'platform')");
    }

    [Fact]
    public void Ctor_WithNullResourceLoaderServiceParam_ThrowsException()
    {
        // Arrange & Act
        var act = () =>
        {
            _ = new VGameController(
                this.mockSdlInvoker,
                this.mockPlatform,
                null,
                this.mockReactableFactory,
                this.mockStopWatch,
                this.mockLoggingService);
        };

        // Assert
        var exception = act.ShouldThrow<ArgumentNullException>();
        exception.Message.ShouldBe("Value cannot be null. (Parameter 'resourceLoaderService')");
    }

    [Fact]
    public void Ctor_WithNullReactableFactoryParam_ThrowsException()
    {
        // Arrange & Act
        var act = () =>
        {
            _ = new VGameController(
                this.mockSdlInvoker,
                this.mockPlatform,
                this.mockResourceLoaderService,
                null,
                this.mockStopWatch,
                this.mockLoggingService);
        };

        // Assert
        var exception = act.ShouldThrow<ArgumentNullException>();
        exception.Message.ShouldBe("Value cannot be null. (Parameter 'reactableFactory')");
    }

    [Fact]
    public void Ctor_WithNullStopWatchServiceReactableFactoryParam_ThrowsException()
    {
        // Arrange & Act
        var act = () =>
        {
            _ = new VGameController(
                this.mockSdlInvoker,
                this.mockPlatform,
                this.mockResourceLoaderService,
                this.mockReactableFactory,
                null,
                this.mockLoggingService);
        };

        // Assert
        var exception = act.ShouldThrow<ArgumentNullException>();
        exception.Message.ShouldBe("Value cannot be null. (Parameter 'stopWatchService')");
    }

    [Fact]
    public void Ctor_WithNullLoggingServiceReactableFactoryParam_ThrowsException()
    {
        // Arrange & Act
        var act = () =>
        {
            _ = new VGameController(
                this.mockSdlInvoker,
                this.mockPlatform,
                this.mockResourceLoaderService,
                this.mockReactableFactory,
                this.mockStopWatch,
                null);
        };

        // Assert
        var exception = act.ShouldThrow<ArgumentNullException>();
        exception.Message.ShouldBe("Value cannot be null. (Parameter 'loggingService')");
    }

    [Fact]
    public void Ctor_WithWindows_EnablesPS5ControllerRumble()
    {
        // Arrange
        this.mockPlatform.CurrentPlatform.Returns(OSPlatform.Windows);

        // Act
        _ = CreateSystemUnderTest();

        // Assert
        this.mockSdlInvoker.Received(1).SetHint("SDL_JOYSTICK_HIDAPI_PS5_RUMBLE", "1");
    }

    [Fact]
    public void Ctor_WithMacOS_EnablesPS5ControllerRumble()
    {
        // Arrange
        this.mockPlatform.CurrentPlatform.Returns(OSPlatform.OSX);

        // Act
        _ = CreateSystemUnderTest();

        // Assert
        this.mockSdlInvoker.Received(1).SetHint("SDL_JOYSTICK_HIDAPI_PS5_RUMBLE", "1");
    }

    [Fact]
    public void Ctor_WithLinux_DoesNotEnablePS5ControllerRumble()
    {
        // Arrange
        this.mockPlatform.CurrentPlatform.Returns(OSPlatform.Linux);

        // Act
        _ = CreateSystemUnderTest();

        // Assert
        this.mockSdlInvoker.DidNotReceive().SetHint("SDL_JOYSTICK_HIDAPI_PS5_RUMBLE", "1");
    }
    #endregion

    #region Prop Tests
    [Fact]
    public void TotalDevices_WithSingleDevice_ReturnsTotalOfOneDevice()
    {
        // Arrange
        // Required because Controllerdeviceadded creates a Guid from this value.
        this.mockSdlInvoker.GetGuidFromInstanceId(0).Returns(Guid.NewGuid());
        this.mockSdlInvoker.GameControllerName(Arg.Any<nint>()).Returns("Test Controller");

        var sut = CreateSystemUnderTest();

        // Act
        this.updateSubscription.OnReceive();

        // Assert
        sut.TotalDevices.ShouldBe(2);
    }

    [Fact]
    public void DeviceIdsAndNames_WhenGettingValue_ReturnsCorrectResult()
    {
        // Arrange
        var sut = CreateSystemUnderTest();

        // Act
        this.updateSubscription.OnReceive();
        var actual = sut.DeviceIdsAndNames;

        // Assert
        actual.ShouldContain((DEVICEINSTANCEID1, DEVICENAME1));
        actual.ShouldContain((DEVICEINSTANCEID2, DEVICENAME2));
    }
    #endregion

    #region Method Tests
    [Fact]
    public void GetDeviceName_WhenDeviceDoesNotExist_ReturnsEmptyString()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();

        // Act
        var actual = sut.GetDeviceName(123);

        // Assert
        actual.ShouldBeEmpty();
    }

    [Fact]
    public void GetDeviceName_WhenDeviceDoesExist_ReturnsEmpty()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();

        // Act
        var actual = sut.GetDeviceName(11);

        // Assert
        actual.ShouldBe(DEVICENAME1);
    }

    [Fact]
    public void GetPrimaryState_WithNoParam_ReturnsCorrectResult()
    {
        // Arrange
        var sut = CreateSystemUnderTest();

        this.mockSdlInvoker.GameControllerGetAttached(DEVICEPTR1).Returns(true);
        this.mockSdlInvoker.GameControllerHasRumble(DEVICEPTR1).Returns(true);
        this.mockSdlInvoker.GameControllerHasSensor(DEVICEPTR1, SensorType.Gyro).Returns(true);
        this.mockSdlInvoker.GameControllerIsSensorEnabled(DEVICEPTR1, SensorType.Gyro).Returns(true);
        this.mockSdlInvoker.GameControllerHasSensor(DEVICEPTR1, SensorType.Accel).Returns(true);
        this.mockSdlInvoker.GameControllerIsSensorEnabled(DEVICEPTR1, SensorType.Accel).Returns(true);

        this.updateSubscription.OnReceive();

        // Act
        var actual = sut.GetPrimaryState();

        // Assert
        actual.IsConnected.ShouldBeTrue();
    }

    [Fact]
    public void GetState_WithInvalidDeviceId_ReturnsDefaultState()
    {
        // Arrange
        var sut = CreateSystemUnderTest();

        // Act
        var actual = sut.GetState(-123456);

        // Assert
        actual.Enabled.ShouldBeFalse();
        actual.HasSensors.ShouldBeFalse();
        actual.SensorsEnabled.ShouldBeFalse();
        actual.HasRumble.ShouldBeFalse();
        actual.IsConnected.ShouldBeFalse();
        actual.InstanceId.ShouldBe(-1);
        actual.Guid.ShouldBe(Guid.Empty);
    }

    [Fact]
    public void GetState_WithDisabledDevice_ReturnsCorrectState()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.mockSdlInvoker.GameControllerIsSensorEnabled(DEVICEPTR1, SensorType.Gyro).Returns(true);

        // Called to add devices and set them up
        this.updateSubscription.OnReceive();

        sut.SetEnableState(DEVICEINSTANCEID1, false);

        // Called to update the sensor data
        this.updateSubscription.OnReceive();

        // Act
        var actual = sut.GetState(DEVICEINSTANCEID1);

        // Assert
        actual.Enabled.ShouldBeFalse();
        actual.Sensor.GyroX.ShouldBe(0);
        actual.Sensor.GyroY.ShouldBe(0);
        actual.Sensor.GyroZ.ShouldBe(0);

        actual.Sensor.AccelX.ShouldBe(0);
        actual.Sensor.AccelY.ShouldBe(0);
        actual.Sensor.AccelZ.ShouldBe(0);

        actual.Sensor.TiltX.ShouldBe(0);
        actual.Sensor.TiltY.ShouldBe(0);
        actual.Sensor.TiltZ.ShouldBe(0);
    }

    [Fact]
    public void GetState_WithEnabledDevice_ReturnsCorrectState()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.mockSdlInvoker.GameControllerIsSensorEnabled(DEVICEPTR1, SensorType.Gyro).Returns(true);

        this.updateSubscription.OnReceive();
        sut.SetEnableState(DEVICEINSTANCEID1, true);

        // Act
        var actual = sut.GetState(DEVICEINSTANCEID1);

        // Assert
        actual.IsConnected.ShouldBeTrue();
        actual.InstanceId.ShouldBe(DEVICEINSTANCEID1);
        actual.Name.ShouldBe(DEVICENAME1);
        actual.Guid.ShouldBe(this.deviceGuid1);
        actual.Enabled.ShouldBeTrue();
        actual.HasRumble.ShouldBeTrue();
        actual.HasSensors.ShouldBeTrue();
        actual.SensorsEnabled.ShouldBeTrue();
        actual.Sensor.GyroX.ShouldBe(11);
        actual.Sensor.GyroY.ShouldBe(22);
        actual.Sensor.GyroZ.ShouldBe(33);

        actual.Sensor.AccelX.ShouldBe(44);
        actual.Sensor.AccelY.ShouldBe(55);
        actual.Sensor.AccelZ.ShouldBe(66);

        actual.Sensor.TiltX.ShouldBe(10.084045f);
        actual.Sensor.TiltY.ShouldBe(20.168121f);
        actual.Sensor.TiltZ.ShouldBe(30.252167f);
    }

    [Fact]
    public void GetState_WithDualSenseDevice_RemapsSensorAxesToStandardFrame()
    {
        // Arrange
        var sut = CreateSystemUnderTest();

        // Device 1 becomes a DualSense. Name and GUID are read when the device is added,
        // so they must be re-mocked before the first Update.
        this.mockSdlInvoker.GameControllerName(DEVICEPTR1).Returns(DUALSENSENAME);
        this.mockSdlInvoker.GetGuidFromInstanceId(DEVICEINSTANCEID1).Returns(this.dualSenseGuid);

        this.updateSubscription.OnReceive();

        // Act
        var actual = sut.GetState(DEVICEINSTANCEID1);

        // Assert
        // Reported (11, 22, 33) and (44, 55, 66) must arrive in the standard frame: (x, -z, y).
        actual.Sensor.GyroX.ShouldBe(11);
        actual.Sensor.GyroY.ShouldBe(-33);
        actual.Sensor.GyroZ.ShouldBe(22);

        actual.Sensor.AccelX.ShouldBe(44);
        actual.Sensor.AccelY.ShouldBe(-66);
        actual.Sensor.AccelZ.ShouldBe(55);
    }

    [Fact]
    public void GetState_WhenNotConnectedAndEnabled_ReturnsCorrectState()
    {
        // Arrange
        var buttons = Enum.GetValues<ControllerButton>();
        var sut = CreateSystemUnderTest();

        this.mockSdlInvoker.GameControllerGetAttached(DEVICEPTR1).Returns(false);

        // Mock the A button as pressed down so we can properly test code reaches the get button state code
        this.mockSdlInvoker.GameControllerGetButton(DEVICEPTR1, GameControllerButton.A).Returns((byte)1);
        this.mockSdlInvoker.GameControllerGetAxis(DEVICEPTR1, GameControllerAxis.Leftx).Returns((short)(short.MaxValue / 8 * 2));
        this.mockSdlInvoker.GameControllerGetAxis(DEVICEPTR1, GameControllerAxis.Lefty).Returns((short)(short.MaxValue / 8 * 3));
        this.mockSdlInvoker.GameControllerGetAxis(DEVICEPTR1, GameControllerAxis.Rightx).Returns((short)(short.MaxValue / 8 * 4));
        this.mockSdlInvoker.GameControllerGetAxis(DEVICEPTR1, GameControllerAxis.Righty).Returns((short)(short.MaxValue / 8 * 5));

        this.updateSubscription.OnReceive();

        sut.RumbleLight(50);
        sut.RumbleHeavy(50);

        // Act
        var actual = sut.GetState(DEVICEINSTANCEID1);

        // Assert
        foreach (var btn in buttons)
        {
            actual.IsButtonDown(btn).ShouldBeFalse();
        }

        actual.LeftGameCtrlThumbStick.ShouldBe(default);
        actual.RightGameCtrlThumbStick.ShouldBe(default);
        actual.LeftGameCtrlTrigger.ShouldBe(default);
        actual.RightGameCtrlTrigger.ShouldBe(default);
        actual.LightRumbleIntensity.ShouldBe(0);
        actual.HeavyRumbleIntensity.ShouldBe(0);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void GetState_WhenOneSensorExistsButNotTheOther_ReturnsHavingSensorsAsFalse(
        bool hasGyro,
        bool hasAccel)
    {
        // Arrange
        this.mockSdlInvoker.GameControllerHasSensor(DEVICEPTR1, SensorType.Gyro).Returns(hasGyro);
        this.mockSdlInvoker.GameControllerHasSensor(DEVICEPTR1, SensorType.Accel).Returns(hasAccel);

        var sut = CreateSystemUnderTest();

        this.updateSubscription.OnReceive();

        // Act
        var actual = sut.GetState(DEVICEINSTANCEID1);

        // Assert
        actual.HasSensors.ShouldBeFalse();
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void GetState_WithOneSensorEnabledAndOtherDisabled_ReturnsSensorEnabledAsFalse(
        bool gyroEnabled,
        bool accelEnabled)
    {
        // Arrange
        this.mockSdlInvoker.GameControllerIsSensorEnabled(DEVICEPTR1, SensorType.Gyro).Returns(gyroEnabled);
        this.mockSdlInvoker.GameControllerIsSensorEnabled(DEVICEPTR1, SensorType.Accel).Returns(accelEnabled);

        var sut = CreateSystemUnderTest();

        this.updateSubscription.OnReceive();

        // Act
        var actual = sut.GetState(DEVICEINSTANCEID1);

        // Assert
        actual.SensorsEnabled.ShouldBeFalse();
    }

    [Theory]
    [InlineData(ControllerButton.North, GameControllerButton.Y)]
    [InlineData(ControllerButton.East, GameControllerButton.B)]
    [InlineData(ControllerButton.South, GameControllerButton.A)]
    [InlineData(ControllerButton.West, GameControllerButton.X)]
    [InlineData(ControllerButton.DPadUp, GameControllerButton.DpadUp)]
    [InlineData(ControllerButton.DPadRight, GameControllerButton.DpadRight)]
    [InlineData(ControllerButton.DPadDown, GameControllerButton.DpadDown)]
    [InlineData(ControllerButton.DPadLeft, GameControllerButton.DpadLeft)]
    [InlineData(ControllerButton.LeftShoulder, GameControllerButton.Leftshoulder)]
    [InlineData(ControllerButton.RightShoulder, GameControllerButton.Rightshoulder)]
    [InlineData(ControllerButton.LeftStick, GameControllerButton.Leftstick)]
    [InlineData(ControllerButton.RightStick, GameControllerButton.Rightstick)]
    [InlineData(ControllerButton.Back, GameControllerButton.Back)]
    [InlineData(ControllerButton.Guide, GameControllerButton.Guide)]
    [InlineData(ControllerButton.Start, GameControllerButton.Start)]
    [InlineData(ControllerButton.Misc1, GameControllerButton.Misc1)]
    [InlineData(ControllerButton.TouchPad, GameControllerButton.Touchpad)]
    [InlineData(ControllerButton.Paddle1, GameControllerButton.Paddle1)]
    [InlineData(ControllerButton.Paddle2, GameControllerButton.Paddle2)]
    [InlineData(ControllerButton.Paddle3, GameControllerButton.Paddle3)]
    [InlineData(ControllerButton.Paddle4, GameControllerButton.Paddle4)]
    public void GetState_WhenConnectedAndEnabled_ReturnsCorrectState(
        ControllerButton vBtn,
        GameControllerButton sdlBtn)
    {
        // Arrange
        var buttons = Enum.GetValues<ControllerButton>();
        var sut = CreateSystemUnderTest();

        // Mock the A button as pressed down so we can properly test code reaches the get button state code
        this.mockSdlInvoker.GameControllerGetButton(DEVICEPTR1, sdlBtn)
            .Returns(callInfo =>
            {
                var sdlBtnValue = callInfo.Arg<GameControllerButton>();

                return (byte)((int)sdlBtnValue == (int)vBtn ? 1 : 0);
            });

        this.updateSubscription.OnReceive();

        sut.RumbleLight(50);
        sut.RumbleHeavy(75);

        // Act
        var actual = sut.GetState(DEVICEINSTANCEID1);

        // Assert
        actual.IsConnected.ShouldBeTrue();
        actual.InstanceId.ShouldBe(DEVICEINSTANCEID1);
        actual.Name.ShouldBe(DEVICENAME1);
        actual.Guid.ShouldBe(this.deviceGuid1);
        actual.Enabled.ShouldBeTrue();
        actual.HasRumble.ShouldBeTrue();
        actual.HasSensors.ShouldBeTrue();
        actual.SensorsEnabled.ShouldBeTrue();

        // Check all buttons
        foreach (var btn in buttons)
        {
            var btnState = actual.IsButtonDown(btn);
            if (btn == vBtn)
            {
                btnState.ShouldBeTrue();
            }
            else
            {
                btnState.ShouldBeFalse();
            }
        }

        actual.LeftGameCtrlThumbStick.ShouldBe(new GameCtrlThumbStickState
        {
            IsLeftStick = true,
            IsRightStick = false,
            Position = 0.45061192f,
            Direction = 0.98278433f,
            X = 0.24995804f,
            Y = 0.37492943f,
            XRaw = 8190,
            YRaw = 12285,
        });

        actual.RightGameCtrlThumbStick.ShouldBe(new GameCtrlThumbStickState
        {
            IsLeftStick = false,
            IsRightStick = true,
            Position = 0.8002288f,
            Direction = 0.8960524f,
            X = 0.49990082f,
            Y = 0.6248722f,
            XRaw = 16380,
            YRaw = 20475,
        });

        actual.LeftGameCtrlTrigger.ShouldBe(new GameCtrlTriggerState
        {
            IsLeftTrigger = true,
            IsRightTrigger = false,
            Position = 0.24997711f,
            PositionRaw = 8191,
        });

        actual.RightGameCtrlTrigger.ShouldBe(new GameCtrlTriggerState
        {
            IsLeftTrigger = false,
            IsRightTrigger = true,
            Position = 0.49995422f,
            PositionRaw = 16382,
        });

        actual.LightRumbleIntensity.ShouldBe(50);
        actual.HeavyRumbleIntensity.ShouldBe(75);
        actual.Sensor.GyroX.ShouldBe(11);
        actual.Sensor.GyroY.ShouldBe(22);
        actual.Sensor.GyroZ.ShouldBe(33);

        actual.Sensor.AccelX.ShouldBe(44);
        actual.Sensor.AccelY.ShouldBe(55);
        actual.Sensor.AccelZ.ShouldBe(66);

        actual.Sensor.TiltX.ShouldBe(10.084045f);
        actual.Sensor.TiltY.ShouldBe(20.168121f);
        actual.Sensor.TiltZ.ShouldBe(30.252167f);
    }

    [Fact]
    public void GetState_WhenConnectedAndDisabled_ReturnsCorrectState()
    {
        // Arrange
        var buttons = Enum.GetValues<ControllerButton>();
        var sut = CreateSystemUnderTest();

        // Mock the A button as pressed down so we can properly test code reaches the get button state code
        this.mockSdlInvoker.GameControllerGetButton(DEVICEPTR1, GameControllerButton.A).Returns((byte)1);

        this.updateSubscription.OnReceive();

        sut.SetEnableState(DEVICEINSTANCEID1, false);
        sut.RumbleLight(50);
        sut.RumbleHeavy(75);

        // Act
        var actual = sut.GetState(DEVICEINSTANCEID1);

        // Assert
        actual.IsConnected.ShouldBeTrue();
        actual.InstanceId.ShouldBe(DEVICEINSTANCEID1);
        actual.Name.ShouldBe(DEVICENAME1);
        actual.Guid.ShouldBe(this.deviceGuid1);
        actual.Enabled.ShouldBeFalse();
        actual.HasRumble.ShouldBeTrue();
        actual.HasSensors.ShouldBeTrue();
        actual.SensorsEnabled.ShouldBeTrue();

        // Check all buttons
        foreach (var btn in buttons)
        {
            actual.IsButtonDown(btn).ShouldBeFalse();
        }

        actual.LeftGameCtrlThumbStick.ShouldBe(default);
        actual.RightGameCtrlThumbStick.ShouldBe(default);
        actual.LeftGameCtrlTrigger.ShouldBe(default);
        actual.RightGameCtrlTrigger.ShouldBe(default);
        actual.LightRumbleIntensity.ShouldBe(0);
        actual.HeavyRumbleIntensity.ShouldBe(0);
    }

    [Fact]
    public void GetState_WhenControllerHasNoSensors_ReturnsCorrectState()
    {
        // Arrange
        this.mockSdlInvoker.GameControllerHasSensor(DEVICEPTR1, SensorType.Gyro).Returns(false);
        this.mockSdlInvoker.GameControllerHasSensor(DEVICEPTR1, SensorType.Accel).Returns(false);
        this.mockSdlInvoker.GameControllerIsSensorEnabled(DEVICEPTR1, SensorType.Gyro).Returns(false);
        this.mockSdlInvoker.GameControllerIsSensorEnabled(DEVICEPTR1, SensorType.Accel).Returns(false);

        var sut = CreateSystemUnderTest();

        this.updateSubscription.OnReceive();

        // Act
        var actual = sut.GetState(DEVICEINSTANCEID1);

        // Assert
        actual.HasSensors.ShouldBeFalse();
    }

    [Fact]
    public void EnableAll_WhenInvoked_SetsState()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();
        sut.SetEnableState(DEVICEINSTANCEID1, false);
        sut.SetEnableState(DEVICEINSTANCEID2, false);
        this.mockSdlInvoker.ClearReceivedCalls();

        // Act
        sut.EnableAll();
        var device1 = sut.GetState(DEVICEINSTANCEID1);
        var device2 = sut.GetState(DEVICEINSTANCEID2);

        // Assert
        device1.Enabled.ShouldBeTrue();
        device2.Enabled.ShouldBeTrue();
        // Rumble capability is cached at device-add time, so enabling must not re-query it
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(DEVICEPTR1);
    }

    [Fact]
    public void DisableAll_WhenInvoked_SetsState()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();
        this.mockSdlInvoker.ClearReceivedCalls();

        // Act
        sut.DisableAll();
        var device1 = sut.GetState(DEVICEINSTANCEID1);
        var device2 = sut.GetState(DEVICEINSTANCEID2);

        // Assert
        device1.Enabled.ShouldBeFalse();
        device2.Enabled.ShouldBeFalse();
        // Rumble capability is cached at device-add time, so stopping rumble must not re-query it
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(DEVICEPTR1);
        this.mockSdlInvoker.Received(2).GameControllerRumble(DEVICEPTR1, 0, 0, 0);
    }

    [Fact]
    public void SetEnableState_WhenDeviceDoesNotExist_DoesNotStopRumbleOrSetState()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();

        // Act
        sut.SetEnableState(INVALIDDEVICEINSTANCEID, false);
        var device1 = sut.GetState(DEVICEINSTANCEID1);
        var device2 = sut.GetState(DEVICEINSTANCEID2);

        // Assert
        device1.Enabled.ShouldBeTrue();
        device2.Enabled.ShouldBeTrue();

        // Once for getting the device state, once for stopping light rumble, and once for stopping heavy rumble
        this.mockSdlInvoker.DidNotReceive().GameControllerRumble(Arg.Any<nint>(), Arg.Any<ushort>(), Arg.Any<ushort>(), Arg.Any<uint>());
    }

    [Fact]
    public void SetEnableState_WhenInvoked_SetsState()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();

        // Act
        this.mockSdlInvoker.ClearReceivedCalls();
        sut.SetEnableState(DEVICEINSTANCEID1, false);

        var actual = sut.GetState(DEVICEINSTANCEID1);

        // Assert
        actual.Enabled.ShouldBeFalse();

        // Rumble capability is cached at device-add time, so stopping rumble must not re-query it
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(DEVICEPTR1);
        this.mockSdlInvoker.Received(2).GameControllerRumble(DEVICEPTR1, 0, 0, 0);
    }

    [Fact]
    public void EnableSensors_WithInvalidDevice_DoesNotEnableSensors()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();

        // Act
        sut.EnableSensors(INVALIDDEVICEINSTANCEID);

        // Assert
        this.mockSdlInvoker.Received(2).GameControllerHasSensor(Arg.Any<nint>(), SensorType.Gyro);
        this.mockSdlInvoker.Received(2).GameControllerHasSensor(Arg.Any<nint>(), SensorType.Accel);
        this.mockSdlInvoker.DidNotReceive().GameControllerSetSensorEnabled(Arg.Any<nint>(), Arg.Any<SensorType>(), Arg.Any<bool>());
        this.mockSdlInvoker.Received(4).GameControllerGetSensorData(Arg.Any<nint>(), Arg.Any<SensorType>(), ref Arg.Any<float[]>());
    }

    [Fact]
    public void EnableSensors_WhenDeviceHasNoSensors_DoesNotEnableSensors()
    {
        // Arrange
        this.mockSdlInvoker.GameControllerHasSensor(Arg.Any<nint>(), Arg.Any<SensorType>()).Returns(false);

        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();
        this.mockSdlInvoker.ClearReceivedCalls();

        // Act
        sut.EnableSensors(DEVICEINSTANCEID1);

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerHasSensor(DEVICEPTR1, SensorType.Gyro);
        this.mockSdlInvoker.DidNotReceive().GameControllerHasSensor(DEVICEPTR1, SensorType.Accel);
        this.mockSdlInvoker.DidNotReceive().GameControllerSetSensorEnabled(Arg.Any<nint>(), Arg.Any<SensorType>(), Arg.Any<bool>());
        this.mockSdlInvoker.DidNotReceive().GameControllerGetSensorData(Arg.Any<nint>(), Arg.Any<SensorType>(), ref Arg.Any<float[]>());
    }

    [Fact]
    public void EnableSensors_WithNonPS5DualSenseDevice_EnablesDeviceSensors()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();

        // Act
        sut.EnableSensors(DEVICEINSTANCEID1);
        var actual = sut.GetState(DEVICEINSTANCEID1);

        // Assert
        this.mockSdlInvoker.Received(4).GameControllerHasSensor(Arg.Any<nint>(), Arg.Any<SensorType>());
        this.mockSdlInvoker.Received(2).GameControllerSetSensorEnabled(Arg.Any<nint>(), Arg.Any<SensorType>(), Arg.Any<bool>());
        this.mockSdlInvoker.Received(5).GameControllerGetSensorData(Arg.Any<nint>(), Arg.Any<SensorType>(), ref Arg.Any<float[]>());

        actual.Sensor.TiltX.ShouldBe(39.805573f);
        actual.Sensor.TiltY.ShouldBe(0);
        actual.Sensor.TiltZ.ShouldBe(38.65982f);
    }

    [Fact]
    public void EnableSensors_WithPS5DualSenseDevice_EnablesDeviceSensors()
    {
        // Arrange
        ClearControllerDeviceEvents();
        MockControllerDevices("DualSense Wireless Controller");
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();

        // Act
        sut.EnableSensors(DEVICEINSTANCEID1);
        var actual = sut.GetState(DEVICEINSTANCEID1);

        // Assert
        this.mockSdlInvoker.Received(4).GameControllerHasSensor(Arg.Any<nint>(), Arg.Any<SensorType>());
        this.mockSdlInvoker.Received(2).GameControllerSetSensorEnabled(Arg.Any<nint>(), Arg.Any<SensorType>(), Arg.Any<bool>());
        this.mockSdlInvoker.Received(5).GameControllerGetSensorData(Arg.Any<nint>(), Arg.Any<SensorType>(), ref Arg.Any<float[]>());

        actual.Sensor.TiltX.ShouldBe(309.805573f);
        actual.Sensor.TiltY.ShouldBe(0);
        actual.Sensor.TiltZ.ShouldBe(146.30994f);
    }

    [Fact]
    public void DisableSensors_WithInvalidDevice_DoesNotDisableSensors()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();

        // Act
        sut.DisableSensors(INVALIDDEVICEINSTANCEID);

        // Assert
        this.mockSdlInvoker.Received(4).GameControllerHasSensor(Arg.Any<nint>(), Arg.Any<SensorType>());
        this.mockSdlInvoker.DidNotReceive().GameControllerSetSensorEnabled(Arg.Any<nint>(), Arg.Any<SensorType>(), Arg.Any<bool>());
        this.mockSdlInvoker.Received(4).GameControllerGetSensorData(Arg.Any<nint>(), Arg.Any<SensorType>(), ref Arg.Any<float[]>());
    }

    [Fact]
    public void DisableSensors_WhenDeviceDoesNotHaveSensors_DoesNotAttemptToDisableSensors()
    {
        // Arrange
        this.mockSdlInvoker.GameControllerHasSensor(DEVICEPTR1, SensorType.Gyro).Returns(false);
        this.mockSdlInvoker.GameControllerHasSensor(DEVICEPTR1, SensorType.Accel).Returns(false);

        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();

        // Act
        sut.DisableSensors(DEVICEINSTANCEID1);
        var actual = sut.GetState(DEVICEINSTANCEID1);

        // Assert
        actual.Sensor.GyroX.ShouldBe(0);
        actual.Sensor.GyroY.ShouldBe(0);
        actual.Sensor.GyroZ.ShouldBe(0);
        actual.Sensor.AccelX.ShouldBe(0);
        actual.Sensor.AccelY.ShouldBe(0);
        actual.Sensor.AccelZ.ShouldBe(0);
        actual.Sensor.TiltX.ShouldBe(0);
        actual.Sensor.TiltY.ShouldBe(0);
        actual.Sensor.TiltZ.ShouldBe(0);

        this.mockSdlInvoker.Received(4).GameControllerHasSensor(Arg.Any<nint>(), Arg.Any<SensorType>());
        this.mockSdlInvoker.DidNotReceive().GameControllerSetSensorEnabled(Arg.Any<nint>(), Arg.Any<SensorType>(), Arg.Any<bool>());
        this.mockSdlInvoker.Received(2).GameControllerGetSensorData(Arg.Any<nint>(), Arg.Any<SensorType>(), ref Arg.Any<float[]>());
    }

    [Fact]
    public void DisableSensors_WhenDeviceHasSensors_DisableSensors()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();

        // Act
        sut.DisableSensors(DEVICEINSTANCEID1);
        var actual = sut.GetState(DEVICEINSTANCEID1);

        // Assert
        actual.Sensor.GyroX.ShouldBe(0);
        actual.Sensor.GyroY.ShouldBe(0);
        actual.Sensor.GyroZ.ShouldBe(0);
        actual.Sensor.AccelX.ShouldBe(0);
        actual.Sensor.AccelY.ShouldBe(0);
        actual.Sensor.AccelZ.ShouldBe(0);
        actual.Sensor.TiltX.ShouldBe(0);
        actual.Sensor.TiltY.ShouldBe(0);
        actual.Sensor.TiltZ.ShouldBe(0);

        this.mockSdlInvoker.Received(1).GameControllerHasSensor(DEVICEPTR1, SensorType.Gyro);
        this.mockSdlInvoker.Received(1).GameControllerHasSensor(DEVICEPTR1, SensorType.Accel);
        this.mockSdlInvoker.Received(1).GameControllerSetSensorEnabled(DEVICEPTR1, SensorType.Gyro, false);
        this.mockSdlInvoker.Received(1).GameControllerSetSensorEnabled(DEVICEPTR1, SensorType.Accel, false);
        this.mockSdlInvoker.Received(4).GameControllerGetSensorData(Arg.Any<nint>(), Arg.Any<SensorType>(), ref Arg.Any<float[]>());
    }

    [Fact]
    public void RumbleLight_WithOnlyIntensityParamAndNoDevices_DoesNotTurnOnLightRumble()
    {
        // Arrange
        var sut = CreateSystemUnderTest();

        // NOTE: Did not call 'this.updateSubscription.OnReceive()' to make sure no devices exist for the test

        // Act
        sut.RumbleLight(50f);

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(Arg.Any<nint>());
        this.mockSdlInvoker.DidNotReceive().GameControllerRumble(Arg.Any<nint>(), Arg.Any<ushort>(), Arg.Any<ushort>(), Arg.Any<uint>());
    }

    [Fact]
    public void RumbleLight_WithOnlyIntensityParamAndNoEnabledDevices_DoesNotTurnOnLightRumble()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();
        sut.SetEnableState(DEVICEINSTANCEID1, false);
        sut.SetEnableState(DEVICEINSTANCEID2, false);
        this.mockSdlInvoker.ClearReceivedCalls();

        // Act
        sut.RumbleLight(50f);

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(Arg.Any<nint>());
        this.mockSdlInvoker.DidNotReceive().GameControllerRumble(Arg.Any<nint>(), Arg.Any<ushort>(), Arg.Any<ushort>(), Arg.Any<uint>());
    }

    [Fact]
    public void RumbleLight_WithIntensityAndDurationParamsAndNoDevices_DoesNotTurnOnLightRumble()
    {
        // Arrange
        var sut = CreateSystemUnderTest();

        // NOTE: Did not call 'this.updateSubscription.OnReceive()' to make sure no devices exist for the test

        // Act
        sut.RumbleLight(50f, 1200u);

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(Arg.Any<nint>());
        this.mockSdlInvoker.DidNotReceive().GameControllerRumble(Arg.Any<nint>(), Arg.Any<ushort>(), Arg.Any<ushort>(), Arg.Any<uint>());
    }

    [Fact]
    public void RumbleLight_WithIntensityAndDurationParamsAndNoEnabledDevices_DoesNotTurnOnLightRumble()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();
        sut.SetEnableState(DEVICEINSTANCEID1, false);
        sut.SetEnableState(DEVICEINSTANCEID2, false);
        this.mockSdlInvoker.ClearReceivedCalls();

        // Act
        sut.RumbleLight(50f, 1200u);

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(DEVICEPTR1);
        this.mockSdlInvoker.DidNotReceive().GameControllerRumble(DEVICEPTR1, Arg.Any<ushort>(), Arg.Any<ushort>(), Arg.Any<uint>());
    }

    [Fact]
    public void RumbleLight_WithIntensityAndDurationParams_TurnsOnLightRumble()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();
        this.mockSdlInvoker.ClearReceivedCalls();

        // Act
        sut.RumbleLight(25f, 1200u);

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(DEVICEPTR1);
        this.mockSdlInvoker.Received(1).GameControllerRumble(DEVICEPTR1, 0, 16383, 1200u);
    }

    [Fact]
    public void RumbleLight_WithIdAndIntensityParams_TurnsOnLightRumble()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();
        this.mockSdlInvoker.ClearReceivedCalls();

        // Act
        sut.RumbleLight(DEVICEINSTANCEID1, 12f);

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(DEVICEPTR1);
        this.mockSdlInvoker.Received(1).GameControllerRumble(DEVICEPTR1, 0, 7864, 4294967295u);
    }

    [Fact]
    public void RumbleLight_WithIdAndIntensityAndDurationParams_TurnsOnLightRumble()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();
        this.mockSdlInvoker.ClearReceivedCalls();

        // Act
        sut.RumbleLight(DEVICEINSTANCEID1, 12f, 1300u);

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(DEVICEPTR1);
        this.mockSdlInvoker.Received(1).GameControllerRumble(DEVICEPTR1, 0, 7864, 1300u);
    }

    [Fact]
    public void RumbleLight_With3ParamsAndNoDevices_DoesNotTurnOnLightRumble()
    {
        // Arrange
        var sut = CreateSystemUnderTest();

        // NOTE: Did not call 'this.updateSubscription.OnReceive()' to make sure no devices exist for the test

        // Act
        sut.RumbleLight(-1, 0f, 0u);

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(Arg.Any<nint>());
        this.mockSdlInvoker.DidNotReceive().GameControllerRumble(Arg.Any<nint>(), Arg.Any<ushort>(), Arg.Any<ushort>(), Arg.Any<uint>());
    }

    [Fact]
    public void RumbleLight_With3ParamsAndInvalidDevice_DoesNotTurnOnLightRumble()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();
        this.mockSdlInvoker.ClearReceivedCalls();

        // Act
        sut.RumbleLight(INVALIDDEVICEINSTANCEID, 0f, 0u);

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(Arg.Any<nint>());
        this.mockSdlInvoker.DidNotReceive().GameControllerRumble(Arg.Any<nint>(), Arg.Any<ushort>(), Arg.Any<ushort>(), Arg.Any<uint>());
    }

    [Fact]
    public void RumbleLight_With3ParamsAndDisabledDevice_DoesNotTurnOnLightRumble()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();
        sut.SetEnableState(DEVICEINSTANCEID1, false);
        this.mockSdlInvoker.ClearReceivedCalls();

        // Act
        sut.RumbleLight(DEVICEINSTANCEID1, 0f, 0u);

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(Arg.Any<nint>());
        this.mockSdlInvoker.DidNotReceive().GameControllerRumble(Arg.Any<nint>(), Arg.Any<ushort>(), Arg.Any<ushort>(), Arg.Any<uint>());
    }

    [Fact]
    public void RumbleLight_With3ParamsAndDeviceWithNoRumble_DoesNotTurnOnLightRumble()
    {
        // Arrange
        this.mockSdlInvoker.GameControllerHasRumble(DEVICEPTR1).Returns(false);

        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();
        this.mockSdlInvoker.ClearReceivedCalls();

        // Act
        sut.RumbleLight(DEVICEINSTANCEID1, 0f, 0u);

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(Arg.Any<nint>());
        this.mockSdlInvoker.DidNotReceive().GameControllerRumble(Arg.Any<nint>(), Arg.Any<ushort>(), Arg.Any<ushort>(), Arg.Any<uint>());
    }

    [Theory]
    [InlineData(-200, 0)]
    [InlineData(200, 65535)]
    public void RumbleLight_WhenInvokedWith3ParamsAndInvalidIntensities_TurnsOnLightRumble(float intensity, ushort result)
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();
        this.mockSdlInvoker.ClearReceivedCalls();

        // Act
        sut.RumbleLight(DEVICEINSTANCEID1, intensity, 1200u);

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(DEVICEPTR1);
        this.mockSdlInvoker.Received(1).GameControllerRumble(DEVICEPTR1, 0, result, 1200u);
    }

    [Fact]
    public void RumbleLight_WhenInvokedWith3Params_TurnsOnLightRumble()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();
        this.mockSdlInvoker.ClearReceivedCalls();

        // Act
        sut.RumbleLight(DEVICEINSTANCEID1, 25f, 1200u);

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(DEVICEPTR1);
        this.mockSdlInvoker.Received(1).GameControllerRumble(DEVICEPTR1, 0, 16383, 1200u);
    }

    [Fact]
    public void RumbleHeavy_WithOnlyIntensityParamAndNoDevices_DoesNotTurnOnHeavyRumble()
    {
        // Arrange
        var sut = CreateSystemUnderTest();

        // NOTE: Did not call 'this.updateSubscription.OnReceive()' to make sure no devices exist for the test

        // Act
        sut.RumbleHeavy(50f);

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(Arg.Any<nint>());
        this.mockSdlInvoker.DidNotReceive().GameControllerRumble(Arg.Any<nint>(), Arg.Any<ushort>(), Arg.Any<ushort>(), Arg.Any<uint>());
    }

    [Fact]
    public void RumbleHeavy_WithOnlyIntensityParamAndNoEnabledDevices_DoesNotTurnOnHeavyRumble()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();
        sut.SetEnableState(DEVICEINSTANCEID1, false);
        sut.SetEnableState(DEVICEINSTANCEID2, false);
        this.mockSdlInvoker.ClearReceivedCalls();

        // Act
        sut.RumbleHeavy(50f);

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(DEVICEPTR1);
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(DEVICEPTR2);
        this.mockSdlInvoker.DidNotReceive().GameControllerRumble(DEVICEPTR1, Arg.Any<ushort>(), Arg.Any<ushort>(), Arg.Any<uint>());
        this.mockSdlInvoker.DidNotReceive().GameControllerRumble(DEVICEPTR2, Arg.Any<ushort>(), Arg.Any<ushort>(), Arg.Any<uint>());
    }

    [Fact]
    public void RumbleHeavy_WithIntensityAndDurationParamsAndNoDevices_DoesNotTurnOnHeavyRumble()
    {
        // Arrange
        var sut = CreateSystemUnderTest();

        // NOTE: Did not call 'this.updateSubscription.OnReceive()' to make sure no devices exist for the test

        // Act
        sut.RumbleHeavy(50f, 1200u);

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(Arg.Any<nint>());
        this.mockSdlInvoker.DidNotReceive().GameControllerRumble(Arg.Any<nint>(), Arg.Any<ushort>(), Arg.Any<ushort>(), Arg.Any<uint>());
    }

    [Fact]
    public void RumbleHeavy_WithIntensityAndDurationParamsAndNoEnabledDevices_DoesNotTurnOnHeavyRumble()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();
        sut.SetEnableState(DEVICEINSTANCEID1, false);
        sut.SetEnableState(DEVICEINSTANCEID2, false);
        this.mockSdlInvoker.ClearReceivedCalls();

        // Act
        sut.RumbleHeavy(50f, 1200u);

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(DEVICEPTR1);
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(DEVICEPTR2);
        this.mockSdlInvoker.DidNotReceive().GameControllerRumble(DEVICEPTR1, Arg.Any<ushort>(), Arg.Any<ushort>(), Arg.Any<uint>());
        this.mockSdlInvoker.DidNotReceive().GameControllerRumble(DEVICEPTR2, Arg.Any<ushort>(), Arg.Any<ushort>(), Arg.Any<uint>());
    }

    [Fact]
    public void RumbleHeavy_WithIntensityAndDurationParams_TurnsOnHeavyRumble()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();
        this.mockSdlInvoker.ClearReceivedCalls();

        // Act
        sut.RumbleHeavy(25f, 1200u);

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(DEVICEPTR1);
        this.mockSdlInvoker.Received(1).GameControllerRumble(DEVICEPTR1, 16383, 0, 1200u);
    }

    [Fact]
    public void RumbleHeavy_WithIdAndIntensityParams_TurnsOnHeavyRumble()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();
        this.mockSdlInvoker.ClearReceivedCalls();

        // Act
        sut.RumbleHeavy(DEVICEINSTANCEID1, 12f);

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(DEVICEPTR1);
        this.mockSdlInvoker.Received(1).GameControllerRumble(DEVICEPTR1, 7864, 0, 4294967295u);
    }

    [Fact]
    public void RumbleHeavy_WithIdAndIntensityAndDurationParams_TurnsOnHeavyRumble()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();
        this.mockSdlInvoker.ClearReceivedCalls();

        // Act
        sut.RumbleHeavy(DEVICEINSTANCEID1, 12f, 1300u);

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(DEVICEPTR1);
        this.mockSdlInvoker.Received(1).GameControllerRumble(DEVICEPTR1, 7864, 0, 1300u);
    }

    [Fact]
    public void RumbleHeavy_With3ParamsAndNoDevices_DoesNotTurnOnHeavyRumble()
    {
        // Arrange
        var sut = CreateSystemUnderTest();

        // NOTE: Did not call 'this.updateSubscription.OnReceive()' to make sure no devices exist for the test

        // Act
        sut.RumbleHeavy(-1, 0f, 0u);

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(Arg.Any<nint>());
        this.mockSdlInvoker.DidNotReceive().GameControllerRumble(Arg.Any<nint>(), Arg.Any<ushort>(), Arg.Any<ushort>(), Arg.Any<uint>());
    }

    [Fact]
    public void RumbleHeavy_With3ParamsAndInvalidDevice_DoesNotTurnOnHeavyRumble()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();
        this.mockSdlInvoker.ClearReceivedCalls();

        // Act
        sut.RumbleHeavy(INVALIDDEVICEINSTANCEID, 0f, 0u);

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(Arg.Any<nint>());
        this.mockSdlInvoker.DidNotReceive().GameControllerRumble(Arg.Any<nint>(), Arg.Any<ushort>(), Arg.Any<ushort>(), Arg.Any<uint>());
    }

    [Fact]
    public void RumbleHeavy_With3ParamsAndDisabledDevice_DoesNotTurnOnHeavyRumble()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();
        sut.SetEnableState(DEVICEINSTANCEID1, false);
        this.mockSdlInvoker.ClearReceivedCalls();

        // Act
        sut.RumbleHeavy(DEVICEINSTANCEID1, 0f, 0u);

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(Arg.Any<nint>());
        this.mockSdlInvoker.DidNotReceive().GameControllerRumble(Arg.Any<nint>(), Arg.Any<ushort>(), Arg.Any<ushort>(), Arg.Any<uint>());
    }

    [Fact]
    public void RumbleHeavy_With3ParamsAndDeviceWithNoRumble_DoesNotTurnOnHeavyRumble()
    {
        // Arrange
        this.mockSdlInvoker.GameControllerHasRumble(DEVICEPTR1).Returns(false);

        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();
        this.mockSdlInvoker.ClearReceivedCalls();

        // Act
        sut.RumbleHeavy(DEVICEINSTANCEID1, 0f, 0u);

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(Arg.Any<nint>());
        this.mockSdlInvoker.DidNotReceive().GameControllerRumble(Arg.Any<nint>(), Arg.Any<ushort>(), Arg.Any<ushort>(), Arg.Any<uint>());
    }

    [Theory]
    [InlineData(-200, 0)]
    [InlineData(200, 65535)]
    public void RumbleHeavy_WhenInvokedWith3ParamsAndInvalidIntensities_TurnsOnHeavyRumble(float intensity, ushort result)
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();
        this.mockSdlInvoker.ClearReceivedCalls();

        // Act
        sut.RumbleHeavy(DEVICEINSTANCEID1, intensity, 1200u);

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(DEVICEPTR1);
        this.mockSdlInvoker.Received(1).GameControllerRumble(DEVICEPTR1, result, 0, 1200u);
    }

    [Fact]
    public void RumbleHeavy_WhenInvokedWith3Params_TurnsOnHeavyRumble()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();
        this.mockSdlInvoker.ClearReceivedCalls();

        // Act
        sut.RumbleHeavy(DEVICEINSTANCEID1, 25f, 1200u);

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(DEVICEPTR1);
        this.mockSdlInvoker.Received(1).GameControllerRumble(DEVICEPTR1, 16383, 0, 1200u);
    }

    [Fact]
    public void StopLightRumble_WithNoDevices_DoesNotAttemptToStopRumble()
    {
        // Arrange
        var sut = CreateSystemUnderTest();

        // Act
        sut.StopLightRumble(DEVICEINSTANCEID1);

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(Arg.Any<nint>());
        this.mockLoggingService.Received(1).Error($"No controller device id '{DEVICEINSTANCEID1}' exists.");
    }

    [Fact]
    public void StopLightRumble_WithInvalidDevice_DoesNotAttemptToStopRumble()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();
        this.mockSdlInvoker.ClearReceivedCalls();

        // Act
        sut.StopLightRumble(INVALIDDEVICEINSTANCEID);

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(Arg.Any<nint>());
        this.mockLoggingService.Received(1).Error($"No controller device id '{INVALIDDEVICEINSTANCEID}' exists.");
    }

    [Fact]
    public void StopLightRumble_WhenDeviceDoesNotHaveRumble_DoesNotAttemptToStopRumble()
    {
        // Arrange
        this.mockSdlInvoker.GameControllerHasRumble(DEVICEPTR1).Returns(false);
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();
        this.mockSdlInvoker.ClearReceivedCalls();

        // Act
        sut.StopLightRumble(DEVICEINSTANCEID1);

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(DEVICEPTR1);
        this.mockLoggingService.Received(1).Warning($"The controller device id '{DEVICEINSTANCEID1}' does not have rumble capability.");
    }

    [Fact]
    public void StopLightRumble_WhenInvoked_StopsRumble()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();

        // Start the heavy rumble so we can test that the correct heavy value is being used as the right parameter
        sut.RumbleHeavy(62f);
        this.mockSdlInvoker.ClearReceivedCalls();

        // Act
        sut.StopLightRumble(DEVICEINSTANCEID1);

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(DEVICEPTR1);
        this.mockSdlInvoker.Received(1).GameControllerRumble(DEVICEPTR1, 40631, 0, 0);
    }

    [Fact]
    public void StopHeavyRumble_WithNoDevices_DoesNotAttemptToStopRumble()
    {
        // Arrange
        var sut = CreateSystemUnderTest();

        // Act
        sut.StopHeavyRumble(DEVICEINSTANCEID1);

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(Arg.Any<nint>());
        this.mockLoggingService.Received(1).Error($"No controller device id '{DEVICEINSTANCEID1}' exists.");
    }

    [Fact]
    public void StopHeavyRumble_WithInvalidDevice_DoesNotAttemptToStopRumble()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();
        this.mockSdlInvoker.ClearReceivedCalls();

        // Act
        sut.StopHeavyRumble(INVALIDDEVICEINSTANCEID);

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(Arg.Any<nint>());
        this.mockLoggingService.Received(1).Error($"No controller device id '{INVALIDDEVICEINSTANCEID}' exists.");
    }

    [Fact]
    public void StopHeavyRumble_WhenDeviceDoesNotHaveRumble_DoesNotAttemptToStopRumble()
    {
        // Arrange
        this.mockSdlInvoker.GameControllerHasRumble(DEVICEPTR1).Returns(false);
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();
        this.mockSdlInvoker.ClearReceivedCalls();

        // Act
        sut.StopHeavyRumble(DEVICEINSTANCEID1);

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(DEVICEPTR1);
    }

    [Fact]
    public void StopHeavyRumble_WhenInvoked_StopsRumble()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();

        // Start the heavy rumble so we can test that the correct heavy value is being used as the right parameter
        sut.RumbleLight(62f);
        this.mockSdlInvoker.ClearReceivedCalls();

        // Act
        sut.StopHeavyRumble(DEVICEINSTANCEID1);

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(DEVICEPTR1);
        this.mockSdlInvoker.Received(1).GameControllerRumble(DEVICEPTR1, 0, 40631, 0);
    }

    [Fact]
    public void StopAllRumble_WhenInvokingWithNoId_StopsRumbleForAllDevices()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();
        sut.RumbleLight(DEVICEINSTANCEID1, 25f);
        sut.RumbleHeavy(DEVICEINSTANCEID1, 75f);
        sut.RumbleLight(DEVICEINSTANCEID2, 45f);
        sut.RumbleHeavy(DEVICEINSTANCEID2, 92f);
        this.mockSdlInvoker.ClearReceivedCalls();

        // Act
        sut.StopAllRumble();

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(DEVICEPTR1);
        this.mockSdlInvoker.Received(1).GameControllerRumble(DEVICEPTR1, 49151, 0, 0);
        this.mockSdlInvoker.Received(1).GameControllerRumble(DEVICEPTR1, 0, 0, 0);

        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(DEVICEPTR2);
        this.mockSdlInvoker.Received(1).GameControllerRumble(DEVICEPTR2, 60292, 0, 0);
        this.mockSdlInvoker.Received(1).GameControllerRumble(DEVICEPTR2, 0, 0, 0);
    }

    [Fact]
    public void StopAllRumble_WhenInvokingWithId_StopsRumbleForAllDevices()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();
        sut.RumbleLight(25f);
        sut.RumbleHeavy(75f);
        this.mockSdlInvoker.ClearReceivedCalls();

        // Act
        sut.StopAllRumble(DEVICEINSTANCEID1);

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(DEVICEPTR1);
        this.mockSdlInvoker.Received(1).GameControllerRumble(DEVICEPTR1, 49151, 0, 0);
        this.mockSdlInvoker.Received(1).GameControllerRumble(DEVICEPTR1, 0, 0, 0);
    }

    [Fact]
    public void StopLightRumble_WithNoIdAndNoDevices_DoesNotAttemptToStopRumble()
    {
        // Arrange
        var sut = CreateSystemUnderTest();

        // NOTE: Did not call 'this.updateSubscription.OnReceive()' to make sure no devices exist for the test

        // Act
        sut.StopLightRumble();

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerRumble(Arg.Any<nint>(), Arg.Any<ushort>(), Arg.Any<ushort>(), Arg.Any<uint>());
    }

    [Fact]
    public void StopLightRumble_WithNoIdAndNoEnabledDevices_DoesNotAttemptToStopRumble()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();
        sut.SetEnableState(DEVICEINSTANCEID1, false);
        sut.SetEnableState(DEVICEINSTANCEID2, false);
        this.mockSdlInvoker.ClearReceivedCalls();

        // Act
        sut.StopLightRumble();

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerRumble(Arg.Any<nint>(), Arg.Any<ushort>(), Arg.Any<ushort>(), Arg.Any<uint>());
    }

    [Fact]
    public void StopLightRumble_WithNoIdWhenInvoked_StopsLightRumbleOnPrimaryDevice()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();

        // Start both rumbles so we can test that the heavy value is preserved and the primary device is used
        sut.RumbleLight(50f);
        sut.RumbleHeavy(62f);
        this.mockSdlInvoker.ClearReceivedCalls();

        // Act
        sut.StopLightRumble();

        // Assert
        this.mockSdlInvoker.Received(1).GameControllerRumble(DEVICEPTR1, 40631, 0, 0);
        this.mockSdlInvoker.DidNotReceive().GameControllerRumble(DEVICEPTR2, Arg.Any<ushort>(), Arg.Any<ushort>(), Arg.Any<uint>());
    }

    [Fact]
    public void StopHeavyRumble_WithNoIdAndNoDevices_DoesNotAttemptToStopRumble()
    {
        // Arrange
        var sut = CreateSystemUnderTest();

        // NOTE: Did not call 'this.updateSubscription.OnReceive()' to make sure no devices exist for the test

        // Act
        sut.StopHeavyRumble();

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerRumble(Arg.Any<nint>(), Arg.Any<ushort>(), Arg.Any<ushort>(), Arg.Any<uint>());
    }

    [Fact]
    public void StopHeavyRumble_WithNoIdAndNoEnabledDevices_DoesNotAttemptToStopRumble()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();
        sut.SetEnableState(DEVICEINSTANCEID1, false);
        sut.SetEnableState(DEVICEINSTANCEID2, false);
        this.mockSdlInvoker.ClearReceivedCalls();

        // Act
        sut.StopHeavyRumble();

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerRumble(Arg.Any<nint>(), Arg.Any<ushort>(), Arg.Any<ushort>(), Arg.Any<uint>());
    }

    [Fact]
    public void StopHeavyRumble_WithNoIdWhenInvoked_StopsHeavyRumbleOnPrimaryDevice()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();

        // Start both rumbles so we can test that the light value is preserved and the primary device is used
        sut.RumbleLight(62f);
        sut.RumbleHeavy(50f);
        this.mockSdlInvoker.ClearReceivedCalls();

        // Act
        sut.StopHeavyRumble();

        // Assert
        this.mockSdlInvoker.Received(1).GameControllerRumble(DEVICEPTR1, 0, 40631, 0);
        this.mockSdlInvoker.DidNotReceive().GameControllerRumble(DEVICEPTR2, Arg.Any<ushort>(), Arg.Any<ushort>(), Arg.Any<uint>());
    }
    #endregion

    #region Reactable Tests
    [Fact]
    public void ReactableInit_WhenSdlFailsToInit_LogsError()
    {
        // Arrange
        this.mockSdlInvoker.Init().Returns(false);
        _ = CreateSystemUnderTest();

        // Act
        this.initSubscription.OnReceive();

        // Assert
        this.mockLoggingService.Error("Failed to initialize SDL for game controllers.");
    }

    [Fact]
    public void ReactableInit_WithNotSupportedPlatform_ThrowsException()
    {
        // Arrange
        this.mockPlatform.CurrentPlatform.Returns(default(OSPlatform));

        _ = CreateSystemUnderTest();

        // Act
        var act = () => this.initSubscription.OnReceive();

        // Assert
        act.ShouldThrow<PlatformNotSupportedException>()
            .Message.ShouldBe("The platform is not supported");
    }

    [Fact]
    public void ReactableInit_WhenInvokedOnLinux_InitializesControllerAndLoadsMappings()
    {
        // Arrange
        var deviceDbData = new TextResourceLoaderService().LoadResource("game-controller-db.txt");

        this.mockResourceLoaderService.LoadResource(Arg.Any<string>()).Returns(deviceDbData);
        this.mockPlatform.CurrentPlatform.Returns(OSPlatform.Linux);
        this.mockSdlInvoker.GameControllerAddMapping(Arg.Any<string>())
            .Returns(callInfo =>
            {
                var mapping = callInfo.Arg<string>();

                if (mapping.StartsWith("030000006f0e00000103000000020000"))
                {
                    return -1;
                }
                else if (mapping.StartsWith("030000006f0e000001f5000010010000"))
                {
                    return 0;
                }
                else if (mapping.StartsWith("030000006d0400001fc2000005030000"))
                {
                    return 123;
                }
                else
                {
                    return 1;
                }
            });

        _ = CreateSystemUnderTest();

        // Act
        // Invoke twice to make sure that SDL is not initialized more than once
        this.initSubscription.OnReceive();
        this.initSubscription.OnReceive();

        // Assert
        this.mockSdlInvoker.Received(1).Init();
        this.mockResourceLoaderService.Received(1).LoadResource("game-controller-db.txt");

        var calls = this.mockSdlInvoker.ReceivedCalls()
            .Where(c => c.GetMethodInfo().Name == nameof(ISdlInvoker.GameControllerAddMapping))
            .Select(c => (string)c.GetArguments()[0]!)
            .ToList();

        calls.Count.ShouldBe(766);
        calls.ShouldAllBe(l => l.Contains("platform:Linux"));

        // one known Linux mapping
        calls.ShouldContain(l => l.StartsWith("03000000c82d00000090000011010000"));
        calls.ShouldNotContain(l => l.Contains("platform:Windows"));
        calls.ShouldNotContain(l => l.Contains("platform:Android"));
        calls.ShouldNotContain(l => l.Contains("platform:Mac OS X"));
        calls.ShouldNotContain(l => l.Contains("platform:iOS"));

        this.mockLoggingService.Received(1).Warning("A controller mapping item is malformed which cannot be parsed.");
        this.mockLoggingService.Received(1).DebugWriteLine($"Total Game Controller Mappings Added: 763");
        this.mockLoggingService.Received(1).DebugWriteLine($"Total Game Controller Mappings Updated: 1");
    }

    [Fact]
    public void ReactableInit_WhenInvokedOnWindows_InitializesControllerAndLoadsMappings()
    {
        // Arrange
        var deviceDbData = new TextResourceLoaderService().LoadResource("game-controller-db.txt");

        this.mockResourceLoaderService.LoadResource(Arg.Any<string>()).Returns(deviceDbData);
        this.mockPlatform.CurrentPlatform.Returns(OSPlatform.Windows);
        this.mockSdlInvoker.GameControllerAddMapping(Arg.Any<string>())
            .Returns(callInfo =>
            {
                var mapping = callInfo.Arg<string>();

                return mapping.StartsWith("03000000120c00001307000000000000")
                    ? -1
                    : 1;
            });

        _ = CreateSystemUnderTest();

        // Act
        this.initSubscription.OnReceive();

        // Assert
        this.mockSdlInvoker.Received(1).Init();
        this.mockResourceLoaderService.Received(1).LoadResource("game-controller-db.txt");
        this.mockSdlInvoker.Received(877).GameControllerAddMapping(Arg.Any<string>());

        var calls = this.mockSdlInvoker.ReceivedCalls()
            .Where(c => c.GetMethodInfo().Name == nameof(ISdlInvoker.GameControllerAddMapping))
            .Select(c => (string)c.GetArguments()[0]!)
            .ToList();

        calls.Count.ShouldBe(877);
        calls.ShouldAllBe(l => l.Contains("platform:Windows"));

        // one known Linux mapping
        calls.ShouldContain(l => l.StartsWith("03000000c82d00003038000000000000"));
        calls.ShouldNotContain(l => l.Contains("platform:Linux"));
        calls.ShouldNotContain(l => l.Contains("platform:Android"));
        calls.ShouldNotContain(l => l.Contains("platform:Mac OS X"));
        calls.ShouldNotContain(l => l.Contains("platform:iOS"));

        this.mockLoggingService.Received(1).Warning("A controller mapping item is malformed which cannot be parsed.");
        this.mockLoggingService.Received(1).DebugWriteLine($"Total Game Controller Mappings Added: 876");
        this.mockLoggingService.Received(1).DebugWriteLine($"Total Game Controller Mappings Updated: 0");
    }

    [Fact]
    public void ReactableInit_WhenInvokedOnOSX_InitializesControllerAndLoadsMappings()
    {
        // Arrange
        var deviceDbData = new TextResourceLoaderService().LoadResource("game-controller-db.txt");

        this.mockResourceLoaderService.LoadResource(Arg.Any<string>()).Returns(deviceDbData);
        this.mockPlatform.CurrentPlatform.Returns(OSPlatform.OSX);
        this.mockSdlInvoker.GameControllerAddMapping(Arg.Any<string>())
            .Returns(callInfo =>
            {
                var mapping = callInfo.Arg<string>();

                return mapping.StartsWith("03000000632500002305000000010000")
                    ? -1
                    : 1;
            });

        _ = CreateSystemUnderTest();

        // Act
        this.initSubscription.OnReceive();

        // Assert
        this.mockSdlInvoker.Received(1).Init();
        this.mockResourceLoaderService.Received(1).LoadResource("game-controller-db.txt");

        var calls = this.mockSdlInvoker.ReceivedCalls()
            .Where(c => c.GetMethodInfo().Name == nameof(ISdlInvoker.GameControllerAddMapping))
            .Select(c => (string)c.GetArguments()[0]!)
            .ToList();

        calls.Count.ShouldBe(337);
        calls.ShouldAllBe(l => l.Contains("platform:Mac OS X"));

        // one known Linux mapping
        calls.ShouldContain(l => l.StartsWith("030000008a3500000302000000010000"));
        calls.ShouldNotContain(l => l.Contains("platform:Windows"));
        calls.ShouldNotContain(l => l.Contains("platform:Linux"));
        calls.ShouldNotContain(l => l.Contains("platform:Android"));
        calls.ShouldNotContain(l => l.Contains("platform:iOS"));

        this.mockLoggingService.Received(1).Warning("A controller mapping item is malformed which cannot be parsed.");
        this.mockLoggingService.Received(1).DebugWriteLine($"Total Game Controller Mappings Added: 336");
        this.mockLoggingService.Received(1).DebugWriteLine($"Total Game Controller Mappings Updated: 0");
    }

    [Fact]
    public void ReactableUpdate_WhenStickIsInDeadZone_ReturnsCorrectResult()
    {
        // Arrange
        this.mockSdlInvoker.GameControllerGetAxis(DEVICEPTR1, GameControllerAxis.Leftx)
            .Returns((short)2800);
        this.mockSdlInvoker.GameControllerGetAxis(DEVICEPTR1, GameControllerAxis.Lefty)
            .Returns((short)2900);
        this.mockSdlInvoker.GameControllerGetAxis(DEVICEPTR1, GameControllerAxis.Rightx)
            .Returns((short)3000);
        this.mockSdlInvoker.GameControllerGetAxis(DEVICEPTR1, GameControllerAxis.Righty)
            .Returns((short)3100);

        var sut = CreateSystemUnderTest();

        // Act
        this.updateSubscription.OnReceive();
        var actual = sut.GetState(DEVICEINSTANCEID1);

        // Assert
        actual.GetThumbStickX(ThumbSticks.Left).ShouldBe(0);
        actual.GetThumbStickY(ThumbSticks.Left).ShouldBe(0);
        actual.GetThumbStickX(ThumbSticks.Right).ShouldBe(0);
        actual.GetThumbStickY(ThumbSticks.Right).ShouldBe(0);
    }

    [Fact]
    public void ReactableUpdate_WhenDeviceHasNoRumble_LogsWarning()
    {
        // Arrange
        this.mockSdlInvoker.GameControllerHasRumble(DEVICEPTR1).Returns(false);
        _ = CreateSystemUnderTest();

        // Act
        this.updateSubscription.OnReceive();

        // Assert
        this.mockLoggingService.Received(1).Warning($"The controller device id '{DEVICEINSTANCEID1}' does not have rumble capability.");
    }

    [Fact]
    public void ReactableUpdate_WhenAxesAreStillAndXAxisIsGreaterThanGravity_CorrectsForErrorAndTime()
    {
        // Arrange
        this.mockSdlInvoker.GameControllerGetSensorData(DEVICEPTR1, SensorType.Accel, ref Arg.Any<float[]>())
            .Returns(callInfo =>
            {
                callInfo[2] = new float[] { 5f, 5f, 6f };

                return 0;
            });

        var sut = CreateSystemUnderTest();

        // Act
        this.updateSubscription.OnReceive();
        var actual = sut.GetState(DEVICEINSTANCEID1);

        // Assert
        actual.Sensor.TiltX.ShouldBe(11.035156f);
        actual.Sensor.TiltY.ShouldBe(20.168121f);
        actual.Sensor.TiltZ.ShouldBe(30.72409f);
    }

    [Fact]
    public void ReactableUpdate_WhenAxesAreStillAndZAxisIsGreaterThanGravity_CorrectsForErrorAndTime()
    {
        // Arrange
        this.mockSdlInvoker.GameControllerGetSensorData(DEVICEPTR1, SensorType.Accel, ref Arg.Any<float[]>())
            .Returns(callInfo =>
            {
                callInfo[2] = new float[] { 5f, 5f, 6f };

                return 0;
            });

        var sut = CreateSystemUnderTest();

        // Act
        this.updateSubscription.OnReceive();
        var actual = sut.GetState(DEVICEINSTANCEID1);

        // Assert
        actual.Sensor.TiltZ.ShouldBe(30.72409f);
    }

    [Fact]
    public void ReactableUpdate_WhenRemovingDevice_RemovesDevice()
    {
        // Arrange
        var removeDevice2Event = new Event
        {
            Cdevice = new ControllerDeviceEvent { Which = DEVICEINSTANCEID2 },

            // NOTE: This must be the last property in the Event struct creation for mocking
            Type = (uint)EventType.Controllerdeviceremoved,
        };

        this.sdlEvents.Enqueue(removeDevice2Event);

        this.mockSdlInvoker
            .PollEvent(ref Arg.Any<Event>())
            .Returns(callInfo =>
            {
                if (this.sdlEvents.Count == 0)
                {
                    return 0;
                }

                callInfo[0] = this.sdlEvents.Dequeue();

                return 1;
            });

        var sut = CreateSystemUnderTest();

        // Act
        this.updateSubscription.OnReceive();
        var actual = sut.GetState(DEVICEINSTANCEID2);

        // Assert
        actual.Name.ShouldBeEmpty();
        actual.Enabled.ShouldBeFalse();
        actual.HasSensors.ShouldBeFalse();
        actual.SensorsEnabled.ShouldBeFalse();
        actual.HasRumble.ShouldBeFalse();
        actual.IsConnected.ShouldBeFalse();
        actual.InstanceId.ShouldBe(-1);
        actual.Guid.ShouldBe(Guid.Empty);
    }

    [Fact]
    public void ReactableUpdate_WhenLightRumbleExpires_KeepsHeavyRumbleGoingUntilFinished()
    {
        // Arrange
        var timeElapsed = new TimeSpan(0, 0, 0, 0, 6_000);
        this.mockStopWatch.Elapsed.Returns(timeElapsed);
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();
        sut.RumbleHeavy(DEVICEINSTANCEID1, 75f, 10_000);
        sut.RumbleLight(DEVICEINSTANCEID1, 25f, 5_000);
        this.mockSdlInvoker.ClearReceivedCalls();

        // Act
        this.updateSubscription.OnReceive();

        // Assert
        this.mockSdlInvoker.Received(1).GameControllerRumble(DEVICEPTR1, 49151, 0, 4000);
    }

    [Fact]
    public void ReactableUpdate_WhenHeavyRumbleExpires_KeepsLightRumbleGoingUntilFinished()
    {
        // Arrange
        var timeElapsed = new TimeSpan(0, 0, 0, 0, 5_000);
        this.mockStopWatch.Elapsed.Returns(timeElapsed);
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();
        sut.RumbleHeavy(DEVICEINSTANCEID1, 35f, 4_000);
        sut.RumbleLight(DEVICEINSTANCEID1, 65f, 11_000);
        this.mockSdlInvoker.ClearReceivedCalls();

        // Act
        this.updateSubscription.OnReceive();

        // Assert
        this.mockSdlInvoker.Received(1).GameControllerRumble(DEVICEPTR1, 0, 42597, 6000);
    }

    [Fact]
    public void InitSubscription_WhenUnsubscribing_Unsubscribes()
    {
        // Arrange
        _ = CreateSystemUnderTest();

        // Act
        this.initSubscription.OnUnsubscribe();

        // Assert
        this.initUnsubscriber.Received(1).Dispose();
    }

    [Fact]
    public void UpdateSubscription_WhenUnsubscribing_Unsubscribes()
    {
        // Arrange
        _ = CreateSystemUnderTest();

        // Act
        this.updateSubscription.OnUnsubscribe();

        // Assert
        this.updateUnsubscriber.Received(1).Dispose();
    }

    [Fact]
    public void ShutDownSubscription_WhenUnsubscribing_Unsubscribes()
    {
        // Arrange
        _ = CreateSystemUnderTest();

        // Act
        this.shutDownSubscription.OnUnsubscribe();

        // Assert
        this.shutDownUnsubscriber.Received(1).Dispose();
    }

    [Fact]
    public void ShutDownSubscription_WhenInvoked_StopsRumbleAndClosesControllersAndQuitsSDL()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.updateSubscription.OnReceive();

        sut.RumbleLight(DEVICEINSTANCEID1, 25, 5_000);
        sut.RumbleHeavy(DEVICEINSTANCEID1, 75, 5_000);
        sut.RumbleLight(DEVICEINSTANCEID2, 25, 5_000);
        sut.RumbleHeavy(DEVICEINSTANCEID2, 75, 5_000);
        this.mockSdlInvoker.ClearReceivedCalls();

        // Act
        this.shutDownSubscription.OnReceive();

        // Assert
        this.mockSdlInvoker.DidNotReceive().GameControllerHasRumble(Arg.Any<nint>());
        this.mockSdlInvoker.Received(4).GameControllerRumble(Arg.Any<nint>(), Arg.Any<ushort>(), Arg.Any<ushort>(), Arg.Any<uint>());
        this.mockSdlInvoker.Received(1).GameControllerClose(DEVICEPTR1);
        this.mockSdlInvoker.Received(1).GameControllerClose(DEVICEPTR2);
        this.mockSdlInvoker.Received(1).QuitSubSystem();
    }
    #endregion

    /// <summary>
    /// Clears the sdl events.
    /// </summary>
    private void ClearControllerDeviceEvents() => this.sdlEvents.Clear();

    /// <summary>
    /// Mocks all of the controller devices.
    /// </summary>
    private void MockControllerDevices(string device1Name = null, string device2Name = null)
    {
        var addDevice1Event = new Event
        {
            Cdevice = new ControllerDeviceEvent { Which = DEVICEINDEX1 },

            // NOTE: This must be the last property in the Event struct creation for mocking
            Type = (uint)EventType.Controllerdeviceadded,
        };

        var addDevice2Event = new Event
        {
            Cdevice = new ControllerDeviceEvent { Which = DEVICEINDEX2 },

            // NOTE: This must be the last property in the Event struct creation for mocking
            Type = (uint)EventType.Controllerdeviceadded,
        };

        this.sdlEvents.Enqueue(addDevice1Event);
        this.sdlEvents.Enqueue(addDevice2Event);

        this.mockSdlInvoker
            .PollEvent(ref Arg.Any<Event>())
            .Returns(callInfo =>
            {
                if (this.sdlEvents.Count == 0)
                {
                    return 0;
                }

                callInfo[0] = this.sdlEvents.Dequeue();

                return 1;
            });

        device1Name = string.IsNullOrEmpty(device1Name) ? DEVICENAME1 : device1Name;
        device2Name = string.IsNullOrEmpty(device2Name) ? DEVICENAME2 : device2Name;

        // Mock all of the device information for device 1
        this.mockSdlInvoker.JoystickGetDeviceInstanceID(DEVICEINDEX1).Returns(DEVICEINSTANCEID1);
        this.mockSdlInvoker.GetGuidFromInstanceId(DEVICEINSTANCEID1).Returns(this.deviceGuid1);
        this.mockSdlInvoker.GameControllerOpen(DEVICEINDEX1).Returns(DEVICEPTR1);
        this.mockSdlInvoker.GameControllerName(DEVICEPTR1).Returns(device1Name);

        // Mock all of the device information for device 2
        this.mockSdlInvoker.JoystickGetDeviceInstanceID(DEVICEINDEX2).Returns(DEVICEINSTANCEID2);
        this.mockSdlInvoker.GetGuidFromInstanceId(DEVICEINSTANCEID2).Returns(this.deviceGuid2);
        this.mockSdlInvoker.GameControllerOpen(DEVICEINDEX2).Returns(DEVICEPTR2);
        this.mockSdlInvoker.GameControllerName(DEVICEPTR2).Returns(device2Name);
    }

    /// <summary>
    /// Mocks the gyro sensor data.
    /// </summary>
    private void MockGyroData()
    {
        // Set the gyro data to be returned for the device
        this.mockSdlInvoker.GameControllerGetSensorData(
            DEVICEPTR1,
            SensorType.Gyro,
            ref Arg.Any<float[]>())
        .Returns(callInfo =>
        {
            callInfo[2] = new float[] { 11f, 22f, 33f };

            return 0;
        });
    }

    /// <summary>
    /// Mocks the acceleration sensor data.
    /// </summary>
    private void MockAccelData()
    {
        // Set the accel data to be returned for the device
        this.mockSdlInvoker.GameControllerGetSensorData(
            DEVICEPTR1,
            SensorType.Accel,
            ref Arg.Any<float[]>())
        .Returns(callInfo =>
        {
            callInfo[2] = new float[] { 44f, 55f, 66f };

            return 0;
        });
    }

    /// <summary>
    /// Creates a new instance of <see cref="GameController"/> for the purpose of testing.
    /// </summary>
    /// <returns>The instance to test.</returns>
    private VGameController CreateSystemUnderTest() =>
        new(this.mockSdlInvoker,
            this.mockPlatform,
            this.mockResourceLoaderService,
            this.mockReactableFactory,
            this.mockStopWatch,
            this.mockLoggingService);
}
