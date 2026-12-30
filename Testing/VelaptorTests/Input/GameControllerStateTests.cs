// <copyright file="GameControllerStateTests.cs" company="KinsonDigital">
// Copyright (c) KinsonDigital. All rights reserved.
// </copyright>

namespace VelaptorTests.Input;

using System;
using System.ComponentModel;
using Shouldly;
using Velaptor.Input;
using Xunit;

/// <summary>
/// Tests the <see cref="GameControllerState"/> struct.
/// </summary>
public class GameControllerStateTests
{
    #region Member Data
    public static TheoryData<ControllerButton> GetDownButtons_WhenInvoked_ReturnsCorrectResult_TestData()
    {
        return
        [
            ControllerButton.North,
            ControllerButton.East,
            ControllerButton.South,
            ControllerButton.West,
            ControllerButton.DPadDown,
            ControllerButton.DPadLeft,
            ControllerButton.DPadRight,
            ControllerButton.DPadUp,
            ControllerButton.LeftShoulder,
            ControllerButton.RightShoulder,
            ControllerButton.LeftStick,
            ControllerButton.RightStick,
            ControllerButton.Back,
            ControllerButton.Guide,
            ControllerButton.Start,
            ControllerButton.Paddle1,
            ControllerButton.Paddle2,
            ControllerButton.Paddle3,
            ControllerButton.Paddle4,
            ControllerButton.Misc1,
            ControllerButton.TouchPad,
        ];
    }
    #endregion

    #region Prop Tests
    [Fact]
    public void Name_WithDefaultValue_ReturnsEmptyString()
    {
        // Arrange & Act
        var sut = new GameControllerState();

        // Assert
        sut.Name.ShouldBeEmpty();
    }

    [Fact]
    public void InstanceId_WithDefaultValue_ReturnsCorrectResult()
    {
        // Arrange & Act
        var sut = new GameControllerState();

        // Assert
        sut.InstanceId.ShouldBe(-1);
    }
    #endregion

    #region Method Tests
    [Theory]
    [MemberData(nameof(GetDownButtons_WhenInvoked_ReturnsCorrectResult_TestData))]
    public void GetDownButtons_WhenInvoked_ReturnsCorrectResult(ControllerButton btn)
    {
        // Arrange
        var sut = new GameControllerState();
        sut.ButtonMask |= 1u << (int)btn;

        // Act
        var actual = sut.GetDownButtons();

        // Assert
        actual.Length.ShouldBe(1);
        foreach (var downBtn in actual)
        {
            downBtn.ShouldBe(btn);
        }
    }

    [Fact]
    public void IsButtonDown_WhenInvoked_ReturnsCorrectResult()
    {
        // Arrange
        var sut = new GameControllerState();
        sut.ButtonMask |= 1u << (int)ControllerButton.Start;

        // Act
        var downState = sut.IsButtonDown(ControllerButton.Start);
        sut.ButtonMask &= 1u << ~(int)ControllerButton.Start;
        var upState = sut.IsButtonDown(ControllerButton.Start);

        // Assert
        downState.ShouldBeTrue();
        upState.ShouldBeFalse();
    }

    [Fact]
    public void IsButtonUp_WhenInvoked_ReturnsCorrectResult()
    {
        // Arrange
        var sut = new GameControllerState();
        sut.ButtonMask &= 1u << ~(int)ControllerButton.LeftShoulder;

        // Act
        var upState = sut.IsButtonUp(ControllerButton.LeftShoulder);
        sut.ButtonMask |= 1u << (int)ControllerButton.LeftShoulder;
        var downState = sut.IsButtonUp(ControllerButton.LeftShoulder);

        // Assert
        downState.ShouldBeFalse();
        upState.ShouldBeTrue();
    }

    [Fact]
    public void SetButton_WhenSettingButtonAsReleased_SetsButtonAsReleased()
    {
        // Arrange
        var sut = new GameControllerState();
        sut.ButtonMask |= 1u << (int)ControllerButton.North;

        // Act
        sut.SetButton(ControllerButton.North, false);

        // Assert
        sut.ButtonMask.ShouldBe(0u);
    }

    [Fact]
    public void SetButton_WhenSettingButtonAsPressed_SetsButtonAsPressed()
    {
        // Arrange
        var sut = new GameControllerState();

        // Act
        sut.SetButton(ControllerButton.East, true);

        // Assert
        sut.ButtonMask.ShouldBe(2u);
    }

    [Fact]
    public void GetThumbStickDirection_WithInvalidParam_ThrowsException()
    {
        // Arrange
        var expectedMsg = $"The value of argument 'thumbstick' (2147483647) is invalid for Enum type '{nameof(ThumbSticks)}'. (Parameter 'thumbstick')";
        var sut = new GameControllerState();

        // Act
        var act = () =>
        {
            sut.GetThumbStickDirection((ThumbSticks)int.MaxValue);
        };

        // Assert
        act.ShouldThrow<InvalidEnumArgumentException>()
            .Message.ShouldBe(expectedMsg);
    }

    [Theory]
    [InlineData(ThumbSticks.Left)]
    [InlineData(ThumbSticks.Right)]
    public void GetThumbStickDirection_WhenSticksAreInDeadZone_ReturnsCorrectResult(ThumbSticks thumbStick)
    {
        // Arrange
        var sut = new GameControllerState();
        sut.LeftGameCtrlThumbStick = new GameCtrlThumbStickState
        {
            X = 0.0011f,
            Y = 0.0012f,
        };

        sut.RightGameCtrlThumbStick = new GameCtrlThumbStickState
        {
            X = 0.0013f,
            Y = 0.0014f,
        };

        // Act
        var actual = sut.GetThumbStickDirection(thumbStick);

        // Assert
        actual.ShouldBe(-1);
    }

    [Theory]
    [InlineData(ThumbSticks.Left, 0.5711f, -1.0f, 240.26932f)] // Positive area of the stick with Y
    [InlineData(ThumbSticks.Right, -0.6307f, 1.0f, 57.760376f)] // Positive area of the stick with X
    [InlineData(ThumbSticks.Left, -0.3603f, -1f, 289.8141f)] // Negative area of the stick with X and Y
    public void GetThumbStickDirection_WhenSticksAreNotInDeadZone_ReturnsCorrectResult(
        ThumbSticks thumbStick,
        float x,
        float y,
        float expected)
    {
        // Arrange
        var sut = new GameControllerState();
        sut.LeftGameCtrlThumbStick = new GameCtrlThumbStickState
        {
            X = x,
            Y = y,
            Direction = MathF.Atan2(x, y),
        };

        sut.RightGameCtrlThumbStick = new GameCtrlThumbStickState
        {
            X = x,
            Y = y,
            Direction = MathF.Atan2(x, y),
        };

        // Act
        var actual = sut.GetThumbStickDirection(thumbStick);

        // Assert
        actual.ShouldBe(expected, 0.001f);
    }

    [Theory]
    [InlineData(Triggers.Left, true, 0.26f, 1f, 26f)]
    [InlineData(Triggers.Right, true, 1f, 0.73f, 73f)]
    [InlineData(Triggers.Left, false, 0.19f, 0.08f, 0f)]
    [InlineData(Triggers.Right, false, 0.54f, 0.91f, 0f)]
    public void GetTriggerPosition_WhenInvoked_ReturnsCorrectResult(
        Triggers trigger,
        bool enabled,
        float leftTriggerPos,
        float rightTriggerPos,
        float expected)
    {
        // Arrange
        var sut = new GameControllerState();
        sut.Enabled = enabled;
        sut.LeftGameCtrlTrigger = new GameCtrlTriggerState
        {
            Position = leftTriggerPos,
        };

        sut.RightGameCtrlTrigger = new GameCtrlTriggerState
        {
            Position = rightTriggerPos,
        };

        // Act
        var actual = sut.GetTriggerPosition(trigger);

        // Assert
        actual.ShouldBe(expected, 0.001f);
    }

    [Theory]
    [InlineData(Triggers.Left, true, (short)14781, (short)1, 14781f)]
    [InlineData(Triggers.Right, true, (short)1, (short)10287, 10287f)]
    [InlineData(Triggers.Left, false, (short)31111, (short)1, 0f)]
    [InlineData(Triggers.Right, false, (short)1, (short)32432, 0f)]
    public void GetRawTriggerPosition_WhenInvoked_ReturnsCorrectResult(
        Triggers trigger,
        bool enabled,
        short leftTriggerPos,
        short rightTriggerPos,
        float expected)
    {
        // Arrange
        var sut = new GameControllerState();
        sut.Enabled = enabled;
        sut.LeftGameCtrlTrigger = new GameCtrlTriggerState
        {
            PositionRaw = leftTriggerPos,
        };

        sut.RightGameCtrlTrigger = new GameCtrlTriggerState
        {
            PositionRaw = rightTriggerPos,
        };

        // Act
        var actual = sut.GetRawTriggerPosition(trigger);

        // Assert
        actual.ShouldBe(expected);
    }

    [Fact]
    public void GetThumbStickX_WithInvalidParam_ThrowsException()
    {
        // Arrange
        const string expectedMsg = "The value of argument 'thumbstick' (2147483647) is " +
            "invalid for Enum type 'ThumbSticks'. (Parameter 'thumbstick')";
        var sut = new GameControllerState();

        // Act
        Action act = () => sut.GetThumbStickX((ThumbSticks)int.MaxValue);

        // Assert
        act.ShouldThrow<InvalidEnumArgumentException>()
            .Message.ShouldBe(expectedMsg);
    }

    [Theory]
    [InlineData(ThumbSticks.Left, true, 11, 22, 11)]
    [InlineData(ThumbSticks.Right, true, 33, 44, 44)]
    [InlineData(ThumbSticks.Left, false, 123, 456, 0)]
    [InlineData(ThumbSticks.Right, false, 789, 987, 0)]
    public void GetThumbStickX_WhenInvoked_ReturnsCorrectResult(
        ThumbSticks stick,
        bool enabled,
        float leftStickX,
        float rightStickX,
        float expected)
    {
        // Arrange
        var sut = new GameControllerState();
        sut.Enabled = enabled;
        sut.LeftGameCtrlThumbStick = new GameCtrlThumbStickState
        {
            X = leftStickX,
        };

        sut.RightGameCtrlThumbStick = new GameCtrlThumbStickState
        {
            X = rightStickX,
        };

        // Act
        var actual = sut.GetThumbStickX(stick);

        // Assert
        actual.ShouldBe(expected);
    }

    [Fact]
    public void GetRawThumbStickX_WithInvalidParam_ThrowsException()
    {
        // Arrange
        const string expectedMsg = "The value of argument 'thumbstick' (2147483647) is " +
            "invalid for Enum type 'ThumbSticks'. (Parameter 'thumbstick')";
        var sut = new GameControllerState();

        // Act
        Action act = () => sut.GetRawThumbStickX((ThumbSticks)int.MaxValue);

        // Assert
        act.ShouldThrow<InvalidEnumArgumentException>()
            .Message.ShouldBe(expectedMsg);
    }

    [Theory]
    [InlineData(ThumbSticks.Left, true, 12345, 1, 12345)]
    [InlineData(ThumbSticks.Right, true, 1, 32543, 32543)]
    [InlineData(ThumbSticks.Left, false, 452, 254, 0)]
    [InlineData(ThumbSticks.Right, false, 741, 147, 0)]
    public void GetRawThumbStickX_WhenInvoked_ReturnsCorrectResult(
        ThumbSticks stick,
        bool enabled,
        short leftStickX,
        short rightStickX,
        float expected)
    {
        // Arrange
        var sut = new GameControllerState();
        sut.Enabled = enabled;
        sut.LeftGameCtrlThumbStick = new GameCtrlThumbStickState
        {
            XRaw = leftStickX,
        };

        sut.RightGameCtrlThumbStick = new GameCtrlThumbStickState
        {
            XRaw = rightStickX,
        };

        // Act
        var actual = sut.GetRawThumbStickX(stick);

        // Assert
        actual.ShouldBe(expected);
    }

    [Fact]
    public void GetThumbStickY_WithInvalidParam_ThrowsException()
    {
        // Arrange
        const string expectedMsg = "The value of argument 'thumbstick' (2147483647) is " +
            "invalid for Enum type 'ThumbSticks'. (Parameter 'thumbstick')";
        var sut = new GameControllerState();

        // Act
        Action act = () => sut.GetThumbStickY((ThumbSticks)int.MaxValue);

        // Assert
        act.ShouldThrow<InvalidEnumArgumentException>()
            .Message.ShouldBe(expectedMsg);
    }

    [Theory]
    [InlineData(ThumbSticks.Left, true, 11, 22, 11)]
    [InlineData(ThumbSticks.Right, true, 33, 44, 44)]
    [InlineData(ThumbSticks.Left, false, 123, 456, 0)]
    [InlineData(ThumbSticks.Right, false, 789, 987, 0)]
    public void GetThumbStickY_WhenInvoked_ReturnsCorrectResult(
        ThumbSticks stick,
        bool enabled,
        float leftStickY,
        float rightStickY,
        float expected)
    {
        // Arrange
        var sut = new GameControllerState();
        sut.Enabled = enabled;
        sut.LeftGameCtrlThumbStick = new GameCtrlThumbStickState
        {
            Y = leftStickY,
        };

        sut.RightGameCtrlThumbStick = new GameCtrlThumbStickState
        {
            Y = rightStickY,
        };

        // Act
        var actual = sut.GetThumbStickY(stick);

        // Assert
        actual.ShouldBe(expected);
    }

    [Fact]
    public void GetRawThumbStickY_WithInvalidParam_ThrowsException()
    {
        // Arrange
        const string expectedMsg = "The value of argument 'thumbstick' (2147483647) is " +
            "invalid for Enum type 'ThumbSticks'. (Parameter 'thumbstick')";
        var sut = new GameControllerState();

        // Act
        Action act = () => sut.GetRawThumbStickY((ThumbSticks)int.MaxValue);

        // Assert
        act.ShouldThrow<InvalidEnumArgumentException>()
            .Message.ShouldBe(expectedMsg);
    }

    [Theory]
    [InlineData(ThumbSticks.Left, true, 12345, 1, 12345)]
    [InlineData(ThumbSticks.Right, true, 1, 32543, 32543)]
    [InlineData(ThumbSticks.Left, false, 452, 254, 0)]
    [InlineData(ThumbSticks.Right, false, 741, 147, 0)]
    public void GetRawThumbStickY_WhenInvoked_ReturnsCorrectResult(
        ThumbSticks stick,
        bool enabled,
        short leftStickY,
        short rightStickY,
        float expected)
    {
        // Arrange
        var sut = new GameControllerState();
        sut.Enabled = enabled;
        sut.LeftGameCtrlThumbStick = new GameCtrlThumbStickState
        {
            YRaw = leftStickY,
        };

        sut.RightGameCtrlThumbStick = new GameCtrlThumbStickState
        {
            YRaw = rightStickY,
        };

        // Act
        var actual = sut.GetRawThumbStickY(stick);

        // Assert
        actual.ShouldBe(expected);
    }

    [Fact]
    public void GetThumbStickPosition_WithInvalidParam_ThrowsException()
    {
        // Arrange
        const string expectedMsg = "The value of argument 'thumbstick' (2147483647) is " +
            "invalid for Enum type 'ThumbSticks'. (Parameter 'thumbstick')";
        var sut = new GameControllerState();

        // Act
        Action act = () => sut.GetThumbStickPosition((ThumbSticks)int.MaxValue);

        // Assert
        act.ShouldThrow<InvalidEnumArgumentException>()
            .Message.ShouldBe(expectedMsg);
    }

    [Theory]
    [InlineData(ThumbSticks.Left, true, 11f, 1f, 11)]
    [InlineData(ThumbSticks.Right, true, 1f, 22f, 22f)]
    [InlineData(ThumbSticks.Left, false, 452f, 254f, 0f)]
    [InlineData(ThumbSticks.Right, false, 741f, 147f, 0f)]
    public void GetThumbStickPosition_WhenInvoked_ReturnsCorrectResult(
        ThumbSticks stick,
        bool enabled,
        short leftPos,
        short rightPos,
        float expected)
    {
        // Arrange
        var sut = new GameControllerState();
        sut.Enabled = enabled;
        sut.LeftGameCtrlThumbStick = new GameCtrlThumbStickState
        {
            Position = leftPos,
        };

        sut.RightGameCtrlThumbStick = new GameCtrlThumbStickState
        {
            Position = rightPos,
        };

        // Act
        var actual = sut.GetThumbStickPosition(stick);

        // Assert
        actual.ShouldBe(expected);
    }
    #endregion
}
