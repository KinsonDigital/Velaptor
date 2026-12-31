// <copyright file="KeyboardTests.cs" company="KinsonDigital">
// Copyright (c) KinsonDigital. All rights reserved.
// </copyright>

namespace VelaptorTests.Input;

using System;
using System.Collections.Generic;
using Carbonate.Core.NonDirectional;
using Carbonate.NonDirectional;
using NSubstitute;
using Shouldly;
using Silk.NET.Input;
using Velaptor;
using Velaptor.Factories;
using Velaptor.Input;
using Xunit;

/// <summary>
/// Tests the <see cref="Keyboard"/> class.
/// </summary>
public class KeyboardTests
{
    private const string DEVICENAME = "Silk.NET Keyboard (via GLFW)";
    private readonly INativeInputFactory mockInputFactory;
    private readonly IReactableFactory mockReactableFactory;
    private readonly IInputContext mockInputContext;
    private readonly IKeyboard mockKeyboard;
    private readonly IPushReactable eventsReactable;
    private readonly IDisposable initUnsubscriber;
    private readonly IDisposable shutDownUnsubscriber;
    private IReceiveSubscription? initSubscription;
    private IReceiveSubscription? shutDownSubscription;

    /// <summary>
    /// Initializes a new instance of the <see cref="KeyboardTests"/> class.
    /// </summary>
    public KeyboardTests()
    {
        this.initUnsubscriber = Substitute.For<IDisposable>();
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

                if (subscription.Id == PushNotifications.SystemShuttingDownId)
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
                else if (subscription.Id == PushNotifications.SystemShuttingDownId)
                {
                    this.shutDownSubscription = subscription;
                }
                else
                {
                    throw new Exception($"The ID '{subscription.Id}' is incorrect or not setup for proper testing.");
                }
            });

        this.mockReactableFactory = Substitute.For<IReactableFactory>();
        this.mockReactableFactory.CreateNoDataPushReactable().Returns(this.eventsReactable);

        this.mockKeyboard = Substitute.For<IKeyboard>();
        this.mockKeyboard.Name.Returns(DEVICENAME);

        this.mockInputContext = Substitute.For<IInputContext>();
        this.mockInputContext.Keyboards.Returns(new List<IKeyboard> { this.mockKeyboard });

        this.mockInputFactory = Substitute.For<INativeInputFactory>();
        this.mockInputFactory.CreateInput().Returns(this.mockInputContext);
    }

    #region Constructor Tests
    [Fact]
    public void Ctor_WithNullInputFactoryParam_ThrowsException()
    {
        // Arrange & Act
        var act = () =>
        {
            _ = new Keyboard(null, this.mockReactableFactory);
        };

        // Assert
        var exception = act.ShouldThrow<ArgumentNullException>();
        exception.Message.ShouldBe("Value cannot be null. (Parameter 'inputFactory')");
    }

    [Fact]
    public void Ctor_WithNullReactableFactoryParam_ThrowsException()
    {
        // Arrange & Act
        var act = () =>
        {
            _ = new Keyboard(this.mockInputFactory, null);
        };

        // Assert
        var exception = act.ShouldThrow<ArgumentNullException>();
        exception.Message.ShouldBe("Value cannot be null. (Parameter 'reactableFactory')");
    }

    [Fact]
    public void Ctor_WhenInvoked_SubscribesToNotifications()
    {
        // Arrange & Act
        _ = CreateSystemUnderTest();

        // Assert
        this.initSubscription.ShouldNotBeNull();
        this.initSubscription.Id.ShouldBe(PushNotifications.WgpuReady);
        this.shutDownSubscription.ShouldNotBeNull();
        this.shutDownSubscription.Id.ShouldBe(PushNotifications.SystemShuttingDownId);
    }
    #endregion

    #region Prop Tests
    [Fact]
    public void TotalDevices_BeforeInitialization_ReturnsZero()
    {
        // Arrange
        var sut = CreateSystemUnderTest();

        // Act
        var actual = sut.TotalDevices;

        // Assert
        actual.ShouldBe(0);
    }

    [Fact]
    public void TotalDevices_AfterInitialization_ReturnsOne()
    {
        // Arrange
        var sut = CreateSystemUnderTest();

        // Act
        this.initSubscription.OnReceive();

        // Assert
        sut.TotalDevices.ShouldBe(1);
    }

    [Fact]
    public void DeviceIdsAndNames_BeforeInitialization_ReturnsEmpty()
    {
        // Arrange
        var sut = CreateSystemUnderTest();

        // Act
        var actual = sut.DeviceIdsAndNames;

        // Assert
        actual.ShouldBeEmpty();
    }

    [Fact]
    public void DeviceIdsAndNames_AfterInitialization_ReturnsCorrectResult()
    {
        // Arrange
        var sut = CreateSystemUnderTest();

        // Act
        this.initSubscription.OnReceive();
        var actual = sut.DeviceIdsAndNames;

        // Assert
        actual.ShouldHaveSingleItem().ShouldBe((0, DEVICENAME));
    }
    #endregion

    #region Method Tests
    [Fact]
    public void GetDeviceName_WithKeyboardNotInitialized_ReturnsEmptyString()
    {
        // Arrange
        var sut = CreateSystemUnderTest();

        // Act
        var actual = sut.GetDeviceName(0);

        // Assert
        actual.ShouldBeEmpty();
    }

    [Fact]
    public void GetDeviceName_WhenDeviceExists_ReturnsDeviceName()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.initSubscription.OnReceive();

        // Act
        var actual = sut.GetDeviceName(0);

        // Assert
        actual.ShouldBe(DEVICENAME);
    }

    [Fact]
    public void GetDeviceName_WhenDeviceDoesNotExist_ReturnsEmptyString()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.initSubscription.OnReceive();

        // Act
        var actual = sut.GetDeviceName(123);

        // Assert
        actual.ShouldBeEmpty();
    }

    [Fact]
    public void KeyDown_WhenInvoked_SetsKeyToDownPosition()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.initSubscription.OnReceive();

        // Act
        this.mockKeyboard.KeyDown += Raise.Event<Action<IKeyboard, Key, int>>(this.mockKeyboard, Key.A, 0);

        // Assert
        sut.GetPrimaryState().IsKeyDown(KeyCode.A).ShouldBeTrue();
        sut.GetState(0).IsKeyDown(KeyCode.A).ShouldBeTrue();
    }

    [Fact]
    public void KeyUp_WhenInvoked_SetsKeyToUpPosition()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.initSubscription.OnReceive();
        this.mockKeyboard.KeyDown += Raise.Event<Action<IKeyboard, Key, int>>(this.mockKeyboard, Key.A, 0);

        // Act
        this.mockKeyboard.KeyUp += Raise.Event<Action<IKeyboard, Key, int>>(this.mockKeyboard, Key.A, 0);

        // Assert
        sut.GetPrimaryState().IsKeyUp(KeyCode.A).ShouldBeTrue();
    }

    [Fact]
    public void GetPrimaryState_WhenKeyStateChanges_ReturnsSnapshot()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.initSubscription.OnReceive();
        this.mockKeyboard.KeyDown += Raise.Event<Action<IKeyboard, Key, int>>(this.mockKeyboard, Key.A, 0);
        var previousState = sut.GetPrimaryState();

        // Act
        this.mockKeyboard.KeyUp += Raise.Event<Action<IKeyboard, Key, int>>(this.mockKeyboard, Key.A, 0);

        // Assert
        previousState.IsKeyDown(KeyCode.A).ShouldBeTrue();
        sut.GetPrimaryState().IsKeyUp(KeyCode.A).ShouldBeTrue();
    }

    [Fact]
    public void GetState_WithInvalidDeviceId_ReturnsDefaultState()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.initSubscription.OnReceive();
        this.mockKeyboard.KeyDown += Raise.Event<Action<IKeyboard, Key, int>>(this.mockKeyboard, Key.A, 0);

        // Act
        var actual = sut.GetState(-123456);

        // Assert
        actual.IsKeyUp(KeyCode.A).ShouldBeTrue();
    }
    #endregion

    #region Reactable Tests
    [Fact]
    public void ReactableInit_WhenWgpuReadyNotificationReceived_SubscribesToKeyboardEvents()
    {
        // Arrange
        _ = CreateSystemUnderTest();

        // Act
        this.initSubscription.OnReceive();

        // Assert
        this.mockInputFactory.Received(1).CreateInput();
        this.mockKeyboard.Received(1).KeyDown += Arg.Any<Action<IKeyboard, Key, int>>();
        this.mockKeyboard.Received(1).KeyUp += Arg.Any<Action<IKeyboard, Key, int>>();
    }

    [Fact]
    public void ReactableInit_WhenInvokedTwice_DoesNotDuplicateSubscriptions()
    {
        // Arrange
        var sut = CreateSystemUnderTest();

        // Act
        this.initSubscription.OnReceive();
        this.initSubscription.OnReceive();

        // Assert
        this.mockInputFactory.Received(1).CreateInput();
        this.mockKeyboard.Received(1).KeyDown += Arg.Any<Action<IKeyboard, Key, int>>();
        this.mockKeyboard.Received(1).KeyUp += Arg.Any<Action<IKeyboard, Key, int>>();
        sut.TotalDevices.ShouldBe(1);
    }

    [Fact]
    public void ReactableShutdown_WhenSystemShuttingDownNotificationReceived_CleansUp()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.initSubscription.OnReceive();
        this.mockKeyboard.KeyDown += Raise.Event<Action<IKeyboard, Key, int>>(this.mockKeyboard, Key.A, 0);

        // Act
        this.shutDownSubscription.OnReceive();

        // Assert
        this.mockKeyboard.Received(1).KeyDown -= Arg.Any<Action<IKeyboard, Key, int>>();
        this.mockKeyboard.Received(1).KeyUp -= Arg.Any<Action<IKeyboard, Key, int>>();
        sut.TotalDevices.ShouldBe(0);
        sut.DeviceIdsAndNames.ShouldBeEmpty();
        sut.GetDeviceName(0).ShouldBeEmpty();
        sut.GetPrimaryState().IsKeyUp(KeyCode.A).ShouldBeTrue();
    }

    [Fact]
    public void ReactableShutdown_WhenKeyboardNotInitialized_DoesNotThrowException()
    {
        // Arrange
        var sut = CreateSystemUnderTest();

        // Act
        var act = () => this.shutDownSubscription.OnReceive();

        // Assert
        Should.NotThrow(act);
        sut.TotalDevices.ShouldBe(0);
    }
    #endregion

    /// <summary>
    /// Creates a new instance of <see cref="Keyboard"/> for the purpose of testing.
    /// </summary>
    /// <returns>The instance to test.</returns>
    private Keyboard CreateSystemUnderTest() => new(this.mockInputFactory, this.mockReactableFactory);
}
