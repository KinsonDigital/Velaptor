// <copyright file="NativeInputFactoryTests.cs" company="KinsonDigital">
// Copyright (c) KinsonDigital. All rights reserved.
// </copyright>

// ReSharper disable ConvertToLocalFunction
namespace VelaptorTests.Factories;

using System;
using NSubstitute;
using Shouldly;
using Silk.NET.Windowing;
using Velaptor.Factories;
using Xunit;

/// <summary>
/// Tests the <see cref="NativeInputFactory"/> class.
/// </summary>
public class NativeInputFactoryTests
{
    #region Constructor Tests
    [Fact]
    public void Ctor_WithNullWindowFactoryParam_ThrowsException()
    {
        // Arrange & Act
        var act = () =>
        {
            _ = new NativeInputFactory(null);
        };

        // Assert
        var exception = Should.Throw<ArgumentNullException>(act);
        exception.Message.ShouldBe("Value cannot be null. (Parameter 'window')");
    }

    [Fact]
    public void Ctor_WithNonNullWindowFactoryParam_DoesNotThrowException()
    {
        // Arrange & Act
        var act = () =>
        {
            return _ = new NativeInputFactory(Substitute.For<IWindow>());
        };

        // Assert
        Should.NotThrow(act);
    }
    #endregion

    #region Method Tests
    [Fact]
    public void CreateInput_WhenAlreadyDisposed_ThrowsException()
    {
        // Arrange
        var sut = new NativeInputFactory(Substitute.For<IWindow>());
        sut.Dispose();

        // Act
        var act = () =>
        {
            sut.CreateInput();
        };

        // Assert
        act.ShouldThrow<ObjectDisposedException>()
            .Message.ShouldBe("Cannot access a disposed object.\nObject name: 'Velaptor.Factories.NativeInputFactory'.");
    }
    #endregion
}
