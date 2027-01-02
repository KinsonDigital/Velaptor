// <copyright file="IKeyboard.cs" company="KinsonDigital">
// Copyright (c) KinsonDigital. All rights reserved.
// </copyright>

namespace Velaptor.Input;

/// <summary>
/// Provides functionality for the keyboard.
/// </summary>
public interface IKeyboard
{
    /// <summary>
    /// Gets the current state of the keyboard.
    /// </summary>
    /// <returns>The keyboard state.</returns>
    KeyboardState GetState();
}
