// <copyright file="GameCtrlDevice.cs" company="KinsonDigital">
// Copyright (c) KinsonDigital. All rights reserved.
// </copyright>

namespace Velaptor.Input;

using System;
using System.Diagnostics.CodeAnalysis;

/// <summary>
/// Represents game controller devices that are connected.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Not worth covering.")]
internal readonly record struct GameCtrlDevice
{
    /// <summary>
    /// Gets the name of the device.
    /// </summary>
    public string Name { get; init; }

    /// <summary>
    /// Gets the unique <see cref="Guid"/> of the device.
    /// </summary>
    public Guid Guid { get; init; }

    /// <summary>
    /// Gets a value indicating whether the device is enabled.
    /// </summary>
    public bool Enabled { get; init; }

    /// <summary>
    /// Gets the pointer to the device.
    /// </summary>
    public nint DevicePtr { get; init; }

    /// <summary>
    /// Gets a value indicating whether or not the device has sensors.
    /// </summary>
    public bool HasSensors { get; init; }

    /// <summary>
    /// Gets a value indicating whether or not the device has rumble.
    /// </summary>
    public bool HasRumble { get; init; }

    /// <summary>
    /// Gets a value indicating whether or not the device sensors are enabled.
    /// </summary>
    public bool SensorsEnabled { get; init; }
}
