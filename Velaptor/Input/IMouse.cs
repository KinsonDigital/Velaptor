// <copyright file="IMouse.cs" company="KinsonDigital">
// Copyright (c) KinsonDigital. All rights reserved.
// </copyright>

namespace Velaptor.Input;

/// <summary>
/// Gets or sets the state of the mouse.
/// </summary>
public interface IMouse
{
    /// <summary>
    /// Gets the current state of the mouse.
    /// </summary>
    /// <returns>The mouse state.</returns>
    MouseState GetState();
}
