// <copyright file="GameCtrlTriggerState.cs" company="KinsonDigital">
// Copyright (c) KinsonDigital. All rights reserved.
// </copyright>

namespace Velaptor.Input;

using System.Diagnostics.CodeAnalysis;

/// <summary>
/// Holds data about the state of a game controller trigger.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Not worth covering.")]
internal readonly record struct GameCtrlTriggerState
{
    /// <summary>
    /// Gets the position of a game controller trigger.
    /// </summary>
    /// <remarks>
    /// The value is represented as a percentage from <c>0.0</c> to <c>1.0</c>.
    /// </remarks>
    public float Position { get; init; }

    /// <summary>
    /// Gets the raw position of a game controller trigger.
    /// </summary>
    /// <remarks>
    /// Will be in a range of 0 to 32767 (<b>short.MaxValue</b>).
    /// </remarks>
    public short PositionRaw { get; init; }

    /// <summary>
    /// Gets a value indicating whether if the trigger is the left trigger.
    /// </summary>
    public bool IsLeftTrigger { get; init; }

    /// <summary>
    /// Gets a value indicating whether if the trigger is the right trigger.
    /// </summary>
    public bool IsRightTrigger { get; init; }
}
