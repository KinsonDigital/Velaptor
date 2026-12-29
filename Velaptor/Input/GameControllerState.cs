// <copyright file="GameControllerState.cs" company="KinsonDigital">
// Copyright (c) KinsonDigital. All rights reserved.
// </copyright>

#pragma warning disable SA1642 // This warning shows it should be described as a class but it is a struct
namespace Velaptor.Input;

using System;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;


/// <summary>
/// Represents the state of a game controller device.
/// </summary>
public record struct GameControllerState
{
    /// <summary>
    /// The raw button state, where bit <c>n</c> is the down state of the
    /// <see cref="ControllerButton"/> whose value is <c>n</c>.
    /// </summary>
    /// <remarks>
    /// Only the engine writes this value, through <see cref="SetButton"/>.  Prefer
    /// <see cref="IsButtonDown"/> and <see cref="GetDownButtons"/> for reading it.
    /// </remarks>
    internal uint ButtonMask;

    /// <summary>
    /// The state of the left thumbstick.
    /// </summary>
    internal GameCtrlThumbStickState LeftGameCtrlThumbStick = default;

    /// <summary>
    /// The state of the right thumbstick.
    /// </summary>
    internal GameCtrlThumbStickState RightGameCtrlThumbStick = default;

    /// <summary>
    /// The state of the left trigger.
    /// </summary>
    internal GameCtrlTriggerState LeftGameCtrlTrigger = default;

    /// <summary>
    /// The state of the right trigger.
    /// </summary>
    internal GameCtrlTriggerState RightGameCtrlTrigger = default;

    /// <summary>
    /// Creates a new instance of <see cref="GameControllerState"/> with no buttons down.
    /// </summary>
    public GameControllerState()
    {
        /*
         * DESCRIPTION:
         * Button state is one 'uint'. Each 'ControllerButton'
         * value maps to the bit at its own index, so all 21 buttons fit in bits 0 through 20
         * with no lookup, hashing, or growth. No output buffer exists. 'GetDownButtons' returns
         * a 'DownButtonsView', which reads the buttons straight out of the mask while the
         * caller loops. Nothing is allocated, there is no count to track, and no unused slot can ever
         * be mistaken for a button that is being held down.
         */
    }

    /// <summary>
    /// Gets the friendly name of the controller device.
    /// </summary>
    public string Name { get; internal set; } = string.Empty;

    /// <summary>
    /// Gets the SDL instance id of the controller device, or <c>-1</c> if the device does not exist.
    /// </summary>
    public int InstanceId { get; internal set; } = -1;

    /// <summary>
    /// Gets the SDL game-controller GUID string that identifies a physical
    /// controller model.
    /// </summary>
    [ExcludeFromCodeCoverage(Justification = "No worth testing.")]
    public Guid Guid { get; internal set; }

    /// <summary>
    /// Gets the intensity of the heavy rumble motor.
    /// </summary>
    [ExcludeFromCodeCoverage(Justification = "No worth testing.")]
    public float HeavyRumbleIntensity { get; internal set; }

    /// <summary>
    /// Gets the intensity of the light rumble motor.
    /// </summary>
    [ExcludeFromCodeCoverage(Justification = "No worth testing.")]
    public float LightRumbleIntensity { get; internal set; }

    /// <summary>
    /// Gets a value indicating whether the controller is enabled.
    /// </summary>
    [ExcludeFromCodeCoverage(Justification = "No worth testing.")]
    public bool Enabled { get; internal set; }

    /// <summary>
    /// Gets a value indicating whether the controller is physically connected.
    /// </summary>
    [ExcludeFromCodeCoverage(Justification = "No worth testing.")]
    public bool IsConnected { get; internal set; }

    /// <summary>
    /// Gets a value indicating whether the controller supports rumble.
    /// </summary>
    [ExcludeFromCodeCoverage(Justification = "No worth testing.")]
    public bool HasRumble { get; internal set; }

    /// <summary>
    /// Gets a value indicating whether the controller has motion sensors.
    /// </summary>
    [ExcludeFromCodeCoverage(Justification = "No worth testing.")]
    public bool HasSensors { get; internal set; }

    /// <summary>
    /// Gets a value indicating whether the controller's motion sensors are enabled.
    /// </summary>
    [ExcludeFromCodeCoverage(Justification = "No worth testing.")]
    public bool SensorsEnabled { get; internal set; }

    /// <summary>
    /// Gets the sensor data of the controller.
    /// </summary>
    [ExcludeFromCodeCoverage(Justification = "No worth testing.")]
    public GameControllerSensor Sensor { get; internal set; }

    /// <summary>
    /// Gets a view of the buttons that are currently in the down position.
    /// </summary>
    /// <returns>The buttons that are down.</returns>
    /// <remarks>
    /// <para>
    ///     The result is walked with <c>foreach</c>:
    ///     <code>
    ///         foreach (var button in state.GetDownButtons())
    ///         {
    ///             /* ... */
    ///         }
    ///     </code>
    /// </para>
    /// <para>
    ///     Because <see cref="DownButtonsView"/> is a <see langword="ref"/> struct, it can only live on the
    ///     stack: it cannot be stored in a field, boxed, used with LINQ, or kept past the current method.
    ///     Use <see cref="IsButtonDown"/> when a single button needs to be checked.
    /// </para>
    /// </remarks>
    public readonly DownButtonsView GetDownButtons() => new(this.ButtonMask);

    /// <summary>
    /// Returns a value indicating if the given <paramref name="button"/> is in the down position.
    /// </summary>
    /// <param name="button">The button to check.</param>
    /// <returns>The down state of the button.</returns>
    public readonly bool IsButtonDown(ControllerButton button) => (this.ButtonMask & (1u << (int)button)) != 0u;

    /// <summary>
    /// Returns a value indicating if the given <paramref name="button"/> is in the up position.
    /// </summary>
    /// <param name="button">The button to check.</param>
    /// <returns>The up state of the button.</returns>
    public readonly bool IsButtonUp(ControllerButton button) => !IsButtonDown(button);

    /// <summary>
    /// Sets the down state of the given <paramref name="button"/>.
    /// </summary>
    /// <param name="button">The button to set the state of.</param>
    /// <param name="isDown">
    ///     <c>true</c> to put the button in the down position; <c>false</c> to put it in the up position.
    /// </param>
    internal void SetButton(ControllerButton button, bool isDown)
    {
        var bit = 1u << (int)button;

        if (isDown)
        {
            this.ButtonMask |= bit;
        }
        else
        {
            this.ButtonMask &= ~bit;
        }
    }

    /// <summary>
    /// Gets the direction/angle of the given <paramref name="thumbstick"/> in degrees.
    /// </summary>
    /// <param name="thumbstick">The thumbstick to get the angle from.</param>
    /// <returns>The angle in degrees.</returns>
    /// <remarks>
    ///     <para>
    ///         The angle increases in the clockwise direction as follows:
    ///         <list type="bullet">
    ///             <item>A value of <c>0/360</c> represents the stick being pushed up.</item>
    ///             <item>A value of <c>90</c> represents the stick being pushed to the right.</item>
    ///             <item>A value of <c>180</c> represents the stick being pushed down.</item>
    ///             <item>A value of <c>270</c> represents the stick being pushed to the left.</item>
    ///         </list>
    ///     </para>
    /// <para>
    ///     A value of <c>-1</c> represents that the stick is at its resting state in the center.
    /// </para>
    /// </remarks>
    public readonly float GetThumbStickDirection(ThumbSticks thumbstick)
    {
        const float DeadZone = 0.01f;

        if (!thumbstick.IsValid())
        {
            throw new InvalidEnumArgumentException(
                nameof(thumbstick),
                (int)thumbstick,
                typeof(ThumbSticks));
        }

        var thumbDirectionRadians = thumbstick == ThumbSticks.Left
            ? this.LeftGameCtrlThumbStick.Direction
            : this.RightGameCtrlThumbStick.Direction;

        var thumbX = thumbstick == ThumbSticks.Left
            ? this.LeftGameCtrlThumbStick.X
            : this.RightGameCtrlThumbStick.X;

        var thumbY = thumbstick == ThumbSticks.Left
            ? this.LeftGameCtrlThumbStick.Y
            : this.RightGameCtrlThumbStick.Y;

        var angleDegrees = (thumbDirectionRadians + (float)Math.PI) * 180f / (float)Math.PI;

        if (Math.Abs(thumbX) < DeadZone && Math.Abs(thumbY) < DeadZone)
        {
            return -1f;
        }

        angleDegrees = (angleDegrees - 90) % 360;

        return angleDegrees < 0 ? angleDegrees + 360 : angleDegrees;
    }

    /// <summary>
    /// Gets the position of the <paramref name="trigger"/> as a value between <c>0%</c> and <c>100%</c>.
    /// </summary>
    /// <param name="trigger">The <paramref name="trigger"/> to check.</param>
    /// <returns>The position of the <paramref name="trigger"/>.</returns>
    public readonly float GetTriggerPosition(Triggers trigger)
    {
        var triggerPos = trigger == Triggers.Left
            ? this.LeftGameCtrlTrigger.Position
            : this.RightGameCtrlTrigger.Position;

        return Enabled ? triggerPos.MapValue(0f, 1f, 0f, 100f) : 0f;
    }

    /// <summary>
    /// Gets the raw position of the <paramref name="trigger"/> from the device as a value between <c>0</c> and <c>32767</c>.
    /// </summary>
    /// <param name="trigger">The <paramref name="trigger"/> to check.</param>
    /// <returns>The position of the <paramref name="trigger"/>.</returns>
    public readonly float GetRawTriggerPosition(Triggers trigger)
    {
        var triggerPos = trigger == Triggers.Left
            ? this.LeftGameCtrlTrigger.PositionRaw
            : this.RightGameCtrlTrigger.PositionRaw;

        return Enabled ? triggerPos : 0f;
    }

    /// <summary>
    /// Gets the X position of the <paramref name="thumbstick"/> as a value between <c>-1</c> and <c>1</c>.
    /// </summary>
    /// <param name="thumbstick">The <paramref name="thumbstick"/> to check.</param>
    /// <remarks>
    ///     The value <c>-1</c> represents the stick pushed to the left of center. <c>1</c> represents
    ///     the stick pushed to the right of center. <c>0</c> represents the stick in the center.
    /// </remarks>
    /// <returns>The position of the <paramref name="thumbstick"/>.</returns>
    public readonly float GetThumbStickX(ThumbSticks thumbstick) => thumbstick switch
    {
        ThumbSticks.Left => Enabled ? this.LeftGameCtrlThumbStick.X : 0f,
        ThumbSticks.Right => Enabled ? this.RightGameCtrlThumbStick.X : 0f,
        _ => throw new InvalidEnumArgumentException(
                            nameof(thumbstick),
                            (int)thumbstick,
                            typeof(ThumbSticks)),
    };

    /// <summary>
    /// Gets the raw X position of the <paramref name="thumbstick"/> from the device as a value between <c>-32768</c> and <c>32767</c>.
    /// </summary>
    /// <param name="thumbstick">The <paramref name="thumbstick"/> to check.</param>
    /// <remarks>
    ///     The value <c>-32768</c> represents the stick pushed to the left of center. <c>32767</c> represents
    ///     the stick pushed to the right of center. <c>0</c> represents the stick in the center.
    /// </remarks>
    /// <returns>The position of the <paramref name="thumbstick"/>.</returns>
    public readonly float GetRawThumbStickX(ThumbSticks thumbstick) => thumbstick switch
    {
        ThumbSticks.Left => Enabled ? this.LeftGameCtrlThumbStick.XRaw : 0f,
        ThumbSticks.Right => Enabled ? this.RightGameCtrlThumbStick.XRaw : 0f,
        _ => throw new InvalidEnumArgumentException(
                            nameof(thumbstick),
                            (int)thumbstick,
                            typeof(ThumbSticks)),
    };

    /// <summary>
    /// Gets the Y position of the <paramref name="thumbstick"/> as a value between <c>-1</c> and <c>1</c>.
    /// </summary>
    /// <param name="thumbstick">The <paramref name="thumbstick"/> to check.</param>
    /// <remarks>
    ///     The value <c>-1</c> represents the stick pushed up from the center. <c>1</c> represents
    ///     the stick pushed down from the center. <c>0</c> represents the stick in the center.
    /// </remarks>
    /// <returns>The position of the <paramref name="thumbstick"/>.</returns>
    public readonly float GetThumbStickY(ThumbSticks thumbstick) => thumbstick switch
    {
        ThumbSticks.Left => Enabled ? this.LeftGameCtrlThumbStick.Y : 0f,
        ThumbSticks.Right => Enabled ? this.RightGameCtrlThumbStick.Y : 0f,
        _ => throw new InvalidEnumArgumentException(
                            nameof(thumbstick),
                            (int)thumbstick,
                            typeof(ThumbSticks)),
    };

    /// <summary>
    /// Gets the raw Y position of the <paramref name="thumbstick"/> from the device as a value between <c>-32768</c> and <c>32767</c>.
    /// </summary>
    /// <param name="thumbstick">The <paramref name="thumbstick"/> to check.</param>
    /// <remarks>
    ///     The value <c>-32768</c> represents the stick pushed up from the center. <c>32767</c> represents
    ///     the stick pushed down from the center. <c>0</c> represents the stick in the center.
    /// </remarks>
    /// <returns>The position of the <paramref name="thumbstick"/>.</returns>
    public readonly float GetRawThumbStickY(ThumbSticks thumbstick) => thumbstick switch
    {
        ThumbSticks.Left => Enabled ? this.LeftGameCtrlThumbStick.YRaw : 0f,
        ThumbSticks.Right => Enabled ? this.RightGameCtrlThumbStick.YRaw : 0f,
        _ => throw new InvalidEnumArgumentException(
                            nameof(thumbstick),
                            (int)thumbstick,
                            typeof(ThumbSticks)),
    };

    /// <summary>
    /// Gets the position of the <paramref name="thumbstick"/> as a value between <c>0</c> and <c>1</c>.
    /// </summary>
    /// <param name="thumbstick">The <paramref name="thumbstick"/> to check.</param>
    /// <returns>
    ///     The position represents the distance from the center pushed to the maximum value
    ///     no matter what direction the thumbstick is pushed.
    /// </returns>
    public readonly float GetThumbStickPosition(ThumbSticks thumbstick) => thumbstick switch
    {
        ThumbSticks.Left => Enabled ? this.LeftGameCtrlThumbStick.Position : 0f,
        ThumbSticks.Right => Enabled ? this.RightGameCtrlThumbStick.Position : 0f,
        _ => throw new InvalidEnumArgumentException(
                            nameof(thumbstick),
                            (int)thumbstick,
                            typeof(ThumbSticks)),
    };
}
