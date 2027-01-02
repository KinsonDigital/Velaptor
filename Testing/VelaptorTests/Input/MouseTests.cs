// <copyright file="MouseTests.cs" company="KinsonDigital">
// Copyright (c) KinsonDigital. All rights reserved.
// </copyright>

namespace VelaptorTests.Input;

using System;
using System.Drawing;
using System.Numerics;
using Carbonate.Core.NonDirectional;
using Carbonate.NonDirectional;
using NSubstitute;
using Shouldly;
using Silk.NET.Input;
using Velaptor;
using Velaptor.Factories;
using Velaptor.Input;
using Xunit;
using ISilkMouse = Silk.NET.Input.IMouse;
using SilkMouseButton = Silk.NET.Input.MouseButton;
using VelaptorMouseButton = Velaptor.Input.MouseButton;

/// <summary>
/// Tests the <see cref="Mouse"/> class.
/// </summary>
public class MouseTests
{
    private const string DEVICENAME = "Silk.NET Mouse (via GLFW)";
    private readonly INativeInputFactory mockInputFactory;
    private readonly IReactableFactory mockReactableFactory;
    private readonly IInputContext mockInputContext;
    private readonly ISilkMouse mockMouse;
    private readonly IPushReactable eventsReactable;
    private readonly IDisposable initUnsubscriber;
    private readonly IDisposable shutDownUnsubscriber;
    private IReceiveSubscription? initSubscription;
    private IReceiveSubscription? shutDownSubscription;

    /// <summary>
    /// Initializes a new instance of the <see cref="MouseTests"/> class.
    /// </summary>
    public MouseTests()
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

        this.mockMouse = Substitute.For<ISilkMouse>();
        this.mockMouse.Name.Returns(DEVICENAME);

        this.mockInputContext = Substitute.For<IInputContext>();
        this.mockInputContext.Mice.Returns([this.mockMouse]);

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
            _ = new Mouse(null, this.mockReactableFactory);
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
            _ = new Mouse(this.mockInputFactory, null);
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
    public void Init_WhenWgpuReadyNotificationReceived_SubscribesToMouseEvents()
    {
        // Arrange
        _ = CreateSystemUnderTest();

        // Act
        this.initSubscription!.OnReceive();

        // Assert
        this.mockInputFactory.Received(1).CreateInput();
        this.mockMouse.Received(1).MouseDown += Arg.Any<Action<ISilkMouse, SilkMouseButton>>();
        this.mockMouse.Received(1).MouseUp += Arg.Any<Action<ISilkMouse, SilkMouseButton>>();
        this.mockMouse.Received(1).MouseMove += Arg.Any<Action<ISilkMouse, Vector2>>();
        this.mockMouse.Received(1).Scroll += Arg.Any<Action<ISilkMouse, ScrollWheel>>();
    }

    [Fact]
    public void Init_WhenInvokedTwice_DoesNotDuplicateSubscriptions()
    {
        // Arrange
        _ = CreateSystemUnderTest();

        // Act
        this.initSubscription!.OnReceive();
        this.initSubscription.OnReceive();

        // Assert
        this.mockInputFactory.Received(1).CreateInput();
        this.mockMouse.Received(1).MouseDown += Arg.Any<Action<ISilkMouse, SilkMouseButton>>();
        this.mockMouse.Received(1).MouseUp += Arg.Any<Action<ISilkMouse, SilkMouseButton>>();
        this.mockMouse.Received(1).MouseMove += Arg.Any<Action<ISilkMouse, Vector2>>();
        this.mockMouse.Received(1).Scroll += Arg.Any<Action<ISilkMouse, ScrollWheel>>();
    }

    [Theory]
    [InlineData(SilkMouseButton.Left, VelaptorMouseButton.LeftButton)]
    [InlineData(SilkMouseButton.Right, VelaptorMouseButton.RightButton)]
    [InlineData(SilkMouseButton.Middle, VelaptorMouseButton.MiddleButton)]
    public void MouseDown_WhenInvoked_SetsCorrectButtonToDownPosition(
        SilkMouseButton silkButton,
        VelaptorMouseButton expectedButton)
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.initSubscription!.OnReceive();

        // Act
        this.mockMouse.MouseDown += Raise.Event<Action<ISilkMouse, SilkMouseButton>>(this.mockMouse, silkButton);

        // Assert
        var state = sut.GetState();

        foreach (var button in Enum.GetValues<VelaptorMouseButton>())
        {
            state.IsButtonDown(button).ShouldBe(button == expectedButton);
            state.GetButtonState(button).ShouldBe(button == expectedButton);
        }
    }

    [Theory]
    [InlineData(SilkMouseButton.Left, VelaptorMouseButton.LeftButton)]
    [InlineData(SilkMouseButton.Right, VelaptorMouseButton.RightButton)]
    [InlineData(SilkMouseButton.Middle, VelaptorMouseButton.MiddleButton)]
    public void MouseUp_WhenInvoked_SetsCorrectButtonToUpPosition(
        SilkMouseButton silkButton,
        VelaptorMouseButton expectedButton)
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.initSubscription!.OnReceive();
        this.mockMouse.MouseDown += Raise.Event<Action<ISilkMouse, SilkMouseButton>>(this.mockMouse, silkButton);

        // Act
        this.mockMouse.MouseUp += Raise.Event<Action<ISilkMouse, SilkMouseButton>>(this.mockMouse, silkButton);

        // Assert
        var state = sut.GetState();

        foreach (var button in Enum.GetValues<VelaptorMouseButton>())
        {
            state.IsButtonUp(button).ShouldBeTrue();
            state.GetButtonState(button).ShouldBeFalse();
        }

        state.IsButtonDown(expectedButton).ShouldBeFalse();
    }

    [Fact]
    public void MouseDown_WithUnsupportedButton_DoesNotChangeButtonState()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.initSubscription!.OnReceive();

        // Act
        this.mockMouse.MouseDown += Raise.Event<Action<ISilkMouse, SilkMouseButton>>(this.mockMouse, (SilkMouseButton)99);

        // Assert
        sut.GetState().AnyButtonsDown().ShouldBeFalse();
    }

    [Fact]
    public void MouseMove_WhenInvoked_SetsMousePosition()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.initSubscription!.OnReceive();

        // Act
        this.mockMouse.MouseMove += Raise.Event<Action<ISilkMouse, Vector2>>(this.mockMouse, new Vector2(11.9f, 22.1f));

        // Assert
        var state = sut.GetState();
        state.GetPosition().ShouldBe(new Point(11, 22));
        state.GetX().ShouldBe(11);
        state.GetY().ShouldBe(22);
    }

    [Theory]
    [InlineData(33f, MouseScrollDirection.ScrollUp)]
    [InlineData(-33f, MouseScrollDirection.ScrollDown)]
    [InlineData(0f, MouseScrollDirection.None)]
    public void MouseScroll_WhenInvoked_SetsScrollWheelData(float scrollValue, MouseScrollDirection expectedDirection)
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.initSubscription!.OnReceive();

        // Act
        this.mockMouse.Scroll += Raise.Event<Action<ISilkMouse, ScrollWheel>>(
            this.mockMouse,
            new ScrollWheel(0f, scrollValue));

        // Assert
        var state = sut.GetState();
        state.GetScrollDirection().ShouldBe(expectedDirection);
        state.GetScrollWheelValue().ShouldBe((int)scrollValue);
    }

    [Fact]
    public void GetPrimaryState_WhenStateChanges_ReturnsSnapshot()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.initSubscription!.OnReceive();
        this.mockMouse.MouseDown += Raise.Event<Action<ISilkMouse, SilkMouseButton>>(this.mockMouse, SilkMouseButton.Left);
        this.mockMouse.MouseMove += Raise.Event<Action<ISilkMouse, Vector2>>(this.mockMouse, new Vector2(11, 22));
        var previousState = sut.GetState();

        // Act
        this.mockMouse.MouseUp += Raise.Event<Action<ISilkMouse, SilkMouseButton>>(this.mockMouse, SilkMouseButton.Left);
        this.mockMouse.MouseMove += Raise.Event<Action<ISilkMouse, Vector2>>(this.mockMouse, new Vector2(33, 44));

        // Assert
        previousState.IsLeftButtonDown().ShouldBeTrue();
        previousState.GetPosition().ShouldBe(new Point(11, 22));
        sut.GetState().IsLeftButtonUp().ShouldBeTrue();
        sut.GetState().GetPosition().ShouldBe(new Point(33, 44));
    }

    [Fact]
    public void GetState_WithValidDeviceId_ReturnsCurrentState()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.initSubscription!.OnReceive();
        this.mockMouse.MouseDown += Raise.Event<Action<ISilkMouse, SilkMouseButton>>(this.mockMouse, SilkMouseButton.Right);
        this.mockMouse.MouseMove += Raise.Event<Action<ISilkMouse, Vector2>>(this.mockMouse, new Vector2(11, 22));

        // Act
        var actual = sut.GetState();

        // Assert
        actual.ShouldBe(sut.GetState());
    }

    [Fact]
    public void GetState_WhenInvoked_ReturnsCurrentState()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.initSubscription!.OnReceive();
        this.mockMouse.MouseDown += Raise.Event<Action<ISilkMouse, SilkMouseButton>>(this.mockMouse, SilkMouseButton.Left);
        this.mockMouse.MouseMove += Raise.Event<Action<ISilkMouse, Vector2>>(this.mockMouse, new Vector2(11, 22));
        this.mockMouse.Scroll += Raise.Event<Action<ISilkMouse, ScrollWheel>>(
            this.mockMouse,
            new ScrollWheel(0f, 33f));

        // Act
        var actual = sut.GetState();

        // Assert
        actual.GetPosition().ShouldBe(new Point(11, 22));
        actual.AnyButtonsDown().ShouldBeTrue();
        actual.GetScrollDirection().ShouldBe(MouseScrollDirection.ScrollUp);
        actual.GetScrollWheelValue().ShouldBe(33);
    }

    [Fact]
    public void Shutdown_WhenSystemShuttingDownNotificationReceived_CleansUp()
    {
        // Arrange
        var sut = CreateSystemUnderTest();
        this.initSubscription!.OnReceive();
        this.mockMouse.MouseDown += Raise.Event<Action<ISilkMouse, SilkMouseButton>>(this.mockMouse, SilkMouseButton.Left);
        this.mockMouse.MouseMove += Raise.Event<Action<ISilkMouse, Vector2>>(this.mockMouse, new Vector2(11, 22));
        this.mockMouse.Scroll += Raise.Event<Action<ISilkMouse, ScrollWheel>>(
            this.mockMouse,
            new ScrollWheel(0f, 33f));

        // Act
        this.shutDownSubscription!.OnReceive();

        // Assert
        this.mockMouse.Received(1).MouseDown -= Arg.Any<Action<ISilkMouse, SilkMouseButton>>();
        this.mockMouse.Received(1).MouseUp -= Arg.Any<Action<ISilkMouse, SilkMouseButton>>();
        this.mockMouse.Received(1).MouseMove -= Arg.Any<Action<ISilkMouse, Vector2>>();
        this.mockMouse.Received(1).Scroll -= Arg.Any<Action<ISilkMouse, ScrollWheel>>();

        var state = sut.GetState();
        state.GetPosition().ShouldBe(Point.Empty);
        state.AnyButtonsDown().ShouldBeFalse();
        state.GetScrollDirection().ShouldBe(MouseScrollDirection.None);
        state.GetScrollWheelValue().ShouldBe(0);
    }

    [Fact]
    public void Shutdown_WhenMouseNotInitialized_DoesNotThrowException()
    {
        // Arrange
        var sut = CreateSystemUnderTest();

        // Act
        var act = () => this.shutDownSubscription!.OnReceive();

        // Assert
        Should.NotThrow(act);
    }
    #endregion

    /// <summary>
    /// Creates a new instance of <see cref="Mouse"/> for the purpose of testing.
    /// </summary>
    /// <returns>The instance to test.</returns>
    private Mouse CreateSystemUnderTest() => new(this.mockInputFactory, this.mockReactableFactory);
}
