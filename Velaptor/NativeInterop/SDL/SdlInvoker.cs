// <copyright file="SdlInvoker.cs" company="KinsonDigital">
// Copyright (c) KinsonDigital. All rights reserved.
// </copyright>

/*
 * RESOURCES:
 * https://wiki.libsdl.org/SDL2/FrontPage
 * https://wiki.libsdl.org/SDL2/CategoryAPI
 * More info on macOS specific joystick detection:
 *   https://github.com/libsdl-org/SDL/issues/12886
 * SDL Game Controller DB:
 *   https://github.com/mdqinc/SDL_GameControllerDB
 * GPADLAB Controller Testing Tools
 *   https://gpadlab.com/
 */

namespace Velaptor.NativeInterop.SDL;

using System;
using System.Runtime.InteropServices;
using System.Text;
using Silk.NET.SDL;
using Velaptor.ReactableData;

/// <summary>
/// Invokes SDL functions.
/// </summary>
internal sealed class SdlInvoker : ISdlInvoker
{
    private readonly Sdl sdl;
    private int isDisposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="SdlInvoker"/> class.
    /// </summary>
    public SdlInvoker() => this.sdl = Sdl.GetApi();

    /// <summary>
    /// Finalizes an instance of the <see cref="SdlInvoker"/> class.
    /// </summary>
    ~SdlInvoker() => Dispose();

    /// <inheritdoc/>
    public bool Init()
    {
        if (this.sdl.Init(Sdl.InitJoystick | Sdl.InitEvents | Sdl.InitGamecontroller) != 0)
        {
            return false;
        }

        return true;
    }

    /// <inheritdoc/>
    public void PumpEvents() => this.sdl.PumpEvents();

    /// <inheritdoc/>
    public int PollEvent(ref Event @event) => this.sdl.PollEvent(ref @event);

    /// <inheritdoc/>
    public void Quit() => this.sdl.Quit();

    /// <inheritdoc/>
    public void QuitSubSystem() => this.sdl.QuitSubSystem(Sdl.InitJoystick | Sdl.InitEvents | Sdl.InitGamecontroller);

    /// <inheritdoc/>
    public void SetHint(string name, string value) => this.sdl.SetHint(name, value);

    /// <inheritdoc/>
    public string GetError()
    {
        string errorMsg;

        unsafe
        {
            errorMsg = Marshal.PtrToStringUTF8((nint)this.sdl.GetError()) ?? string.Empty;
        }

        return errorMsg;
    }

    /// <inheritdoc/>
    public void ClearError() => this.sdl.ClearError();

    /// <inheritdoc/>
    public int GameControllerRumble(nint gameControllerPtr, ushort lowFrequencyRumble, ushort highFrequencyRumble, uint durationMs)
    {
        unsafe
        {
            return this.sdl.GameControllerRumble((GameController*)gameControllerPtr, lowFrequencyRumble, highFrequencyRumble, durationMs);
        }
    }

    /// <summary>
    /// Gets the 32-char hex GUID of a connected controller from its SDL instance ID.
    /// </summary>
    /// <param name="instanceId">The SDL instance ID of the connection.</param>
    /// <returns>The GUID string, or <see cref="string.Empty"/> if the device is not attached.</returns>
    public Guid GetGuidFromInstanceId(int instanceId)
    {
        var total = NumJoysticks();
        for (var i = 0; i < total; i++)
        {
            if (JoystickGetDeviceInstanceID(i) == instanceId)
            {
                return JoystickGetDeviceGUID(i);
            }
        }

        return Guid.Empty;
    }

    /// <inheritdoc/>
    public nint GameControllerOpen(int joystickIndex)
    {
        unsafe
        {
            var controller = this.sdl.GameControllerOpen(joystickIndex);

            return (nint)controller;
        }
    }

    /// <inheritdoc/>
    public void GameControllerClose(nint gameController)
    {
        unsafe
        {
            this.sdl.GameControllerClose((GameController*)gameController);
        }
    }

    /// <inheritdoc/>
    public string GameControllerName(nint gameControllerPtr)
    {
        unsafe
        {
            var name = (nint)this.sdl.GameControllerName((GameController*)gameControllerPtr);

            var controllerName = Marshal.PtrToStringUTF8(name);

            return string.IsNullOrEmpty(controllerName) ? string.Empty : controllerName;
        }
    }

    /// <inheritdoc/>
    public bool GameControllerGetAttached(nint gameControllerPtr)
    {
        unsafe
        {
            var result = this.sdl.GameControllerGetAttached((GameController*)gameControllerPtr);

            return result == SdlBool.True;
        }
    }

    /// <inheritdoc/>
    public byte GameControllerGetButton(nint gameController, GameControllerButton button)
    {
        unsafe
        {
            return this.sdl.GameControllerGetButton((GameController*)gameController, button);
        }
    }

    /// <summary>
    /// Get the current state of an axis control on a game controller.
    /// </summary>
    /// <param name="gameControllerPtr">A game controller.</param>
    /// <param name="axis">An axis index. (One of the <see cref="GameControllerAxis"/> values.</param>
    /// <returns>
    /// Returns axis state (including 0) on success or 0 (also) on failure; call <see cref="GetError"/> for more information.
    /// </returns>
    /// <remarks>
    /// <para>The axis indices start at index 0.</para>
    /// <para>For thumbsticks, the state is a value ranging from -32768 (up/left) to 32767 (down/right).</para>
    /// Triggers range from 0 when released to 32767 when fully pressed, and never return a negative value.
    /// Note that this differs from the value reported by the lower-level <b>SDL_JoystickGetAxis</b>, which normally
    /// uses the full range.
    /// </remarks>
    public short GameControllerGetAxis(nint gameControllerPtr, GameControllerAxis axis)
    {
        unsafe
        {
            return this.sdl.GameControllerGetAxis((GameController*)gameControllerPtr, axis);
        }
    }

    /// <inheritdoc/>
    public bool GameControllerHasSensor(nint gameController, SensorType sensor)
    {
        unsafe
        {
            return this.sdl.GameControllerHasSensor((GameController*)gameController, sensor) == SdlBool.True;
        }
    }

    /// <inheritdoc/>
    public int GameControllerSetSensorEnabled(nint gameController, SensorType sensor, bool enabled)
    {
        unsafe
        {
            return this.sdl.GameControllerSetSensorEnabled(
                (GameController*)gameController, sensor, enabled ? SdlBool.True : SdlBool.False);
        }
    }

    /// <inheritdoc/>
    public bool GameControllerIsSensorEnabled(nint gameController, SensorType sensor)
    {
        unsafe
        {
            return this.sdl.GameControllerIsSensorEnabled((GameController*)gameController, sensor) == SdlBool.True;
        }
    }

    /// <inheritdoc/>
    public float GameControllerGetSensorDataRate(nint gameController, SensorType sensor)
    {
        unsafe
        {
            return this.sdl.GameControllerGetSensorDataRate((GameController*)gameController, sensor);
        }
    }

    /// <inheritdoc/>
    public int GameControllerGetSensorData(nint gameController, SensorType sensor, ref float[] data)
    {
        unsafe
        {
            fixed (float* pData = data)
            {
                return this.sdl.GameControllerGetSensorData((GameController*)gameController, sensor, pData, data.Length);
            }
        }
    }

    /// <inheritdoc/>
    public int GameControllerAddMapping(string mappingData) => this.sdl.GameControllerAddMapping(mappingData);

    /// <inheritdoc/>
    public int JoystickGetDeviceInstanceID(int deviceIndex) => this.sdl.JoystickGetDeviceInstanceID(deviceIndex);

    /// <inheritdoc/>
    public bool JoystickGetAttached(nint joystick)
    {
        unsafe
        {
            return this.sdl.JoystickGetAttached((Joystick*)joystick) == SdlBool.True;
        }
    }

    /// <inheritdoc/>
    public uint NumJoysticks()
    {
        var totalJoysticks = this.sdl.NumJoysticks();

        return totalJoysticks <= -1 ? 0 : (uint)totalJoysticks;
    }

    /// <inheritdoc/>
    public bool GameControllerHasRumble(nint gameControllerPtr)
    {
        unsafe
        {
            return this.sdl.GameControllerHasRumble((GameController*)gameControllerPtr) == SdlBool.True;
        }
    }

    /// <inheritdoc cref="IDisposable.Dispose"/>
    public void Dispose()
    {
        if (System.Threading.Interlocked.Exchange(ref this.isDisposed, 1) == 0)
        {
            this.sdl.Dispose();
        }

        GC.SuppressFinalize(this);
    }

    /// <summary>
    ///     Get the implementation-dependent GUID for the joystick at a given device index.
    /// </summary>
    /// <param name="deviceIndex">The index of the joystick to query (the N'th joystick on the system.</param>
    /// <returns>
    ///     Returns the GUID of the selected joystick. If called on an invalid index, this function returns a zero GUID.
    /// </returns>
    /// <remarks>
    ///     <para>
    ///         This function can be called before any joysticks are opened.
    ///     </para>
    ///     <para>
    ///         The 'device_index' of the members below is the position of the joystick in SDL's
    ///         current list of attached joysticks (in the range 0..NumJoysticks()-1). It shifts whenever
    ///         any joystick is plugged in or unplugged and is NOT a stable identity.
    ///     </para>
    /// </remarks>
    private Guid JoystickGetDeviceGUID(int deviceIndex)
    {
        var guid = this.sdl.JoystickGetDeviceGUID(deviceIndex);

        unsafe
        {
            var buffer = stackalloc byte[33];

            this.sdl.JoystickGetGUIDString(guid, buffer, 33);

            var guidChars = new ReadOnlySpan<byte>(buffer, 33);
            var terminatorIndex = guidChars.IndexOf((byte)0);
            var length = terminatorIndex == -1 ? 32 : terminatorIndex;

            var guidStr = Encoding.ASCII.GetString(guidChars[..length]);

            return new Guid(guidStr);
        }
    }
}
