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
using ISilkKeyboard = Silk.NET.Input.IKeyboard;

/// <summary>
/// Tests the <see cref="Keyboard"/> class.
/// </summary>
public class KeyboardTests
{
    private const string DEVICENAME = "Silk.NET Keyboard (via GLFW)";
    private readonly INativeInputFactory mockInputFactory;
    private readonly IReactableFactory mockReactableFactory;
    private readonly IInputContext mockInputContext;
    private readonly ISilkKeyboard mockKeyboard;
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

        this.mockKeyboard = Substitute.For<ISilkKeyboard>();
        this.mockKeyboard.Name.Returns(DEVICENAME);

        this.mockInputContext = Substitute.For<IInputContext>();
        this.mockInputContext.Keyboards.Returns(new List<ISilkKeyboard> { this.mockKeyboard });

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

    #endregion

    #region Method Tests
    [Fact]
    public void KeyDown_WhenInvoked_SetsKeyToDownPosition()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.initSubscription.OnReceive();

        // Act
        this.mockKeyboard.KeyDown += Raise.Event<Action<ISilkKeyboard, Key, int>>(this.mockKeyboard, Key.A, 0);

        // Assert
        sut.GetState().IsKeyDown(KeyCode.A).ShouldBeTrue();
    }

    [Fact]
    public void KeyUp_WhenInvoked_SetsKeyToUpPosition()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.initSubscription.OnReceive();
        this.mockKeyboard.KeyDown += Raise.Event<Action<ISilkKeyboard, Key, int>>(this.mockKeyboard, Key.A, 0);

        // Act
        this.mockKeyboard.KeyUp += Raise.Event<Action<ISilkKeyboard, Key, int>>(this.mockKeyboard, Key.A, 0);

        // Assert
        sut.GetState().IsKeyUp(KeyCode.A).ShouldBeTrue();
    }

    [Fact]
    public void GetState_WhenInvoked_ReturnsCorrectState()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.initSubscription.OnReceive();
        this.mockKeyboard.KeyDown += Raise.Event<Action<ISilkKeyboard, Key, int>>(this.mockKeyboard, Key.A, 0);

        // Act
        var actual = sut.GetState();

        // Assert
        actual.IsKeyDown(KeyCode.A).ShouldBeTrue();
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
        this.mockKeyboard.Received(1).KeyDown += Arg.Any<Action<ISilkKeyboard, Key, int>>();
        this.mockKeyboard.Received(1).KeyUp += Arg.Any<Action<ISilkKeyboard, Key, int>>();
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
        this.mockKeyboard.Received(1).KeyDown += Arg.Any<Action<ISilkKeyboard, Key, int>>();
        this.mockKeyboard.Received(1).KeyUp += Arg.Any<Action<ISilkKeyboard, Key, int>>();
    }

    [Fact]
    public void ReactableShutdown_WhenSystemShuttingDownNotificationReceived_CleansUp()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.initSubscription.OnReceive();
        this.mockKeyboard.KeyDown += Raise.Event<Action<ISilkKeyboard, Key, int>>(this.mockKeyboard, Key.A, 0);

        // Act
        this.shutDownSubscription.OnReceive();

        // Assert
        this.mockKeyboard.Received(1).KeyDown -= Arg.Any<Action<ISilkKeyboard, Key, int>>();
        this.mockKeyboard.Received(1).KeyUp -= Arg.Any<Action<ISilkKeyboard, Key, int>>();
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
    }
    #endregion

    /// <summary>
    /// Creates a new instance of <see cref="Keyboard"/> for the purpose of testing.
    /// </summary>
    /// <returns>The instance to test.</returns>
    private Keyboard CreateSystemUnderTest() => new(this.mockInputFactory, this.mockReactableFactory);
}
