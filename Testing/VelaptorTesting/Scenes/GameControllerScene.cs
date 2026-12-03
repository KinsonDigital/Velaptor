// <copyright file="GameControllerScene.cs" company="KinsonDigital">
// Copyright (c) KinsonDigital. All rights reserved.
// </copyright>

// ReSharper disable CompareOfFloatsByEqualityOperator
// ReSharper disable InvocationIsCultureSensitive

namespace VelaptorTesting.Scenes;

using System;
using System.Linq;
using System.Numerics;
using System.Text;
using Velaptor;
using Velaptor.Factories;
using Velaptor.Input;
using Velaptor.Scene;
using Velum;
using VelUpdatable = Velaptor.IUpdatable;

public enum ControllerTestState
{
    Buttons,

    Axes,

    Rumble
}

public enum RumbleType
{
    Light,
    Heavy
}

/// <summary>
/// Used to test that the game controller works correctly.
/// </summary>
public class GameControllerScene : SceneBase
{
    private readonly IAppInput<KeyboardState> keyboard;
    private readonly IGameController gameController;
    private readonly BackgroundManager backgroundManager;
    private readonly Label lblInstructions;
    private readonly Label lblControllers;
    private readonly Label lblFaceButton;
    private readonly Label lblDPad;
    private readonly Label lblBumpersAndSticks;
    private readonly Label lblMisc;
    private readonly Label lblPaddle;
    private readonly Label lblLeftThumbStick;
    private readonly Label lblRightThumbStick;
    private readonly Label lblTriggers;
    private readonly Label lblRumbleState;
    private readonly StringBuilder controllersText = new ();
    private readonly StringBuilder faceButtonText = new ();
    private readonly StringBuilder dPadText = new ();
    private readonly StringBuilder bumpersAndSticksText = new ();
    private readonly StringBuilder miscText = new ();
    private readonly StringBuilder paddleText = new ();
    private readonly StringBuilder leftThumbstickText = new ();
    private readonly StringBuilder rightThumbstickText = new ();
    private readonly StringBuilder triggersText = new ();
    private readonly StringBuilder rumbleStateText = new ();
    private GameControllerState prevCtrlState;
    private KeyboardState prevKeyState;
    private (bool active, int id)[] ctrlIds = [];
    private ControllerTestState currentTestState = ControllerTestState.Buttons;
    private RumbleType rumbleType = RumbleType.Light;

    private readonly string[] btnAndAxesInstructions =
    [
        "Try all buttons, joysticks, triggers, and rumble.",
        "Press 'left' and 'right' to change test modes.",
        "Press 'enter' to enable/disable controller."
    ];

    /// <summary>
    /// Initializes a new instance of the <see cref="GameControllerScene"/> class.
    /// </summary>
    public GameControllerScene()
    {
        this.keyboard = HardwareFactory.GetKeyboard();
        this.gameController = HardwareFactory.GetGameController();
        this.backgroundManager = new BackgroundManager();

        this.lblInstructions = new Label { FontSize = 10 };
        this.lblControllers = new Label { FontSize = 10 };

        this.lblFaceButton = new Label { FontSize = 10 };
        this.lblFaceButton.DisabledColor = this.lblFaceButton.DisabledColor.IncreaseBrightness(0.75f);

        this.lblDPad = new Label { FontSize = 10 };
        this.lblBumpersAndSticks = new Label { FontSize = 10 };
        this.lblMisc = new Label { FontSize = 10 };
        this.lblPaddle = new Label { FontSize = 10 };
        this.lblLeftThumbStick = new Label { FontSize = 10 };
        this.lblRightThumbStick = new Label { FontSize = 10 };
        this.lblTriggers = new Label { FontSize = 10 };
        this.lblRumbleState = new Label { FontSize = 10 };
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
        this.lblControllers.Load();
        this.lblFaceButton.Load();
        this.lblDPad.Load();
        this.lblBumpersAndSticks.Load();
        this.lblMisc.Load();
        this.lblPaddle.Load();
        this.lblLeftThumbStick.Load();
        this.lblRightThumbStick.Load();
        this.lblTriggers.Load();
        this.lblRumbleState.Load();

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
        this.lblControllers.Unload();
        this.lblFaceButton.Unload();
        this.lblDPad.Unload();
        this.lblBumpersAndSticks.Unload();
        this.lblMisc.Unload();
        this.lblPaddle.Unload();
        this.lblLeftThumbStick.Unload();
        this.lblRightThumbStick.Unload();
        this.lblTriggers.Unload();
        this.lblRumbleState.Unload();

        this.backgroundManager.Unload();

        base.UnloadContent();
    }

    /// <inheritdoc cref="VelUpdatable.Update"/>.
    public override void Update(FrameTime frameTime)
    {
        ProcessKeyboardInput();

        this.controllersText.Clear();
        this.faceButtonText.Clear();
        this.dPadText.Clear();
        this.bumpersAndSticksText.Clear();
        this.miscText.Clear();
        this.paddleText.Clear();
        this.leftThumbstickText.Clear();
        this.rightThumbstickText.Clear();
        this.triggersText.Clear();
        this.rumbleStateText.Clear();

        this.lblFaceButton.Text = string.Empty;

        var activeId = this.ctrlIds.FirstOrDefault((i) => i.active).id;
        this.ctrlIds = this.gameController.ConnectedDeviceIds.Select((d) => (d == activeId, d)).ToArray();

        if (this.ctrlIds.Length <= 0)
        {
            this.controllersText.Append("No controllers connected.");
        }
        else
        {
            // If no ctrl IDs are active, make the first one active
            if (this.ctrlIds.All(c => !c.active))
            {
                this.ctrlIds[0].active = true;
            }

            this.controllersText.AppendLine("Connected Controllers: ");

            // Display the connected controller names
            foreach (var (active, id) in this.ctrlIds)
            {
                var ctrlState = this.gameController.GetState(id);

                this.controllersText.AppendLine($"{id + 1}: ({(active ? "Active" : "Inactive")}) {ctrlState.Name}");
                this.controllersText.AppendLine($"    - ID: {ctrlState.Guid}");
                this.controllersText.AppendLine($"    - Enabled: {(ctrlState.Enabled ? "Yes" : "No")}");
            }

            var activeStateIndex = Array.FindIndex(this.ctrlIds, (i) => i.active);

            if (activeStateIndex != -1)
            {
                var currentCtrlState = this.gameController.GetState(this.ctrlIds[activeStateIndex].id);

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

                        this.paddleText.AppendLine($"Paddle 1: {currentCtrlState.IsButtonDown(ControllerButton.Paddle1)}");
                        this.paddleText.AppendLine($"Paddle 2: {currentCtrlState.IsButtonDown(ControllerButton.Paddle2)}");
                        this.paddleText.AppendLine($"Paddle 3: {currentCtrlState.IsButtonDown(ControllerButton.Paddle3)}");
                        this.paddleText.AppendLine($"Paddle 4: {currentCtrlState.IsButtonDown(ControllerButton.Paddle4)}");
                        break;
                    case ControllerTestState.Axes:
                        // Show left thumbstick info
                        var leftThumbDirection = Math.Round(currentCtrlState.GetThumbstickDirection(Thumbsticks.Left), 2);
                        var leftThumbX = Math.Round(currentCtrlState.GetThumbstickX(Thumbsticks.Left), 4);
                        var leftThumbY = Math.Round(currentCtrlState.GetThumbstickY(Thumbsticks.Left), 4);
                        var leftThumbPosition = Math.Round(currentCtrlState.GetThumbstickPosition(Thumbsticks.Left), 2);
                        this.leftThumbstickText.AppendLine(
                            $"Left Thumbstick Direction: {(leftThumbDirection == -1 ? "Center" : leftThumbDirection)}");
                        this.leftThumbstickText.AppendLine($"Left Thumbstick X: {leftThumbX}");
                        this.leftThumbstickText.AppendLine($"Left Thumbstick Y: {leftThumbY}");
                        this.leftThumbstickText.AppendLine($"Left Thumbstick Position: {leftThumbPosition}");

                        // Show right thumbstick info
                        var rightThumbDirection = Math.Round(currentCtrlState.GetThumbstickDirection(Thumbsticks.Right), 2);
                        var rightThumbX = Math.Round(currentCtrlState.GetThumbstickX(Thumbsticks.Right), 4);
                        var rightThumbY = Math.Round(currentCtrlState.GetThumbstickY(Thumbsticks.Right), 4);
                        var rightThumbPosition = Math.Round(currentCtrlState.GetThumbstickPosition(Thumbsticks.Right), 2);
                        this.rightThumbstickText.AppendLine(
                            $"Right Thumbstick Direction: {(rightThumbDirection == -1 ? "Center" : rightThumbDirection)}");
                        this.rightThumbstickText.AppendLine($"Right Thumbstick X: {rightThumbX}");
                        this.rightThumbstickText.AppendLine($"Right Thumbstick Y: {rightThumbY}");
                        this.rightThumbstickText.AppendLine($"Right Thumbstick Position: {rightThumbPosition}");

                        // Show left trigger info
                        var leftTriggerPos = Math.Round(currentCtrlState.GetTriggerPosition(Triggers.Left), 2);
                        this.triggersText.AppendLine($"Left Trigger Position: {leftTriggerPos}%");

                        // Show right trigger info
                        var rightTriggerPos = Math.Round(currentCtrlState.GetTriggerPosition(Triggers.Right), 2);
                        this.triggersText.AppendLine($"Right Trigger Position: {rightTriggerPos}%");
                        break;
                    case ControllerTestState.Rumble:
                        // Show rumble info
                        var hasRumble = this.gameController.HasRumble(currentCtrlState.InstanceId);
                        this.rumbleStateText.AppendLine(
                            $"Controller Has Rumble: {(hasRumble ? "Yes" : "No")}");

                        if (hasRumble)
                        {
                            this.rumbleStateText.AppendLine($"Rumble Type: {this.rumbleType}");
                            this.rumbleStateText.AppendLine($"Heavy Rumble Intensity: {currentCtrlState.HeavyRumbleIntensity}%");
                            this.rumbleStateText.AppendLine($"Light Rumble Intensity: {currentCtrlState.LightRumbleIntensity}%");
                        }

                        this.lblRumbleState.Enabled = hasRumble;
                        break;
                }

                // Stop the rumble when moving to other testing states besides rumble
                if (this.currentTestState != ControllerTestState.Rumble)
                {
                    this.gameController.StopAllRumble();
                    // Single empty line to separate buttons pressed and the rest of the stick and trigger info
                    this.faceButtonText.AppendLine();
                    this.faceButtonText.AppendLine();
                    this.faceButtonText.AppendLine();
                }
            }
        }

        const int leftOffset = 100;
        var widthQuarter = WindowSize.Width / 4;
        var heightQuarter = WindowSize.Height / 4;
        var widthEighth = WindowSize.Width / 8;
        var heightEighth = WindowSize.Height / 8;

        // TODO: Update based on the current testing

        this.lblInstructions.Position = new Vector2(WindowCenter.X - this.lblInstructions.HalfWidth, 25);
        this.lblInstructions.Update();

        this.lblControllers.Text = this.controllersText.ToString();
        this.lblControllers.Position = new Vector2((WindowSize.Width / 2f) - (this.lblControllers.Width / 2f), this.lblInstructions.Bottom + 50);
        this.lblControllers.Update();

        switch (this.currentTestState)
        {
            case ControllerTestState.Buttons:
                this.lblInstructions.Text = string.Join('\n', this.btnAndAxesInstructions);

                // Left side of the window
                this.lblFaceButton.Text = this.faceButtonText.ToString();
                this.lblFaceButton.Position = new Vector2(leftOffset, heightQuarter - this.lblFaceButton.HalfHeight);
                this.lblFaceButton.Update();

                this.lblDPad.Text = this.dPadText.ToString();
                this.lblDPad.Position = new Vector2(WindowSize.Width - (leftOffset * 6), (heightQuarter * 2) - this.lblPaddle.HalfHeight);
                this.lblDPad.Update();

                this.lblBumpersAndSticks.Text = this.bumpersAndSticksText.ToString();
                this.lblBumpersAndSticks.Position =
                    new Vector2(WindowSize.Width - (leftOffset * 6), (heightQuarter * 3) - this.lblMisc.HalfHeight);
                this.lblBumpersAndSticks.Update();

                this.lblMisc.Text = this.miscText.ToString();
                this.lblMisc.Position = new Vector2(leftOffset, (heightQuarter * 3) - this.lblBumpersAndSticks.HalfHeight);
                this.lblMisc.Update();

                // Right side of the window
                this.lblPaddle.Text = this.paddleText.ToString();
                this.lblPaddle.Position = new Vector2(leftOffset, (heightQuarter * 2) - this.lblDPad.HalfHeight);
                this.lblPaddle.Update();
                break;
            case ControllerTestState.Axes:
                this.lblInstructions.Text = string.Join('\n', this.btnAndAxesInstructions);

                // Left Thumbstick
                this.lblLeftThumbStick.Text = this.leftThumbstickText.ToString();
                this.lblLeftThumbStick.Position = new Vector2(widthEighth * 3, heightEighth * 3);
                this.lblLeftThumbStick.Update();

                // Right Thumbstick
                this.lblRightThumbStick.Text = this.rightThumbstickText.ToString();
                this.lblRightThumbStick.Position = new Vector2(this.lblLeftThumbStick.Position.X, this.lblLeftThumbStick.Bottom + 25);
                this.lblRightThumbStick.Update();

                // Triggers
                this.lblTriggers.Text = this.triggersText.ToString();
                this.lblTriggers.Position = new Vector2(this.lblLeftThumbStick.Position.X, this.lblRightThumbStick.Bottom + 25);
                this.lblTriggers.Update();
                break;
            case ControllerTestState.Rumble:
                string[] instructions =
                [
                    .. this.btnAndAxesInstructions,
                    "Press 'space' to change rumble type",
                    "Press 'up' to increase rumble intensity.",
                    "Press 'down' to decrease rumble intensity."
                ];

                this.lblInstructions.Text = string.Join('\n', instructions);
                this.lblRumbleState.Text = this.rumbleStateText.ToString();
                this.lblRumbleState.Position = new Vector2((WindowSize.Width / 2f) - (this.lblRumbleState.Width / 2f), WindowSize.Height / 2f);
                this.lblRumbleState.Update();
                break;
        }

        // this.prevCtrlState = currentGameCtrlState;

        base.Update(frameTime);
    }

    /// <inheritdoc cref="IDrawable.Render"/>
    public override void Render()
    {
        this.backgroundManager.Render();

        // TODO: Render based on the current testing

        this.lblInstructions.Render();
        this.lblControllers.Render();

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
                this.lblRumbleState.Render();
                break;
        }

        base.Render();
    }

    private void ProcessKeyboardInput()
    {
        var currentKeyState = this.keyboard.GetState();

        if (currentKeyState.IsKeyUp(KeyCode.Enter) && this.prevKeyState.IsKeyDown(KeyCode.Enter))
        {
            this.gameController.Enabled = !this.gameController.Enabled;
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

        var isShiftDown = currentKeyState.AnyShiftKeysDown();

        // Move to next controller
        if (isShiftDown && currentKeyState.IsKeyUp(KeyCode.Down) && this.prevKeyState.IsKeyDown(KeyCode.Down))
        {
            if (this.ctrlIds.Length > 0)
            {
                var currentActiveIndex = Array.FindIndex(this.ctrlIds, (i) => i.active);
                var nextIndex = (currentActiveIndex + 1) % this.ctrlIds.Length;

                this.ctrlIds[currentActiveIndex].active = false;
                this.ctrlIds[nextIndex].active = true;
            }
        }

        // Move to previous controller
        if (isShiftDown && currentKeyState.IsKeyUp(KeyCode.Up) && this.prevKeyState.IsKeyDown(KeyCode.Up))
        {
            if (this.ctrlIds.Length > 0)
            {
                var currentActiveIndex = Array.FindIndex(this.ctrlIds, (i) => i.active);
                var nextActiveIndex = currentActiveIndex <= 0 ? this.ctrlIds.Length - 1 : currentActiveIndex - 1;
                this.ctrlIds[currentActiveIndex].active = false;
                this.ctrlIds[nextActiveIndex].active = true;
            }
        }

        if (this.currentTestState == ControllerTestState.Rumble)
        {
            var currentControllerState = this.gameController.GetState();

            // Increase rumble intensity
            if (currentKeyState.IsKeyUp(KeyCode.Up) && this.prevKeyState.IsKeyDown(KeyCode.Up))
            {
                var intensity = this.rumbleType == RumbleType.Light
                    ? currentControllerState.LightRumbleIntensity
                    : currentControllerState.HeavyRumbleIntensity;

                if (this.rumbleType == RumbleType.Light)
                {
                    this.gameController.RumbleLight(intensity + 10);
                }
                else
                {
                    this.gameController.RumbleHeavy(intensity + 10);
                }
            }

            // Decrease rumble intensity
            if (currentKeyState.IsKeyUp(KeyCode.Down) && this.prevKeyState.IsKeyDown(KeyCode.Down))
            {
                var intensity = this.rumbleType == RumbleType.Light
                    ? currentControllerState.LightRumbleIntensity
                    : currentControllerState.HeavyRumbleIntensity;

                if (this.rumbleType == RumbleType.Light)
                {
                    this.gameController.RumbleLight(intensity - 10);
                }
                else
                {
                    this.gameController.RumbleHeavy(intensity - 10);
                }
            }

            // Change rumble type
            if (currentKeyState.IsKeyUp(KeyCode.Space) && this.prevKeyState.IsKeyDown(KeyCode.Space))
            {
                this.rumbleType = this.rumbleType switch
                {
                    RumbleType.Light => RumbleType.Heavy,
                    RumbleType.Heavy => RumbleType.Light,
                    _ => this.rumbleType
                };
            }
        }

        this.prevKeyState = currentKeyState;
    }
}
