// <copyright file="GameControllerSensor.cs" company="KinsonDigital">
// Copyright (c) KinsonDigital. All rights reserved.
// </copyright>

using System.Diagnostics.CodeAnalysis;

namespace Velaptor.Input;

/// <summary>
/// Holds the state of the gyro, acceleration, and tilt data for a game controller.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Not worth testing.")]
public readonly record struct GameControllerSensor
{
    /// <summary>
    /// Gets the raw gyroscope X value in radians/second.
    /// </summary>
    public float GyroX { get; init; }

    /// <summary>
    /// Gets the raw gyroscope Y value in radians/second.
    /// </summary>
    public float GyroY { get; init; }

    /// <summary>
    /// Gets the raw gyroscope Z value in radians/second.
    /// </summary>
    public float GyroZ { get; init; }

    /// <summary>
    /// Gets the raw accelerometer value for the X axis in (m/s²).
    /// </summary>
    public float AccelX { get; init; }

    /// <summary>
    /// Gets the raw accelerometer value for the Y axis in (m/s²).
    /// </summary>
    public float AccelY { get; init; }

    /// <summary>
    /// Gets the raw accelerometer value for the Z axis in (m/s²).
    /// </summary>
    public float AccelZ { get; init; }

    /// <summary>
    /// Gets the tile of the X axis of the game controller in degrees.
    /// </summary>
    /// <remarks>This is the rotation around the X axis.</remarks>
    public float TiltX { get; init; }

    /// <summary>
    /// Gets the tile of the Y axis of the game controller in degrees.
    /// </summary>
    /// <remarks>This is the rotation around the Y axis.</remarks>
    public float TiltY { get; init; }

    /// <summary>
    /// Gets the tile of the Z axis of the game controller in degrees.
    /// </summary>
    /// <remarks>This is the rotation around the Z axis.</remarks>
    public float TiltZ { get; init; }
}
