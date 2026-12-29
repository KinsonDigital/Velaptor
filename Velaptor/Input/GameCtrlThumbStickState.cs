// <copyright file="GameCtrlThumbStickState.cs" company="KinsonDigital">
// Copyright (c) KinsonDigital. All rights reserved.
// </copyright>

namespace Velaptor.Input;

using System.Diagnostics.CodeAnalysis;

/// <summary>
/// Holds data about a game controllers thumbstick.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Not worth covering.")]
internal readonly record struct GameCtrlThumbStickState
{
    /// <summary>
    /// Gets the current direction of the stick in radians.
    /// </summary>
    public float Direction { get; init; }

    /// <summary>
    /// Gets the current position of the stick from 0.0 to 1.0.
    /// </summary>
    /// <remarks>
    /// This represents this distance of the stick from center position to the maximum
    /// outside position.
    /// </remarks>
    public float Position { get; init; }

    /// <summary>
    /// Gets the x-axis of the stick from -1.0 to 1.0.
    /// </summary>
    public float X { get; init; }

    /// <summary>
    /// Gets the raw value of the x-axis from the device.
    /// </summary>
    /// <remarks>
    /// Will be in a range of -32768 (<b>short.MinValue</b>) to 32767 (<b>short.MaxValue</b>).
    /// </remarks>
    public short XRaw { get; init; }

    /// <summary>
    /// Gets the y-axis of the stick from -1.0 to 1.0.
    /// </summary>
    public float Y { get; init; }

    /// <summary>
    /// Gets the raw value of the y-axis from the device.
    /// </summary>
    /// <remarks>
    /// Will be in a range of -32768 (<b>short.MinValue</b>) to 32767 (<b>short.MaxValue</b>).
    /// </remarks>
    public short YRaw { get; init; }

    /// <summary>
    /// Gets a value indicating whether if the thumbstick is the left stick.
    /// </summary>
    public bool IsLeftStick { get; init; }

    /// <summary>
    /// Gets a value indicating whether if the thumbstick is the right stick.
    /// </summary>
    public bool IsRightStick { get; init; }
}
