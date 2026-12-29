// <copyright file="IAppInput.cs" company="KinsonDigital">
// Copyright (c) KinsonDigital. All rights reserved.
// </copyright>

namespace Velaptor.Input;

using System.Collections.Frozen;

/// <summary>
/// Gets the state of game-specific input such as a mouse or keyboard.
/// </summary>
/// <typeparam name="TState">The state of the input.</typeparam>
public interface IAppInput<out TState>
    where TState : struct
{
    /// <summary>
    /// Gets a value indicating the total number of devices connected.
    /// </summary>
    int TotalDevices { get; }

    /// <summary>
    /// Gets the list of connected device names with an associated id.
    /// </summary>
    FrozenSet<(int Id, string Name)> DeviceIdsAndNames { get; }

    /// <summary>
    /// Returns the current state of the primary connected input.
    /// </summary>
    /// <returns>The state of the input.</returns>
    /// <remarks>Must be called on the update thread.</remarks>
    TState GetPrimaryState();

    /// <summary>
    /// Returns the current state of the input that matches the given <paramref name="id"/>.
    /// </summary>
    /// <param name="id">The unique device ID of the input.</param>
    /// <returns>The state of the input.</returns>
    /// <remarks>Must be called on the update thread.</remarks>
    TState GetState(int id);

    /// <summary>
    /// Gets the name of a device that matches the given <paramref name="id"/>.
    /// </summary>
    /// <param name="id">The ID of the device.</param>
    /// <returns>The name of the device.</returns>
    /// <remarks>
    /// Returns and empty string if a device with the given <paramref name="id"/> does not exist.
    /// </remarks>
    string GetDeviceName(int id);
}
