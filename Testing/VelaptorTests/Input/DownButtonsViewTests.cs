// <copyright file="DownButtonsViewTests.cs" company="KinsonDigital">
// Copyright (c) KinsonDigital. All rights reserved.
// </copyright>

namespace VelaptorTests.Input;

using System.Collections.Generic;
using Shouldly;
using Velaptor.Input;
using Xunit;

/// <summary>
/// Tests the <see cref="DownButtonsView"/> struct.
/// </summary>
public class DownButtonsViewTests
{
    /// <summary>
    /// All of the <see cref="ControllerButton"/> values in ascending bit order.  The bit index
    /// of each button is its enum value, so this is the exact order that a <see cref="DownButtonsView"/>
    /// is expected to walk the down buttons.
    /// </summary>
    private static readonly ControllerButton[] ButtonsInBitOrder =
    {
        // ReSharper disable once MultipleSpaces
        //              button                      bit index
        ControllerButton.South,                     // 0x0
        ControllerButton.East,                      // 0x1
        ControllerButton.West,                      // 0x2
        ControllerButton.North,                     // 0x3
        ControllerButton.Back,                      // 0x4
        ControllerButton.Guide,                     // 0x5
        ControllerButton.Start,                     // 0x6
        ControllerButton.LeftStick,                 // 0x7
        ControllerButton.RightStick,                // 0x8
        ControllerButton.LeftShoulder,              // 0x9
        ControllerButton.RightShoulder,             // 0xA
        ControllerButton.DPadUp,                    // 0xB
        ControllerButton.DPadDown,                  // 0xC
        ControllerButton.DPadLeft,                  // 0xD
        ControllerButton.DPadRight,                 // 0xE
        ControllerButton.Misc1,                     // 0xF
        ControllerButton.Paddle1,                   // 0x10
        ControllerButton.Paddle2,                   // 0x11
        ControllerButton.Paddle3,                   // 0x12
        ControllerButton.Paddle4,                   // 0x13
        ControllerButton.TouchPad,                  // 0x14
    };

    /// <summary>
    /// Initializes a new instance of the <see cref="DownButtonsViewTests"/> class.
    /// </summary>
    public DownButtonsViewTests()
    {
    }

    #region Member Data
    public static TheoryData<uint, int> Length_WhenInvoked_ReturnsCorrectResult_TestData() =>
        new()
        {
            //                                                                                          mask param   expected param
            { 0u,                                                                                                        0 },
            { 1u,                                                                                                        1 },
            { 1u << 20,                                                                                                  1 },
            { (1u << 0) | (1u << 1),                                                                                     2 },
            { (1u << 0) | (1u << 4) | (1u << 20),                                                                        3 },
            { (1u << 21) - 1u,                                                                                          21 },
        };

    public static TheoryData<ControllerButton> GetEnumerator_WithSingleButtonDown_YieldsCorrectButton_TestData()
    {
        var data = new TheoryData<ControllerButton>();

        foreach (var button in ButtonsInBitOrder)
        {
            data.Add(button);
        }

        return data;
    }
    #endregion

    #region Prop Tests
    [Theory]
    [MemberData(nameof(Length_WhenInvoked_ReturnsCorrectResult_TestData))]
    public void Length_WhenInvoked_ReturnsCorrectResult(uint mask, int expected)
    {
        // Arrange
        var sut = new DownButtonsView(mask);

        // Act
        var actual = sut.Length;

        // Assert
        actual.ShouldBe(expected);
    }
    #endregion

    #region Method Tests
    [Fact]
    public void GetEnumerator_WithNoButtonsDown_YieldsNothing()
    {
        // Arrange
        var sut = new DownButtonsView(0u);

        // Act
        var actual = CollectButtons(sut);

        // Assert
        actual.ShouldBeEmpty();
    }

    [Theory]
    [MemberData(nameof(GetEnumerator_WithSingleButtonDown_YieldsCorrectButton_TestData))]
    public void GetEnumerator_WithSingleButtonDown_YieldsCorrectButton(ControllerButton button)
    {
        // Arrange
        var sut = new DownButtonsView(1u << (int)button);

        // Act
        var actual = CollectButtons(sut);

        // Assert
        actual.ShouldHaveSingleItem().ShouldBe(button);
    }

    [Fact]
    public void GetEnumerator_WithMultipleButtonsDown_YieldsButtonsInBitOrder()
    {
        // Arrange
        const uint mask = (1u << (int)ControllerButton.East) |
                          (1u << (int)ControllerButton.LeftShoulder) |
                          (1u << (int)ControllerButton.TouchPad);
        var sut = new DownButtonsView(mask);

        // Act
        var actual = CollectButtons(sut);

        // Assert
        actual.ShouldNotBeEmpty();
        actual.ShouldBe([ControllerButton.East, ControllerButton.LeftShoulder, ControllerButton.TouchPad]);
    }

    [Fact]
    public void GetEnumerator_WithAllButtonsDown_YieldsAllButtonsInBitOrder()
    {
        // Arrange
        // The button enum values fill bits 0 through 20, so the lowest 21 bits being set means every button is down.
        var sut = new DownButtonsView((1u << ButtonsInBitOrder.Length) - 1u);

        // Act
        var actual = CollectButtons(sut);

        // Assert
        actual.ShouldBe(ButtonsInBitOrder);
    }

    [Fact]
    public void GetEnumerator_WhenInvokedTwice_YieldsTheSameButtonsEachTime()
    {
        // Arrange
        const uint mask = (1u << (int)ControllerButton.South) | (1u << (int)ControllerButton.North);
        var sut = new DownButtonsView(mask);
        var expected = new[] { ControllerButton.South, ControllerButton.North };

        // Act
        var firstEnumeration = CollectButtons(sut);
        var secondEnumeration = CollectButtons(sut);

        // Assert
        firstEnumeration.ShouldBe(expected);
        secondEnumeration.ShouldBe(expected);
    }

    [Fact]
    public void MoveNext_WhenAllButtonsVisited_ReturnsFalse_AndCurrentStaysOnLastButton()
    {
        // Arrange
        var sut = new DownButtonsView(1u << (int)ControllerButton.West);
        var enumerator = sut.GetEnumerator();

        // Act & Assert
        enumerator.MoveNext().ShouldBeTrue();
        enumerator.Current.ShouldBe(ControllerButton.West);

        enumerator.MoveNext().ShouldBeFalse();
        enumerator.Current.ShouldBe(ControllerButton.West);

        enumerator.MoveNext().ShouldBeFalse();
    }
    #endregion

    /// <summary>
    /// Walks the given <see cref="DownButtonsView"/> and collects every button it yields.
    /// </summary>
    /// <param name="view">The view that contains the down buttons.</param>
    /// <returns>The buttons that were yielded, in the order they were yielded.</returns>
    private static List<ControllerButton> CollectButtons(DownButtonsView view)
    {
        var buttons = new List<ControllerButton>();

        foreach (var button in view)
        {
            buttons.Add(button);
        }

        return buttons;
    }
}
