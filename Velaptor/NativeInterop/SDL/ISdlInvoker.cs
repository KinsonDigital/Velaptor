// <copyright file="ISdlInvoker.cs" company="KinsonDigital">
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
 */

namespace Velaptor.NativeInterop.SDL;

using System;
using Silk.NET.SDL;

/// <summary>
/// Invokes calls to the <c>SDL</c> library for initializing <c>SDL</c>, pumping events, and managing game controllers.
/// </summary>
/// <remarks>
///     For more information and documentation, refer to the https://wiki.libsdl.org/SDL2/CategoryAPI website.
/// </remarks>
internal interface ISdlInvoker : IDisposable
{
    /// <summary>
    ///     Initializes the <c>SDL</c> library.
    /// </summary>
    /// <returns>
    ///     <c>true</c> if the library was initialized successfully; otherwise, <c>false</c>.
    /// </returns>
    /// <remarks>
    ///     <para>
    ///         This initializes the joystick, events, and game controller subsystems. The file I/O and threading
    ///         subsystems are initialized by default. Logging (such as <b>SDL_Log</b>) works without initialization, too.
    ///     </para>
    ///     <para>
    ///         Subsystem initialization is reference counted. You must call <b>SDL_QuitSubSystem</b> for each call to
    ///         <b>SDL_InitSubSystem</b> to correctly shut down a subsystem manually, or call <see cref="Quit"/> to force
    ///         shutdown. If a subsystem is already loaded, then this call will increase the reference count and return.
    ///     </para>
    /// </remarks>
    bool Init();

    /// <summary>
    ///     Polls for currently pending events.
    /// </summary>
    /// <param name="event">The <see cref="Event"/> structure to be filled with the next event from the queue.</param>
    /// <returns>
    ///     <c>1</c> if there is a pending event or <c>0</c> if there are none available.
    /// </returns>
    /// <remarks>
    ///     <para>
    ///         The next event is removed from the queue and stored in the <see cref="Event"/> structure given by
    ///         <paramref name="event"/>. The <c>1</c> that is returned refers to this event, immediately stored in the
    ///         event structure - not an event to follow.
    ///     </para>
    ///     <para>
    ///         As this method may implicitly call <see cref="PumpEvents"/>, you can only call this method in the thread
    ///         that set the video mode.
    ///     </para>
    ///     <para>
    ///         This is the favored way of receiving system events since it can be done from the main loop and does not
    ///         suspend the main loop while waiting on an event to be posted. The common practice is to fully process the
    ///         event queue once every frame, usually as a first step before updating the game's state.
    ///     </para>
    /// </remarks>
    int PollEvent(ref Event @event);

    /// <summary>
    ///     Pumps the event loop, gathering events from the input devices.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         This method updates the event queue and internal input device state. This should only be run in the thread
    ///         that initialized the video subsystem.
    ///     </para>
    ///     <para>
    ///         This gathers all the pending input information from devices and places it in the event queue. Without calls
    ///         to this method, no events would ever be placed on the queue. Often the need for calls to this method is
    ///         hidden from the user since <see cref="PollEvent"/> implicitly calls it. However, if you are not polling or
    ///         waiting for events (e.g. you are filtering them), then you must call this method to force an event queue
    ///         update.
    ///     </para>
    ///     <para>
    ///         We must call this in the update loop as long as we are not on macOS.
    ///         If on macOS, we DO NOT CALL THIS.
    ///     </para>
    /// </remarks>
    void PumpEvents();

    /// <summary>
    ///     Cleans up all initialized subsystems.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         You should call this method even if you have already shut down each initialized subsystem with
    ///         <b>SDL_QuitSubSystem</b>. It is safe to call this method even in the case of errors during initialization.
    ///     </para>
    ///     <para>
    ///         You can use this method when your application shuts down to make sure <c>SDL</c> is cleaned up, but it is
    ///         not wise to do this from a library or other dynamically loaded code.
    ///     </para>
    /// </remarks>
    void Quit();

    /// <summary>
    /// Shut down specific SDL subsystems.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         If you start a subsystem using a call to that subsystem's init function (for example SDL_VideoInit())
    ///         instead of <see cref="Init"/> or SDL_InitSubSystem(), SDL_QuitSubSystem() and SDL_WasInit() will not work.
    ///         You will need to use that subsystem's quit function (SDL_VideoQuit()) directly instead. But generally,
    ///         you should not be using those functions directly anyhow; use <see cref="Init"/> instead.
    ///     </para>
    ///     <para>
    ///         You still need to call <see cref="Quit"/> even if you close all open subsystems with SDL_QuitSubSystem().
    ///     </para>
    /// </remarks>
    void QuitSubSystem();

    /// <summary>
    ///     Sets a hint with normal priority.
    /// </summary>
    /// <param name="name">The hint to set.</param>
    /// <param name="value">The value of the hint variable.</param>
    /// <remarks>
    ///     <para>
    ///         Hints will not be set if there is an existing override hint or environment variable that takes precedence.
    ///         You can use <b>SDL_SetHintWithPriority</b> to set the hint with override priority instead.
    ///     </para>
    ///     <para>
    ///         The <c>SDL</c> result of whether the hint was set is not surfaced by this method.
    ///     </para>
    /// </remarks>
    void SetHint(string name, string value);

    /// <summary>
    ///     Retrieves a message about the last error that occurred on the current thread.
    /// </summary>
    /// <returns>
    ///     A message with information about the specific error that occurred, or an empty string if there hasn't been
    ///     an error message set since the last call to <see cref="ClearError"/>.
    /// </returns>
    /// <remarks>
    ///     <para>
    ///         The message is only applicable when an <c>SDL</c> function has signaled an error. You must check the return
    ///         values of <c>SDL</c> function calls to determine when to appropriately call this method. You should
    ///         <i>not</i> use the results of this method to decide if an error has occurred! Sometimes <c>SDL</c> will
    ///         set an error string even when reporting success.
    ///     </para>
    ///     <para>
    ///         It is possible for multiple errors to occur before calling this method; only the last error is returned.
    ///     </para>
    ///     <para>
    ///         Error strings are set per-thread, so an error set in a different thread will not interfere with the
    ///         current thread's operation.
    ///     </para>
    /// </remarks>
    string GetError();

    /// <summary>
    ///     Clears any previous error message for this thread.
    /// </summary>
    /// <remarks>
    ///     Call <see cref="GetError"/> before this method if the current error message is needed; once it is cleared,
    ///     it cannot be retrieved again.
    /// </remarks>
    void ClearError();

    /// <summary>
    ///     Starts a rumble effect on a game controller.
    /// </summary>
    /// <param name="gameControllerPtr">A pointer to the controller to vibrate.</param>
    /// <param name="lowFrequencyRumble">
    ///     The intensity of the low frequency (left) rumble motor, from 0 to 0xFFFF. This is the more intense, deep
    ///     rumble.
    /// </param>
    /// <param name="highFrequencyRumble">
    ///     The intensity of the high frequency (right) rumble motor, from 0 to 0xFFFF. This is a lighter rumble that
    ///     is less intense, but more responsive.
    /// </param>
    /// <param name="durationMs">The duration of the rumble effect, in milliseconds.</param>
    /// <returns>
    ///     <c>0</c> on success, or <c>-1</c> if rumble isn't supported on this controller.
    /// </returns>
    /// <remarks>
    ///     <para>
    ///         Each call to this method cancels any previous rumble effect, and calling it with 0 intensity stops any
    ///         rumbling.
    ///     </para>
    ///     <para>
    ///         Use <see cref="GameControllerHasRumble"/> to query whether the controller supports rumble before calling
    ///         this method.
    ///     </para>
    ///     <para>
    ///         Low is more intense rumble and high is less intense, but more responsive
    ///         low_frequency_rumble = high rumble and high_frequency_rumble = light rumble.
    ///     </para>
    /// </remarks>
    int GameControllerRumble(nint gameControllerPtr, ushort lowFrequencyRumble, ushort highFrequencyRumble, uint durationMs);

    /// <summary>
    ///     Gets the <c>SDL</c> compatible GUID of a connected controller from its <c>SDL</c> instance id.
    /// </summary>
    /// <param name="instanceId">The <c>SDL</c> instance id of the connected device.</param>
    /// <returns>
    ///     The 32 character hexadecimal GUID, or an empty GUID if no device with the given instance id is
    ///     currently attached.
    /// </returns>
    /// <remarks>
    ///     This searches <c>SDL's</c> current list of attached joysticks by comparing each index's instance id via
    ///     <see cref="JoystickGetDeviceInstanceID"/> and returns the GUID from <see cref="SdlInvoker.JoystickGetDeviceGUID(int)"/>.
    ///     The GUID is the same value produced by <b>SDL_JoystickGetDeviceGUID</b> and can be used to match devices
    ///     across libraries or to build controller mappings for <see cref="GameControllerAddMapping"/>.
    /// </remarks>
    Guid GetGuidFromInstanceId(int instanceId);

    /// <summary>
    ///     Opens a game controller for use.
    /// </summary>
    /// <param name="joystickIndex">The device index of a device, up to <see cref="NumJoysticks"/>.</param>
    /// <returns>
    ///     A pointer to the opened game controller, or <c>0</c> if an error occurred; call <see cref="GetError"/> for
    ///     more information.
    /// </returns>
    /// <remarks>
    ///     <para>
    ///         The <paramref name="joystickIndex"/> is the same as the <c>device_index</c> used by the other joystick
    ///         device methods and is not a stable identity.
    ///     </para>
    ///     <para>
    ///         The index passed as an argument refers to the N'th game controller on the system. This index is not the
    ///         value which will identify this controller in future controller events. The joystick's instance id will be
    ///         used there instead.
    ///     </para>
    /// </remarks>
    nint GameControllerOpen(int joystickIndex);

    /// <summary>
    ///     Closes a game controller previously opened with <see cref="GameControllerOpen"/>.
    /// </summary>
    /// <param name="gameController">
    ///     A pointer to a game controller identifier previously returned by <see cref="GameControllerOpen"/>.
    /// </param>
    void GameControllerClose(nint gameController);

    /// <summary>
    ///     Gets the implementation-dependent name for an opened game controller.
    /// </summary>
    /// <param name="gameControllerPtr">
    ///     A pointer to a game controller identifier previously returned by <see cref="GameControllerOpen"/>.
    /// </param>
    /// <returns>
    ///     The implementation dependent name for the game controller, or empty if there is no name or
    ///     the identifier passed is invalid.
    /// </returns>
    /// <remarks>
    ///     This is the same name as returned by <b>SDL_GameControllerNameForIndex</b>, but it takes a controller
    ///     identifier instead of the (unstable) device index.
    /// </remarks>
    string GameControllerName(nint gameControllerPtr);

    /// <summary>
    ///     Checks if a controller has been opened and is currently connected.
    /// </summary>
    /// <param name="gameControllerPtr">
    ///     A pointer to a game controller identifier previously returned by <see cref="GameControllerOpen"/>.
    /// </param>
    /// <returns>
    ///     <c>true</c> if the controller has been opened and is currently connected; otherwise, <c>false</c>.
    /// </returns>
    bool GameControllerGetAttached(nint gameControllerPtr);

    /// <summary>
    ///     Gets the current state of a button on a game controller.
    /// </summary>
    /// <param name="gameController">A pointer to a game controller.</param>
    /// <param name="button">A button index (one of the <see cref="GameControllerButton"/> values).</param>
    /// <returns>
    ///     <c>1</c> for pressed state or <c>0</c> for not pressed state or error; call <see cref="GetError"/> for more
    /// information.
    /// </returns>
    byte GameControllerGetButton(nint gameController, GameControllerButton button);

    /// <summary>
    ///     Gets the current state of an axis control on a game controller.
    /// </summary>
    /// <param name="gameControllerPtr">A pointer to a game controller.</param>
    /// <param name="axis">An axis index (one of the <see cref="GameControllerAxis"/> values).</param>
    /// <returns>
    ///     The axis state (including 0) on success or 0 (also) on failure; call <see cref="GetError"/> for more
    ///     information.
    /// </returns>
    /// <remarks>
    ///     <para>The axis indices start at index 0.</para>
    ///     <para>
    ///         For thumbsticks, the state is a value ranging from -32768 (up/left) to 32767 (down/right).
    ///     </para>
    ///     <para>
    ///         Triggers range from 0 when released to 32767 when fully pressed, and never return a negative value. Note
    ///         that this differs from the value reported by the lower-level <b>SDL_JoystickGetAxis</b>, which normally
    ///         uses the full range.
    ///     </para>
    /// </remarks>
    short GameControllerGetAxis(nint gameControllerPtr, GameControllerAxis axis);

    /// <summary>
    ///     Returns whether a game controller has a particular sensor.
    /// </summary>
    /// <param name="gameController">A pointer to the controller to query.</param>
    /// <param name="sensor">The type of sensor to query (one of the <see cref="SensorType"/> values).</param>
    /// <returns>
    ///     <c>true</c> if the sensor exists; otherwise, <c>false</c>.
    /// </returns>
    bool GameControllerHasSensor(nint gameController, SensorType sensor);

    /// <summary>
    ///     Sets whether data reporting for a game controller sensor is enabled.
    /// </summary>
    /// <param name="gameController">A pointer to the controller to update.</param>
    /// <param name="sensor">The type of sensor to enable/disable (one of the <see cref="SensorType"/> values).</param>
    /// <param name="enabled">Whether data reporting should be enabled.</param>
    /// <returns>
    ///     <c>0</c> on success or <c>-1</c> if an error occurred.
    /// </returns>
    int GameControllerSetSensorEnabled(nint gameController, SensorType sensor, bool enabled);

    /// <summary>
    ///     Queries whether sensor data reporting is enabled for a game controller.
    /// </summary>
    /// <param name="gameController">A pointer to the controller to query.</param>
    /// <param name="sensor">The type of sensor to query (one of the <see cref="SensorType"/> values).</param>
    /// <returns>
    ///     <c>true</c> if the sensor is enabled; otherwise, <c>false</c>.
    /// </returns>
    bool GameControllerIsSensorEnabled(nint gameController, SensorType sensor);

    /// <summary>
    ///     Gets the data rate (number of events per second) of a game controller sensor.
    /// </summary>
    /// <param name="gameController">A pointer to the controller to query.</param>
    /// <param name="sensor">The type of sensor to query (one of the <see cref="SensorType"/> values).</param>
    /// <returns>
    ///     The data rate, or <c>0.0f</c> if the data rate is not available.
    /// </returns>
    float GameControllerGetSensorDataRate(nint gameController, SensorType sensor);

    /// <summary>
    ///     Gets the current state of a game controller sensor.
    /// </summary>
    /// <param name="gameController">A pointer to the controller to query.</param>
    /// <param name="sensor">The type of sensor to query (one of the <see cref="SensorType"/> values).</param>
    /// <param name="data">
    ///     A reference to the array of <see cref="float"/> values that is filled with the current sensor state.
    /// </param>
    /// <returns>
    ///     <c>0</c> on success or <c>-1</c> if an error occurred.
    /// </returns>
    /// <remarks>
    ///     The number of values and interpretation of the data is sensor dependent. See <b>SDL_sensor.h</b> for the
    ///     details for each type of sensor.
    /// </remarks>
    int GameControllerGetSensorData(nint gameController, SensorType sensor, ref float[] data);

    /// <summary>
    ///     Adds support for controllers that <c>SDL</c> is unaware of, or causes an existing controller to have a
    ///     different binding.
    /// </summary>
    /// <param name="mappingData">The mapping string.</param>
    /// <returns>
    ///     <c>1</c> if a new mapping is added, <c>0</c> if an existing mapping is updated, or <c>-1</c> on error;
    ///     call <see cref="GetError"/> for more information.
    /// </returns>
    /// <remarks>
    ///     <para>
    ///         The mapping string has the format <c>GUID,name,mapping</c>, where <c>GUID</c> is the string value from
    ///         <see cref="SdlInvoker.JoystickGetDeviceGUID(int)"/>, <c>name</c> is the human readable string for the device, and
    ///         <c>mapping</c> is the controller mappings to joystick ones. Under Windows there is a reserved GUID of
    ///         <c>xinput</c> that covers all XInput devices. The mapping format for a joystick is:
    ///         <list type="bullet">
    ///             <item><description><c>bX</c>: a joystick button, index X</description></item>
    ///             <item><description><c>hX.Y</c>: hat X with value Y</description></item>
    ///             <item><description><c>aX</c>: axis X of the joystick</description></item>
    ///         </list>
    ///         Buttons can be used as controller axes and vice versa.
    ///     </para>
    ///     <para>
    ///         If this method is called before <see cref="Init"/>, <c>SDL</c> will generate a
    ///         <c>SDL_CONTROLLERDEVICEADDED</c> event for matching controllers that are plugged in at the time that
    ///         <see cref="Init"/> is called.
    ///     </para>
    /// </remarks>
    int GameControllerAddMapping(string mappingData);

    /// <summary>
    ///     Gets the instance id of the joystick at the given <paramref name="deviceIndex"/> without opening it.
    /// </summary>
    /// <param name="deviceIndex">The index of the joystick in SDL's current list of attached joysticks.</param>
    /// <returns>
    ///     The instance id, or -1 if the index is invalid.
    /// </returns>
    int JoystickGetDeviceInstanceID(int deviceIndex);

    /// <summary>
    ///     Gets whether the given opened joystick is still attached to the system.
    /// </summary>
    /// <param name="joystick">The pointer to the opened joystick.</param>
    /// <returns>
    ///     <c>true</c> if the joystick is still attached.
    /// </returns>
    bool JoystickGetAttached(nint joystick);

    /// <summary>
    ///     Counts the number of joysticks attached to the system.
    /// </summary>
    /// <returns>
    ///     The number of attached joysticks.
    /// </returns>
    /// <remarks>
    ///     The underlying <b>SDL_NumJoysticks</b> returns a negative error code on failure; this method casts the
    ///     result to <see cref="uint"/>, so a failure surfaces as a very large value. Call <see cref="GetError"/>
    ///     if the returned count is not what you expect.
    /// </remarks>
    uint NumJoysticks();

    /// <summary>
    ///     Queries whether a game controller has rumble support.
    /// </summary>
    /// <param name="gameControllerPtr">A pointer to the controller to query.</param>
    /// <returns>
    ///     <c>true</c> if this controller has rumble support; otherwise, <c>false</c>.
    /// </returns>
    /// <remarks>
    ///     Use <see cref="GameControllerRumble"/> to start a rumble effect on a controller that supports it.
    /// </remarks>
    bool GameControllerHasRumble(nint gameControllerPtr);
}
