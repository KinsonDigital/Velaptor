// <copyright file="IGameController.cs" company="KinsonDigital">
// Copyright (c) KinsonDigital. All rights reserved.
// </copyright>

namespace Velaptor.Input;

using System.Collections.Frozen;

/// <summary>
/// Manages game controllers.
/// </summary>
public interface IGameController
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
    GameControllerState GetPrimaryState();

    /// <summary>
    /// Returns the current state of the input that matches the given <paramref name="id"/>.
    /// </summary>
    /// <param name="id">The unique device ID of the input.</param>
    /// <returns>The state of the input.</returns>
    /// <remarks>Must be called on the update thread.</remarks>
    GameControllerState GetState(int id);

    /// <summary>
    /// Gets the name of a device that matches the given <paramref name="id"/>.
    /// </summary>
    /// <param name="id">The ID of the device.</param>
    /// <returns>The name of the device.</returns>
    /// <remarks>
    /// Returns and empty string if a device with the given <paramref name="id"/> does not exist.
    /// </remarks>
    string GetDeviceName(int id);

    /// <summary>
    /// Enables all controllers.
    /// </summary>
    void EnableAll();

    /// <summary>
    /// Disables all controllers.
    /// </summary>
    void DisableAll();

    /// <summary>
    /// Enables or disables a controller using the given device <paramref name="id"/>.
    /// </summary>
    /// <param name="id">The ID of the device.</param>
    /// <param name="enabled">True to enable and false to disable the device.</param>
    void SetEnableState(int id, bool enabled);

    /// <summary>
    /// Turns on the controller's gyro and accelerometer and starts tracking tilt angles.
    /// </summary>
    /// <param name="id">The instance ID of the controller to turn sensors on for.</param>
    /// <remarks>
    /// Nothing happens if <paramref name="id"/> is not a connected controller, or if that
    /// controller has no sensors. Both sensors are always turned on together - see the note in
    /// the body of this method. Calling this again at any time re-starts the tilt angles from
    /// the pose the controller is held in right now, which is the practical way to re-zero
    /// <c>TiltY</c>, the one angle that drifts.
    /// </remarks>
    void EnableSensors(int id);

    /// <summary>
    /// Turns off the controller's gyro and accelerometer sensors.
    /// </summary>
    /// <param name="id">The instance ID of the controller to turn sensors off for.</param>
    /// <remarks>
    /// Nothing happens if <paramref name="id"/> is not a connected controller. The last known
    /// tilt angles are kept, so calling <see cref="EnableSensors"/> later picks up from them.
    /// </remarks>
    void DisableSensors(int id);

    /// <summary>
    /// Turns on the light rumble for the primary controller, at the given <paramref name="intensity"/>.
    /// </summary>
    /// <param name="intensity">The intensity from <c>0%</c> to <c>100%</c>.</param>
    /// <remarks>
    ///     <para>
    ///         The primary controller is always the first controller connected.
    ///     </para>
    ///     <para>
    ///         An <paramref name="intensity"/> less than 0 will be used as 0 and greater then 100 will be used as 100.
    ///     </para>
    ///     <para>
    ///         Best for single player games that will only ever have one controller plugged in.
    ///     </para>
    /// </remarks>
    void RumbleLight(float intensity);

    /// <summary>
    /// Turns on the light rumble for the primary controller, at the given <paramref name="intensity"/>,
    /// for the given <paramref name="durationMs"/>.
    /// </summary>
    /// <param name="intensity">The intensity from <c>0%</c> to <c>100%</c>.</param>
    /// <param name="durationMs">The duration in milliseconds.</param>
    /// <remarks>
    ///     <para>
    ///         The primary controller is always the first controller connected.
    ///     </para>
    ///     <para>
    ///         An <paramref name="intensity"/> less than 0 will be used as 0 and greater then 100 will be used as 100.
    ///     </para>
    ///     <para>
    ///         Best for single player games that will only ever have one controller plugged in.
    ///     </para>
    /// </remarks>
    void RumbleLight(float intensity, uint durationMs);

    /// <summary>
    /// Turns on the light rumble for a controller that matches the given <paramref name="id"/>,
    /// at the given <paramref name="intensity"/>.
    /// </summary>
    /// <param name="id">The ID of the controller.</param>
    /// <param name="intensity">The intensity from <c>0%</c> to <c>100%</c>.</param>
    /// <remarks>
    /// An <paramref name="intensity"/> less than 0 will be used as 0 and greater then 100 will be used as 100.
    /// </remarks>
    void RumbleLight(int id, float intensity);

    /// <summary>
    /// Turns on the light rumble for a controller that matches the given <paramref name="id"/>,
    /// at the given <paramref name="intensity"/>, for the given <paramref name="durationMs"/>.
    /// </summary>
    /// <param name="id">The ID of the controller.</param>
    /// <param name="intensity">The intensity from <c>0%</c> to <c>100%</c>.</param>
    /// <param name="durationMs">The duration in milliseconds.</param>
    /// <remarks>
    /// An <paramref name="intensity"/> less than 0 will be used as 0 and greater then 100 will be used as 100.
    /// </remarks>
    void RumbleLight(int id, float intensity, uint durationMs);

    /// <summary>
    /// Turns on the heavy rumble for the primary controller, at the given <paramref name="intensity"/>.
    /// </summary>
    /// <param name="intensity">The intensity from <c>0%</c> to <c>100%</c>.</param>
    /// <remarks>
    ///     <para>
    ///         The primary controller is always the first controller connected.
    ///     </para>
    ///     <para>
    ///         An <paramref name="intensity"/> less than 0 will be used as 0 and greater then 100 will be used as 100.
    ///     </para>
    ///     <para>
    ///         Best for single player games that will only ever have one controller plugged in.
    ///     </para>
    /// </remarks>
    void RumbleHeavy(float intensity);

    /// <summary>
    /// Turns on the heavy rumble for the primary controller, at the given <paramref name="intensity"/>,
    /// for the given <paramref name="durationMs"/>.
    /// </summary>
    /// <param name="intensity">The intensity from <c>0%</c> to <c>100%</c>.</param>
    /// <param name="durationMs">The duration in milliseconds.</param>
    /// <remarks>
    ///     <para>
    ///         The primary controller is always the first controller connected.
    ///     </para>
    ///     <para>
    ///         An <paramref name="intensity"/> less than 0 will be used as 0 and greater then 100 will be used as 100.
    ///     </para>
    ///     <para>
    ///         Best for single player games that will only ever have one controller plugged in.
    ///     </para>
    /// </remarks>
    void RumbleHeavy(float intensity, uint durationMs);

    /// <summary>
    /// Turns on the heavy rumble for a controller that matches the given <paramref name="id"/>,
    /// at the given <paramref name="intensity"/>.
    /// </summary>
    /// <param name="id">The ID of the controller.</param>
    /// <param name="intensity">The intensity from <c>0%</c> to <c>100%</c>.</param>
    /// <remarks>
    /// An <paramref name="intensity"/> less than 0 will be used as 0 and greater then 100 will be used as 100.
    /// </remarks>
    void RumbleHeavy(int id, float intensity);

    /// <summary>
    /// Turns on the heavy rumble for a controller that matches the given <paramref name="id"/>,
    /// at the given <paramref name="intensity"/>, for the given <paramref name="durationMs"/>.
    /// </summary>
    /// <param name="id">The ID of the controller.</param>
    /// <param name="intensity">The intensity from <c>0%</c> to <c>100%</c>.</param>
    /// <param name="durationMs">The duration in milliseconds.</param>
    /// <remarks>
    /// An <paramref name="intensity"/> less than 0 will be used as 0 and greater then 100 will be used as 100.
    /// </remarks>
    void RumbleHeavy(int id, float intensity, uint durationMs);

    /// <summary>
    /// Stops the light rumble for the primary controller.
    /// </summary>
    /// <remarks>The primary controller is always the first controller connected.</remarks>
    void StopLightRumble();

    /// <summary>
    /// Stops the light rumble for a controller that matches the given <paramref name="id"/>.
    /// </summary>
    /// <param name="id">The ID of the controller.</param>
    void StopLightRumble(int id);

    /// <summary>
    /// Stops the heavy rumble for the primary controller.
    /// </summary>
    /// <remarks>The primary controller is always the first controller connected.</remarks>
    void StopHeavyRumble();

    /// <summary>
    /// Stops the heavy rumble for a controller that matches the given <paramref name="id"/>.
    /// </summary>
    /// <param name="id">The ID of the controller.</param>
    void StopHeavyRumble(int id);

    /// <summary>
    /// Stops light and heavy rumble for all controllers.
    /// </summary>
    void StopAllRumble();

    /// <summary>
    /// Stops light and heavy rumble for a controller that matches the given <paramref name="id"/>.
    /// </summary>
    /// <param name="id">The ID of the controller.</param>
    void StopAllRumble(int id);
}
