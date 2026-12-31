// <copyright file="Keyboard.cs" company="KinsonDigital">
// Copyright (c) KinsonDigital. All rights reserved.
// </copyright>

namespace Velaptor.Input;

using System;
using System.Collections.Frozen;
using Carbonate;
using Silk.NET.Input;
using Velaptor.Factories;
using ISilkKeyboard = Silk.NET.Input.IKeyboard;
using IVKeyboard = IKeyboard;

/// <summary>
/// <inheritdoc/>
/// </summary>
internal sealed class Keyboard : IVKeyboard
{
    private readonly INativeInputFactory inputFactory;
    private readonly IDisposable initUnsubscriber;
    private readonly IDisposable shutDownUnsubscriber;
    private ISilkKeyboard? keyboard;
    private KeyboardState currentState;

    /// <summary>
    /// Initializes a new instance of the <see cref="Keyboard"/> class.
    /// </summary>
    /// <param name="inputFactory">Creates the native input context.</param>
    /// <param name="reactableFactory">Creates reactables for sending and receiving notifications with or without data.</param>
    public Keyboard(INativeInputFactory inputFactory, IReactableFactory reactableFactory)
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
    public KeyboardState GetState() => this.currentState;

    /// <summary>
    /// Subscribes to the primary keyboard's key events.
    /// </summary>
    private void Init()
    {
        if (this.keyboard is not null)
        {
            return;
        }

        var inputContext = this.inputFactory.CreateInput();

        this.keyboard = inputContext.Keyboards[0];
        this.keyboard.KeyDown += KeyboardInput_KeyDown;
        this.keyboard.KeyUp += KeyboardInput_KeyUp;
    }

    /// <summary>
    /// Invoked when a keyboard key transitions to the down position.
    /// </summary>
    private void KeyboardInput_KeyDown(ISilkKeyboard keyboard, Key key, int arg3) =>
        this.currentState.SetKeyState((KeyCode)key, true);

    /// <summary>
    /// Invoked when a keyboard key transitions to the up position.
    /// </summary>
    private void KeyboardInput_KeyUp(ISilkKeyboard keyboard, Key key, int arg3) =>
        this.currentState.SetKeyState((KeyCode)key, false);

    /// <summary>
    /// Unsubscribes from the primary keyboard events, and clears the state.
    /// </summary>
    private void Shutdown()
    {
        if (this.keyboard is null)
        {
            return;
        }

        this.keyboard.KeyDown -= KeyboardInput_KeyDown;
        this.keyboard.KeyUp -= KeyboardInput_KeyUp;
        this.keyboard = null;
        this.currentState = default;
    }
}
