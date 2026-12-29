// <copyright file="GameControllerScene.cs" company="KinsonDigital">
// Copyright (c) KinsonDigital. All rights reserved.
// </copyright>

// ReSharper disable CompareOfFloatsByEqualityOperator
// ReSharper disable InvocationIsCultureSensitive
namespace VelaptorTesting.Scenes;

using System;
using System.Collections.Frozen;
using System.Linq;
using System.Numerics;
using System.Text;
using Velaptor;
using Velaptor.Factories;
using Velaptor.Input;
using Velaptor.Scene;
using Velum;
using Color = System.Drawing.Color;
using KeyCode = Velaptor.Input.KeyCode;
using VelUpdatable = Velaptor.IUpdatable;

/// <summary>
/// Used to test that the game controller works correctly.
/// </summary>
public class GameControllerScene : SceneBase
{
    private readonly IAppInput<KeyboardState> keyboard;
    private readonly IGameController gameController;
    private readonly BackgroundManager backgroundManager;
    private readonly Label lblInstructions;
    private readonly Label lblDevice1;
    private readonly Label lblDevice2;
    private readonly Label lblFaceButton;
    private readonly Label lblDPad;
    private readonly Label lblBumpersAndSticks;
    private readonly Label lblMisc;
    private readonly Label lblPaddle;
    private readonly Label lblLeftThumbStick;
    private readonly Label lblRightThumbStick;
    private readonly Label lblTriggers;
    private readonly Label lblRumble;
    private readonly Label lblTilt;
    private readonly Label lblGyro;
    private readonly Label lblAccel;
    private readonly StringBuilder deviceText1 = new();
    private readonly StringBuilder deviceText2 = new();
    private readonly StringBuilder faceButtonText = new();
    private readonly StringBuilder dPadText = new();
    private readonly StringBuilder bumpersAndSticksText = new();
    private readonly StringBuilder miscText = new();
    private readonly StringBuilder paddleText = new();
    private readonly StringBuilder leftThumbstickText = new();
    private readonly StringBuilder rightThumbstickText = new();
    private readonly StringBuilder triggersText = new();
    private readonly StringBuilder rumbleStateText = new();
    private readonly StringBuilder tiltText = new();
    private readonly StringBuilder gyroText = new();
    private readonly StringBuilder accelText = new();
    private readonly string[] baseInstructions =
    [
        "  - Press 'left' and 'right' to change test modes.",
        "  - Press 'enter' to enable/disable a controller.",
    ];
    private KeyboardState prevKeyState;
    private (bool Active, int Id)[] deviceIds = [];
    private ControllerTestState currentTestState = ControllerTestState.Buttons;
    private RumbleToManipulate rumbleType = RumbleToManipulate.Light;
    private bool useRawAxisValues;

    /// <summary>
    /// Initializes a new instance of the <see cref="GameControllerScene"/> class.
    /// </summary>
    public GameControllerScene()
    {
        this.keyboard = HardwareFactory.GetKeyboard();
        this.gameController = HardwareFactory.GetGameController();
        this.backgroundManager = new BackgroundManager();

        this.lblInstructions = new Label { FontSize = 14 };

        this.lblDevice1 = new Label { FontSize = 10 };
        this.lblDevice2 = new Label { FontSize = 10 };

        this.lblFaceButton = new Label { FontSize = 10 };
        this.lblFaceButton.DisabledColor = this.lblFaceButton.DisabledColor.IncreaseBrightness(0.75f);

        this.lblDPad = new Label { FontSize = 10 };
        this.lblDPad.DisabledColor = this.lblDPad.DisabledColor.IncreaseBrightness(0.75f);

        this.lblBumpersAndSticks = new Label { FontSize = 10 };
        this.lblBumpersAndSticks.DisabledColor = this.lblBumpersAndSticks.DisabledColor.IncreaseBrightness(0.75f);

        this.lblMisc = new Label { FontSize = 10 };
        this.lblMisc.DisabledColor = this.lblMisc.DisabledColor.IncreaseBrightness(0.75f);

        this.lblPaddle = new Label { FontSize = 10 };
        this.lblPaddle.DisabledColor = this.lblPaddle.DisabledColor.IncreaseBrightness(0.75f);

        this.lblLeftThumbStick = new Label { FontSize = 10 };
        this.lblLeftThumbStick.DisabledColor = this.lblLeftThumbStick.DisabledColor.IncreaseBrightness(0.75f);

        this.lblRightThumbStick = new Label { FontSize = 10 };
        this.lblRightThumbStick.DisabledColor = this.lblRightThumbStick.DisabledColor.IncreaseBrightness(0.75f);

        this.lblTriggers = new Label { FontSize = 10 };
        this.lblTriggers.DisabledColor = this.lblTriggers.DisabledColor.IncreaseBrightness(0.75f);

        this.lblRumble = new Label { FontSize = 10 };
        this.lblRumble.DisabledColor = this.lblRumble.DisabledColor.IncreaseBrightness(0.75f);

        this.lblTilt = new Label { FontSize = 10 };
        this.lblTilt.DisabledColor = this.lblTilt.DisabledColor.IncreaseBrightness(0.75f);

        this.lblGyro = new Label { FontSize = 10 };
        this.lblGyro.DisabledColor = this.lblGyro.DisabledColor.IncreaseBrightness(0.75f);

        this.lblAccel = new Label { FontSize = 10 };
        this.lblAccel.DisabledColor = this.lblAccel.DisabledColor.IncreaseBrightness(0.75f);
    }

    /// <inheritdoc cref="IScene.LoadContent"/>.
    public override void LoadContent()
    {
        if (IsLoaded)
        {
            return;
        }

        this.backgroundManager.Load(new Vector2(WindowCenter.X, WindowCenter.Y));
        this.lblInstructions.Load();
        this.lblDevice1.Load();
        this.lblDevice2.Load();
        this.lblFaceButton.Load();
        this.lblDPad.Load();
        this.lblBumpersAndSticks.Load();
        this.lblMisc.Load();
        this.lblPaddle.Load();
        this.lblLeftThumbStick.Load();
        this.lblRightThumbStick.Load();
        this.lblTriggers.Load();
        this.lblRumble.Load();
        this.lblTilt.Load();
        this.lblGyro.Load();
        this.lblAccel.Load();

        base.LoadContent();
    }

    /// <inheritdoc cref="IScene.UnloadContent"/>.
    public override void UnloadContent()
    {
        if (!IsLoaded)
        {
            return;
        }

        this.lblInstructions.Unload();
        this.lblDevice1.Unload();
        this.lblDevice2.Unload();
        this.lblFaceButton.Unload();
        this.lblDPad.Unload();
        this.lblBumpersAndSticks.Unload();
        this.lblMisc.Unload();
        this.lblPaddle.Unload();
        this.lblLeftThumbStick.Unload();
        this.lblRightThumbStick.Unload();
        this.lblTriggers.Unload();
        this.lblRumble.Unload();
        this.lblTilt.Unload();
        this.lblGyro.Unload();
        this.lblAccel.Unload();

        this.backgroundManager.Unload();

        base.UnloadContent();
    }

    /// <inheritdoc cref="VelUpdatable.Update"/>.
    public override void Update(FrameTime frameTime)
    {
        ProcessKeyboardInput();

        this.deviceText1.Clear();
        this.deviceText2.Clear();
        this.faceButtonText.Clear();
        this.dPadText.Clear();
        this.bumpersAndSticksText.Clear();
        this.miscText.Clear();
        this.paddleText.Clear();
        this.leftThumbstickText.Clear();
        this.rightThumbstickText.Clear();
        this.triggersText.Clear();
        this.rumbleStateText.Clear();
        this.tiltText.Clear();
        this.gyroText.Clear();
        this.accelText.Clear();

        this.lblFaceButton.Text = string.Empty;

        var activeId = this.deviceIds.FirstOrDefault((i) => i.Active).Id;
        this.deviceIds = [.. this.gameController.DeviceIdsAndNames.Select((d) => (d.Id == activeId, d.Id))];

        if (this.deviceIds.Length <= 0)
        {
            this.lblDevice1.TextColor = Color.MediumSeaGreen;
            this.deviceText1.Append("No controllers connected.");
        }
        else
        {
            // If no ctrl IDs are active, make the first one active
            if (this.deviceIds.All(c => !c.Active))
            {
                this.deviceIds[0].Active = true;
            }

            this.deviceText1.AppendLine("Connected Controllers: ");

            GameControllerState deviceState = default;

            // Display the connected controller names
            for (var i = 0; i < this.deviceIds.Length; i++)
            {
                if (i >= 2)
                {
                    break;
                }

                var (active, id) = this.deviceIds[i];
                var currentDeviceState = this.gameController.GetState(id);

                var downBtns = currentDeviceState.GetDownButtons();

                foreach (var btn in downBtns)
                {
                    if (btn == ControllerButton.South)
                    {
                    }
                }

                if (active)
                {
                    deviceState = currentDeviceState;
                }

                if (i == 0)
                {
                    this.lblDevice1.TextColor = active ? Color.MediumSeaGreen : Color.White;
                    this.deviceText1.AppendLine($"Device ID: {id}: ({(active ? "Active" : "Inactive")}) {currentDeviceState.Name}");
                    this.deviceText1.AppendLine($"    - ID: {currentDeviceState.Guid}");
                    this.deviceText1.AppendLine($"    - Enabled: {(currentDeviceState.Enabled ? "Yes" : "No")}");
                    this.deviceText1.AppendLine($"    - Has Rumble: {(currentDeviceState.HasRumble ? "Yes" : "No")}");
                    this.deviceText1.AppendLine($"    - Has Sensors: {(currentDeviceState.HasSensors ? "Yes" : "No")}");
                    this.deviceText1.AppendLine($"    - Sensors Enabled: {(currentDeviceState.SensorsEnabled ? "Yes" : "No")}");
                }
                else
                {
                    this.lblDevice2.TextColor = active ? Color.MediumSeaGreen : Color.White;
                    this.deviceText2.AppendLine($"Device ID: {id}: ({(active ? "Active" : "Inactive")}) {currentDeviceState.Name}");
                    this.deviceText2.AppendLine($"    - ID: {currentDeviceState.Guid}");
                    this.deviceText2.AppendLine($"    - Enabled: {(currentDeviceState.Enabled ? "Yes" : "No")}");
                    this.deviceText2.AppendLine($"    - Has Rumble: {(currentDeviceState.HasRumble ? "Yes" : "No")}");
                    this.deviceText2.AppendLine($"    - Has Sensors: {(currentDeviceState.HasSensors ? "Yes" : "No")}");
                    this.deviceText2.AppendLine($"    - Sensors Enabled: {(currentDeviceState.SensorsEnabled ? "Yes" : "No")}");
                }
            }

            var activeStateIndex = Array.FindIndex(this.deviceIds, (i) => i.Active);

            if (activeStateIndex != -1)
            {
                var currentCtrlState = this.gameController.GetState(this.deviceIds[activeStateIndex].Id);

                switch (this.currentTestState)
                {
                    case ControllerTestState.Buttons:
                        this.faceButtonText.AppendLine($"North: {currentCtrlState.IsButtonDown(ControllerButton.North)}");
                        this.faceButtonText.AppendLine($"East: {currentCtrlState.IsButtonDown(ControllerButton.East)}");
                        this.faceButtonText.AppendLine($"South: {currentCtrlState.IsButtonDown(ControllerButton.South)}");
                        this.faceButtonText.AppendLine($"West: {currentCtrlState.IsButtonDown(ControllerButton.West)}");

                        this.dPadText.AppendLine($"DPad Up: {currentCtrlState.IsButtonDown(ControllerButton.DPadUp)}");
                        this.dPadText.AppendLine($"DPad Right: {currentCtrlState.IsButtonDown(ControllerButton.DPadRight)}");
                        this.dPadText.AppendLine($"DPad Down: {currentCtrlState.IsButtonDown(ControllerButton.DPadDown)}");
                        this.dPadText.AppendLine($"DPad Left: {currentCtrlState.IsButtonDown(ControllerButton.DPadLeft)}");

                        this.bumpersAndSticksText.AppendLine(
                            $"Left Bumper/Shoulder: {currentCtrlState.IsButtonDown(ControllerButton.LeftShoulder)}");
                        this.bumpersAndSticksText.AppendLine(
                            $"Right Bumper/Shoulder: {currentCtrlState.IsButtonDown(ControllerButton.RightShoulder)}");

                        this.bumpersAndSticksText.AppendLine($"Left Stick: {currentCtrlState.IsButtonDown(ControllerButton.LeftStick)}");
                        this.bumpersAndSticksText.AppendLine($"Right Stick: {currentCtrlState.IsButtonDown(ControllerButton.RightStick)}");

                        this.miscText.AppendLine($"Back: {currentCtrlState.IsButtonDown(ControllerButton.Back)}");
                        this.miscText.AppendLine($"Guide/Home: {currentCtrlState.IsButtonDown(ControllerButton.Guide)}");
                        this.miscText.AppendLine($"Start: {currentCtrlState.IsButtonDown(ControllerButton.Start)}");
                        this.miscText.AppendLine($"Misc1: {currentCtrlState.IsButtonDown(ControllerButton.Misc1)}");
                        this.miscText.AppendLine($"Touchpad: {currentCtrlState.IsButtonDown(ControllerButton.TouchPad)}");

                        this.paddleText.AppendLine($"Paddle 1: {currentCtrlState.IsButtonDown(ControllerButton.Paddle1)}");
                        this.paddleText.AppendLine($"Paddle 2: {currentCtrlState.IsButtonDown(ControllerButton.Paddle2)}");
                        this.paddleText.AppendLine($"Paddle 3: {currentCtrlState.IsButtonDown(ControllerButton.Paddle3)}");
                        this.paddleText.AppendLine($"Paddle 4: {currentCtrlState.IsButtonDown(ControllerButton.Paddle4)}");

                        this.lblFaceButton.Enabled = deviceState.Enabled;
                        this.lblDPad.Enabled = deviceState.Enabled;
                        this.lblBumpersAndSticks.Enabled = deviceState.Enabled;
                        this.lblMisc.Enabled = deviceState.Enabled;
                        this.lblPaddle.Enabled = deviceState.Enabled;
                        break;
                    case ControllerTestState.Axes:
                        // Show left thumbstick info
                        var leftThumbDirection = Math.Round(currentCtrlState.GetThumbStickDirection(ThumbSticks.Left), 2);

                        var leftThumbX = this.useRawAxisValues
                            ? currentCtrlState.GetRawThumbStickX(ThumbSticks.Left).ToString()
                            : $"{Math.Round(currentCtrlState.GetThumbStickX(ThumbSticks.Left), 4):F4}";

                        var leftThumbY = this.useRawAxisValues
                            ? currentCtrlState.GetRawThumbStickY(ThumbSticks.Left).ToString()
                            : $"{Math.Round(currentCtrlState.GetThumbStickY(ThumbSticks.Left), 4):F4}";

                        var leftThumbPosition = $"{Math.Round(currentCtrlState.GetThumbStickPosition(ThumbSticks.Left), 2):F2}";

                        this.leftThumbstickText.AppendLine(
                            $"Left Thumbstick Direction: {(leftThumbDirection == -1 ? "Center" : $"{leftThumbDirection:F2}")}");
                        this.leftThumbstickText.AppendLine($"Left Thumbstick X: {leftThumbX}");
                        this.leftThumbstickText.AppendLine($"Left Thumbstick Y: {leftThumbY}");
                        this.leftThumbstickText.AppendLine($"Left Thumbstick Position: {leftThumbPosition}");

                        // Show right thumbstick info
                        var rightThumbDirection = Math.Round(currentCtrlState.GetThumbStickDirection(ThumbSticks.Right), 2);

                        var rightThumbX = this.useRawAxisValues
                            ? currentCtrlState.GetRawThumbStickX(ThumbSticks.Right).ToString()
                            : $"{Math.Round(currentCtrlState.GetThumbStickX(ThumbSticks.Right), 4):F4}";

                        var rightThumbY = this.useRawAxisValues
                            ? currentCtrlState.GetRawThumbStickY(ThumbSticks.Right).ToString()
                            : $"{Math.Round(currentCtrlState.GetThumbStickY(ThumbSticks.Right), 4):F4}";

                        var rightThumbPosition = $"{Math.Round(currentCtrlState.GetThumbStickPosition(ThumbSticks.Right), 2):F2}";
                        this.rightThumbstickText.AppendLine(
                            $"Right Thumbstick Direction: {(rightThumbDirection == -1 ? "Center" : $"{rightThumbDirection:F2}")}");
                        this.rightThumbstickText.AppendLine($"Right Thumbstick X: {rightThumbX}");
                        this.rightThumbstickText.AppendLine($"Right Thumbstick Y: {rightThumbY}");
                        this.rightThumbstickText.AppendLine($"Right Thumbstick Position: {rightThumbPosition}");

                        // Show left trigger info
                        var leftTriggerPos = this.useRawAxisValues
                            ? currentCtrlState.GetRawTriggerPosition(Triggers.Left).ToString()
                            : $"{Math.Round(currentCtrlState.GetTriggerPosition(Triggers.Left), 2):F2}";

                        this.triggersText.AppendLine($"Left Trigger Position: {leftTriggerPos}{(this.useRawAxisValues ? string.Empty : "%")}");

                        // Show right trigger info
                        var rightTriggerPos = this.useRawAxisValues
                            ? currentCtrlState.GetRawTriggerPosition(Triggers.Right).ToString()
                            : $"{Math.Round(currentCtrlState.GetTriggerPosition(Triggers.Right), 2):F2}";

                        this.triggersText.AppendLine($"Right Trigger Position: {rightTriggerPos}{(this.useRawAxisValues ? string.Empty : "%")}");

                        this.lblLeftThumbStick.Enabled = deviceState.Enabled;
                        this.lblRightThumbStick.Enabled = deviceState.Enabled;
                        this.lblTriggers.Enabled = deviceState.Enabled;
                        break;
                    case ControllerTestState.Rumble:
                        // Show rumble info
                        if (deviceState.HasRumble)
                        {
                            this.rumbleStateText.AppendLine($"Rumble Type: {this.rumbleType}");
                            this.rumbleStateText.AppendLine($"Heavy Rumble Intensity: {currentCtrlState.HeavyRumbleIntensity:F2}%");
                            this.rumbleStateText.AppendLine($"Light Rumble Intensity: {currentCtrlState.LightRumbleIntensity:F2}%");
                        }
                        else
                        {
                            this.rumbleStateText.AppendLine("No rumble.");
                        }

                        this.lblRumble.Enabled = deviceState is { Enabled: true, HasRumble: true };
                        break;
                    case ControllerTestState.Sensors:
                        // Show gyro info
                        if (deviceState.HasSensors)
                        {
                            if (deviceState.SensorsEnabled)
                            {
                                this.tiltText.AppendLine($"Tilt X(deg): {Math.Round(deviceState.Sensor.TiltX, 2)}");
                                this.tiltText.AppendLine($"Tilt Y(deg): {Math.Round(deviceState.Sensor.TiltY, 2)}");
                                this.tiltText.AppendLine($"Tilt Z(deg): {Math.Round(deviceState.Sensor.TiltZ, 2)}");

                                this.gyroText.AppendLine($"Gyro X: {Math.Round(deviceState.Sensor.GyroX, 2)}");
                                this.gyroText.AppendLine($"Gyro Y: {Math.Round(deviceState.Sensor.GyroY, 2)}");
                                this.gyroText.AppendLine($"Gyro Z: {Math.Round(deviceState.Sensor.GyroZ, 2)}");

                                this.accelText.AppendLine($"Accel X: {Math.Round(deviceState.Sensor.AccelX, 2)}");
                                this.accelText.AppendLine($"Accel Y: {Math.Round(deviceState.Sensor.AccelY, 2)}");
                                this.accelText.AppendLine($"Accel Z: {Math.Round(deviceState.Sensor.AccelZ, 2)}");
                            }
                            else
                            {
                                this.tiltText.AppendLine("Sensors Disabled.");
                            }
                        }

                        break;
                }

                // Stop the rumble when moving to other testing states besides rumble
                if (this.currentTestState != ControllerTestState.Rumble)
                {
                    this.gameController.StopAllRumble();
                }
            }
        }

        const int leftOffset = 100;
        var heightQuarter = WindowSize.Height / 4;
        var widthEighth = WindowSize.Width / 8;
        var heightEighth = WindowSize.Height / 8;

        this.lblInstructions.Position = new Vector2(WindowCenter.X - this.lblInstructions.HalfWidth, 25);
        this.lblInstructions.Update();

        this.lblDevice1.Text = this.deviceText1.ToString();
        this.lblDevice1.Position = new Vector2(WindowCenter.X - this.lblDevice1.HalfWidth, this.lblInstructions.Bottom + 50);
        this.lblDevice1.Update();

        this.lblDevice2.Text = this.deviceText2.ToString();
        this.lblDevice2.Position = new Vector2(this.lblDevice1.Position.X, this.lblDevice1.Bottom + 50);
        this.lblDevice2.Update();

        switch (this.currentTestState)
        {
            case ControllerTestState.Buttons:
                this.lblInstructions.Text = "Test all buttons.\n";
                this.lblInstructions.Text += string.Join('\n', this.baseInstructions);

                // Left side of the window
                this.lblFaceButton.Text = this.faceButtonText.ToString();
                this.lblFaceButton.Position = new Vector2(widthEighth * 1, (heightEighth * 3) - this.lblFaceButton.HalfHeight);
                this.lblFaceButton.Update();

                this.lblDPad.Text = this.dPadText.ToString();
                this.lblDPad.Position = new Vector2(WindowSize.Width - (leftOffset * 5), (heightEighth * 3) - this.lblPaddle.HalfHeight);
                this.lblDPad.Update();

                this.lblBumpersAndSticks.Text = this.bumpersAndSticksText.ToString();
                this.lblBumpersAndSticks.Position =
                    new Vector2(WindowSize.Width - (leftOffset * 5), (heightQuarter * 3) - this.lblMisc.HalfHeight);
                this.lblBumpersAndSticks.Update();

                this.lblMisc.Text = this.miscText.ToString();
                this.lblMisc.Position = new Vector2(widthEighth * 1, (heightQuarter * 3) - this.lblBumpersAndSticks.HalfHeight);
                this.lblMisc.Update();

                // Right side of the window
                this.lblPaddle.Text = this.paddleText.ToString();
                this.lblPaddle.Position =
                    new Vector2(WindowCenter.X - this.lblPaddle.HalfWidth, (heightQuarter * 3) - this.lblDPad.HalfHeight);
                this.lblPaddle.Update();
                break;
            case ControllerTestState.Axes:
                this.lblInstructions.Text = "Test all axes.\n";
                this.lblInstructions.Text += string.Join('\n', this.baseInstructions);
                this.lblInstructions.Text += "\n  - Press 'space' to toggle raw values.";

                // Left Thumbstick
                this.lblLeftThumbStick.Text = this.leftThumbstickText.ToString();
                this.lblLeftThumbStick.Position = new Vector2(widthEighth, heightEighth * 4);
                this.lblLeftThumbStick.Update();

                // Right Thumbstick
                this.lblRightThumbStick.Text = this.rightThumbstickText.ToString();
                this.lblRightThumbStick.Position = new Vector2(WindowSize.Width - (leftOffset * 6), heightEighth * 4);
                this.lblRightThumbStick.Update();

                // Triggers
                this.lblTriggers.Text = this.triggersText.ToString();
                this.lblTriggers.Position = new Vector2(WindowCenter.X - this.lblTriggers.HalfWidth, heightEighth * 6);
                this.lblTriggers.Update();
                break;
            case ControllerTestState.Rumble:
                string[] rumbleInstructions =
                [
                    .. this.baseInstructions,
                    "  - Press 'space' to change rumble type",
                    "  - Press 'up' to increase rumble intensity.",
                    "  - Press 'down' to decrease rumble intensity.",
                ];

                this.lblInstructions.Text = "Test rumble.\n";
                this.lblInstructions.Text += string.Join('\n', rumbleInstructions);
                this.lblRumble.Text = this.rumbleStateText.ToString();
                this.lblRumble.Position = new Vector2(WindowCenter.X - this.lblRumble.HalfWidth, heightEighth * 6);
                this.lblRumble.Update();
                break;
            case ControllerTestState.Sensors:
                string[] gyroInstructions =
                [
                    .. this.baseInstructions,
                    "  - Press 'Space' to enable/disable sensors.",
                ];

                this.lblInstructions.Text = "Test sensors.\n";
                this.lblInstructions.Text += string.Join('\n', gyroInstructions);

                this.lblTilt.Text = this.tiltText.ToString();
                this.lblTilt.Position = new Vector2(widthEighth * 2, heightEighth * 6);
                this.lblTilt.Update();

                this.lblGyro.Text = this.gyroText.ToString();
                this.lblGyro.Position = new Vector2(WindowCenter.X - (this.lblTilt.Width / 2f), heightEighth * 6);
                this.lblGyro.Update();

                this.lblAccel.Text = this.accelText.ToString();
                this.lblAccel.Position = new Vector2(widthEighth * 5, heightEighth * 6);
                this.lblAccel.Update();
                break;
        }

        base.Update(frameTime);
    }

    /// <inheritdoc cref="IDrawable.Render"/>
    public override void Render()
    {
        this.backgroundManager.Render();

        this.lblInstructions.Render();
        this.lblDevice1.Render();
        this.lblDevice2.Render();

        switch (this.currentTestState)
        {
            case ControllerTestState.Buttons:
                this.lblFaceButton.Render();
                this.lblDPad.Render();
                this.lblBumpersAndSticks.Render();
                this.lblMisc.Render();
                this.lblPaddle.Render();
                break;
            case ControllerTestState.Axes:
                this.lblLeftThumbStick.Render();
                this.lblRightThumbStick.Render();
                this.lblTriggers.Render();
                break;
            case ControllerTestState.Rumble:
                this.lblRumble.Render();
                break;
            case ControllerTestState.Sensors:
                this.lblTilt.Render();
                this.lblGyro.Render();
                this.lblAccel.Render();
                break;
        }

        base.Render();
    }

    private void ProcessKeyboardInput()
    {
        var currentKeyState = this.keyboard.GetPrimaryState();

        if (currentKeyState.IsKeyUp(KeyCode.Enter) && this.prevKeyState.IsKeyDown(KeyCode.Enter))
        {
            foreach ((var active, var id) in this.deviceIds)
            {
                if (active)
                {
                    var deviceState = this.gameController.GetState(id);

                    this.gameController.SetEnableState(id, !deviceState.Enabled);
                    break;
                }
            }
        }

        if (currentKeyState.IsKeyUp(KeyCode.Left) && this.prevKeyState.IsKeyDown(KeyCode.Left))
        {
            var min = Enum.GetValues<ControllerTestState>().Min(i => i);
            var max = Enum.GetValues<ControllerTestState>().Max(i => i);

            this.currentTestState = this.currentTestState == min ? max : this.currentTestState - 1;
        }

        if (currentKeyState.IsKeyUp(KeyCode.Right) && this.prevKeyState.IsKeyDown(KeyCode.Right))
        {
            var min = Enum.GetValues<ControllerTestState>().Min(i => i);
            var max = Enum.GetValues<ControllerTestState>().Max(i => i);

            this.currentTestState = this.currentTestState == max ? min : this.currentTestState + 1;
        }

        // Move to next controller
        if (currentKeyState.IsKeyUp(KeyCode.PageDown) && this.prevKeyState.IsKeyDown(KeyCode.PageDown))
        {
            if (this.deviceIds.Length > 0)
            {
                var currentActiveIndex = Array.FindIndex(this.deviceIds, (i) => i.Active);
                var nextIndex = (currentActiveIndex + 1) % this.deviceIds.Length;

                this.deviceIds[currentActiveIndex].Active = false;
                this.deviceIds[nextIndex].Active = true;
            }
        }

        // Move to previous controller
        if (currentKeyState.IsKeyUp(KeyCode.PageUp) && this.prevKeyState.IsKeyDown(KeyCode.PageUp))
        {
            if (this.deviceIds.Length > 0)
            {
                var currentActiveIndex = Array.FindIndex(this.deviceIds, (i) => i.Active);
                var nextActiveIndex = currentActiveIndex <= 0 ? this.deviceIds.Length - 1 : currentActiveIndex - 1;
                this.deviceIds[currentActiveIndex].Active = false;
                this.deviceIds[nextActiveIndex].Active = true;
            }
        }

        if (this.currentTestState == ControllerTestState.Axes)
        {
            if (currentKeyState.IsKeyUp(KeyCode.Space) && this.prevKeyState.IsKeyDown(KeyCode.Space))
            {
                this.useRawAxisValues = !this.useRawAxisValues;
            }
        }

        if (this.currentTestState == ControllerTestState.Rumble)
        {
            var activeDeviceId = this.deviceIds.Where(d => d.Active).Select(d => d.Id).FirstOrDefault(-1);
            var currentControllerState = this.gameController.GetState(activeDeviceId);

            // Increase rumble intensity
            if (currentKeyState.IsKeyUp(KeyCode.Up) && this.prevKeyState.IsKeyDown(KeyCode.Up))
            {
                var intensity = this.rumbleType == RumbleToManipulate.Light
                    ? currentControllerState.LightRumbleIntensity
                    : currentControllerState.HeavyRumbleIntensity;

                if (this.rumbleType == RumbleToManipulate.Light)
                {
                    this.gameController.RumbleLight(activeDeviceId, intensity + 10);
                }
                else
                {
                    this.gameController.RumbleHeavy(activeDeviceId, intensity + 10);
                }
            }

            // Decrease rumble intensity
            if (currentKeyState.IsKeyUp(KeyCode.Down) && this.prevKeyState.IsKeyDown(KeyCode.Down))
            {
                var intensity = this.rumbleType == RumbleToManipulate.Light
                    ? currentControllerState.LightRumbleIntensity
                    : currentControllerState.HeavyRumbleIntensity;

                if (this.rumbleType == RumbleToManipulate.Light)
                {
                    this.gameController.RumbleLight(activeDeviceId, intensity - 10);
                }
                else
                {
                    this.gameController.RumbleHeavy(activeDeviceId, intensity - 10);
                }
            }

            // Change rumble type
            if (currentKeyState.IsKeyUp(KeyCode.Space) && this.prevKeyState.IsKeyDown(KeyCode.Space))
            {
                this.rumbleType = this.rumbleType switch
                {
                    RumbleToManipulate.Light => RumbleToManipulate.Heavy,
                    RumbleToManipulate.Heavy => RumbleToManipulate.Light,
                    _ => this.rumbleType,
                };
            }
        }

        if (this.currentTestState == ControllerTestState.Sensors)
        {
            if (currentKeyState.IsKeyUp(KeyCode.Space) && this.prevKeyState.IsKeyDown(KeyCode.Space))
            {
                var activeDeviceId = this.deviceIds.Any(d => d.Active)
                    ? this.deviceIds.FirstOrDefault(d => d.Active).Id
                    : -1;

                if (activeDeviceId != -1)
                {
                    var deviceState = this.gameController.GetState(activeDeviceId);

                    if (deviceState.SensorsEnabled)
                    {
                        this.gameController.DisableSensors(activeDeviceId);
                    }
                    else
                    {
                        this.gameController.EnableSensors(activeDeviceId);
                    }
                }
            }
        }

        this.prevKeyState = currentKeyState;
    }
}
