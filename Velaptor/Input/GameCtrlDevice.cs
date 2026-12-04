namespace Velaptor.Input;

using System;

/// <summary>
/// Represents game controller devices that are connected.
/// </summary>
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
}
