// <copyright file="Mouse.cs" company="KinsonDigital">
// Copyright (c) KinsonDigital. All rights reserved.
// </copyright>

namespace Velaptor.Input;

using System;
using System.Collections.Frozen;
using System.Drawing;
using System.Numerics;
using Carbonate;
using Factories;
using Silk.NET.Input;
using ISilkMouse = Silk.NET.Input.IMouse;
using SilkMouseBtn = Silk.NET.Input.MouseButton;

/// <inheritdoc/>
internal sealed class Mouse : IMouse
{
    private readonly INativeInputFactory inputFactory;
    private readonly IDisposable initUnsubscriber;
    private readonly IDisposable shutDownUnsubscriber;
    private bool leftMouseButtonDown;
    private bool middleMouseButtonDown;
    private bool rightMouseButtonDown;
    private int xPos;
    private int yPos;
    private int scrollWheelValue;
    private MouseScrollDirection mouseScrollDirection = MouseScrollDirection.None;
    private ISilkMouse? mouse;

    /// <summary>
    /// Initializes a new instance of the <see cref="Mouse"/> class.
    /// </summary>
    /// <param name="inputFactory">Creates the native input context.</param>
    /// <param name="reactableFactory">Creates reactables for sending and receiving notifications with or without data.</param>
    public Mouse(INativeInputFactory inputFactory, IReactableFactory reactableFactory)
    {
        ArgumentNullException.ThrowIfNull(inputFactory);
        ArgumentNullException.ThrowIfNull(reactableFactory);

        this.inputFactory = inputFactory;

        var eventsReactable = reactableFactory.CreateNoDataPushReactable();

        this.initUnsubscriber = eventsReactable.CreateNonReceiveOrRespond(
            PushNotifications.WgpuReady,
            Init,
            () => this.initUnsubscriber?.Dispose());

        this.shutDownUnsubscriber = eventsReactable.CreateNonReceiveOrRespond(
            PushNotifications.SystemShuttingDownId,
            Shutdown,
            () => this.shutDownUnsubscriber?.Dispose());
    }

    /// <inheritdoc/>
    public MouseState GetState() => new(new Point(this.xPos, this.yPos),
            this.leftMouseButtonDown,
            this.rightMouseButtonDown,
            this.middleMouseButtonDown,
            this.mouseScrollDirection,
            this.scrollWheelValue);

    /// <summary>
    /// Subscribes to the primary mouse's key events.
    /// </summary>
    private void Init()
    {
        if (this.mouse is not null)
        {
            return;
        }

        var inputContext = this.inputFactory.CreateInput();
        this.mouse = inputContext.Mice[0];

        this.mouse.MouseDown += MouseInput_MouseDown;
        this.mouse.MouseUp += MouseInput_MouseUp;
        this.mouse.MouseMove += MouseMove_MouseMove;
        this.mouse.Scroll += MouseInput_MouseScroll;
    }

    /// <summary>
    /// Invoked when a mouse button transitions to the down position.
    /// </summary>
    private void MouseInput_MouseDown(ISilkMouse mouse, SilkMouseBtn button)
    {
        if (button == SilkMouseBtn.Left)
        {
            this.leftMouseButtonDown = true;
        }

        if (button == SilkMouseBtn.Right)
        {
            this.rightMouseButtonDown = true;
        }

        if (button == SilkMouseBtn.Middle)
        {
            this.middleMouseButtonDown = true;
        }
    }

    /// <summary>
    /// Invoked when a mouse button transitions to the up position.
    /// </summary>
    private void MouseInput_MouseUp(ISilkMouse mouse, SilkMouseBtn button)
    {
        if (button == SilkMouseBtn.Left)
        {
            this.leftMouseButtonDown = false;
        }

        if (button == SilkMouseBtn.Right)
        {
            this.rightMouseButtonDown = false;
        }

        if (button == SilkMouseBtn.Middle)
        {
            this.middleMouseButtonDown = false;
        }
    }

    /// <summary>
    /// Invoked when the mouse moves over the window.
    /// </summary>
    private void MouseMove_MouseMove(ISilkMouse mouse, Vector2 vector)
    {
        this.xPos = (int)vector.X;
        this.yPos = (int)vector.Y;
    }

    /// <summary>
    /// Invoked when the mouse scroll wheel is used.
    /// </summary>
    private void MouseInput_MouseScroll(ISilkMouse mouse, ScrollWheel wheel)
    {
        this.scrollWheelValue = (int)wheel.Y;
        this.mouseScrollDirection = wheel.Y switch
        {
            > 0 => MouseScrollDirection.ScrollUp,
            < 0 => MouseScrollDirection.ScrollDown,
            _ => MouseScrollDirection.None,
        };
    }

    /// <summary>
    /// Unsubscribes from the primary mouse events, and clears the state.
    /// </summary>
    private void Shutdown()
    {
        if (this.mouse is null)
        {
            return;
        }

        this.mouse.MouseDown -= MouseInput_MouseDown;
        this.mouse.MouseUp -= MouseInput_MouseUp;
        this.mouse.MouseMove -= MouseMove_MouseMove;
        this.mouse.Scroll -= MouseInput_MouseScroll;
        this.mouse = null;
        this.leftMouseButtonDown = false;
        this.middleMouseButtonDown = false;
        this.rightMouseButtonDown = false;
        this.xPos = 0;
        this.yPos = 0;
        this.scrollWheelValue = 0;
        this.mouseScrollDirection = MouseScrollDirection.None;
    }
}
