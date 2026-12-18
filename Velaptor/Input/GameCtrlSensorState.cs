namespace Velaptor.Input;

// TODO: create docs
internal record struct GameCtrlSensorState
{
    /// <summary>
    /// Gets the raw gyroscope X value in radians/second.
    /// </summary>
    public float GyroX { get; internal set; }

    /// <summary>
    /// Gets the raw gyroscope Y value in radians/second.
    /// </summary>
    public float GyroY { get; internal set; }

    /// <summary>
    /// Gets the raw gyroscope Z value in radians/second.
    /// </summary>
    public float GyroZ { get; internal set; }

    /// <summary>
    /// Gets the raw accelerometer value for the X axis in (m/s²).
    /// </summary>
    public float AccelX { get; internal set; }

    /// <summary>
    /// Gets the raw accelerometer value for the Y axis in (m/s²).
    /// </summary>
    public float AccelY { get; internal set; }

    /// <summary>
    /// Gets the raw accelerometer value for the Z axis in (m/s²).
    /// </summary>
    public float AccelZ { get; internal set; }

    /// <summary>
    /// Gets the tile of the X axis of the game controller in degress.
    /// </summary>
    /// <remarks>This is the rotation around the X axis.</remarks>
    public float TiltX { get; internal set; }

    /// <summary>
    /// Gets the tile of the Y axis of the game controller in degress.
    /// </summary>
    /// <remarks>This is the rotation around the Y axis.</remarks>
    public float TiltY { get; internal set; }

    /// <summary>
    /// Gets the tile of the Z axis of the game controller in degress.
    /// </summary>
    /// <remarks>This is the rotation around the Z axis.</remarks>
    public float TiltZ { get; internal set; }
}
