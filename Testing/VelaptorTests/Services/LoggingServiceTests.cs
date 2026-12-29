// <copyright file="LoggingServiceTests.cs" company="KinsonDigital">
// Copyright (c) KinsonDigital. All rights reserved.
// </copyright>

namespace VelaptorTests.Services;

using System;
using System.IO.Abstractions;
using NSubstitute;
using Serilog;
using Shouldly;
using Velaptor;
using Velaptor.Services;
using Xunit;

/// <summary>
/// Tests the <see cref="LoggingService"/> class.
/// </summary>
public class LoggingServiceTests
{
    private readonly IAppSettingsService mockAppSettingsService;
    private readonly IConsoleLoggerService mockConsoleLoggerService;
    private readonly IFileLoggerService mockFileLoggerService;
    private readonly IEventLoggerService mockEventLoggerService;
    private readonly IPath mockPath;
    private readonly ILogger mockConsoleLogger;
    private readonly ILogger mockFileLogger;
    private readonly IDebugService mockDebugService;

    /// <summary>
    /// Initializes a new instance of the <see cref="LoggingServiceTests"/> class.
    /// </summary>
    public LoggingServiceTests()
    {
        this.mockAppSettingsService = Substitute.For<IAppSettingsService>();

        this.mockConsoleLogger = Substitute.For<ILogger>();

        this.mockConsoleLoggerService = Substitute.For<IConsoleLoggerService>();
        this.mockConsoleLoggerService.Logger.Returns(this.mockConsoleLogger);

        this.mockFileLogger = Substitute.For<ILogger>();

        this.mockFileLoggerService = Substitute.For<IFileLoggerService>();
        this.mockFileLoggerService.Logger.Returns(this.mockFileLogger);

        this.mockEventLoggerService = Substitute.For<IEventLoggerService>();
        this.mockPath = Substitute.For<IPath>();

        this.mockDebugService = Substitute.For<IDebugService>();
    }

    #region Constructor Tests
    [Fact]
    public void Ctor_WithNullAppSettingsServiceParam_ThrowsException()
    {
        // Arrange & Act
        var act = () =>
        {
            _ = new LoggingService(
                null,
                this.mockConsoleLoggerService,
                this.mockFileLoggerService,
                this.mockEventLoggerService,
                this.mockPath,
                this.mockDebugService);
        };

        // Assert
        var exception = act.ShouldThrow<ArgumentNullException>();
        exception.Message.ShouldBe("Value cannot be null. (Parameter 'appSettingsService')");
    }

    [Fact]
    public void Ctor_WithNullConsoleLoggerServiceParam_ThrowsException()
    {
        // Arrange & Act
        var act = () =>
        {
            _ = new LoggingService(
                this.mockAppSettingsService,
                null,
                this.mockFileLoggerService,
                this.mockEventLoggerService,
                this.mockPath,
                this.mockDebugService);
        };

        // Assert
        var exception = act.ShouldThrow<ArgumentNullException>();
        exception.Message.ShouldBe("Value cannot be null. (Parameter 'consoleLoggerService')");
    }

    [Fact]
    public void Ctor_WithNullFileLoggerServiceParam_ThrowsException()
    {
        // Arrange & Act
        var act = () =>
        {
            _ = new LoggingService(
                this.mockAppSettingsService,
                this.mockConsoleLoggerService,
                null,
                this.mockEventLoggerService,
                this.mockPath,
                this.mockDebugService);
        };

        // Assert
        var exception = act.ShouldThrow<ArgumentNullException>();
        exception.Message.ShouldBe("Value cannot be null. (Parameter 'fileLoggerService')");
    }

    [Fact]
    public void Ctor_WithNullEventLoggerServiceParam_ThrowsException()
    {
        // Arrange & Act
        var act = () =>
        {
            _ = new LoggingService(
                this.mockAppSettingsService,
                this.mockConsoleLoggerService,
                this.mockFileLoggerService,
                null,
                this.mockPath,
                this.mockDebugService);
        };

        // Assert
        var exception = act.ShouldThrow<ArgumentNullException>();
        exception.Message.ShouldBe("Value cannot be null. (Parameter 'eventLoggerService')");
    }

    [Fact]
    public void Ctor_WithNullPathParam_ThrowsException()
    {
        // Arrange & Act
        var act = () =>
        {
            _ = new LoggingService(
                this.mockAppSettingsService,
                this.mockConsoleLoggerService,
                this.mockFileLoggerService,
                this.mockEventLoggerService,
                null,
                this.mockDebugService);
        };

        // Assert
        var exception = act.ShouldThrow<ArgumentNullException>();
        exception.Message.ShouldBe("Value cannot be null. (Parameter 'path')");
    }

    [Fact]
    public void Ctor_WithNullDebugServiceParam_ThrowsException()
    {
        // Arrange & Act
        var act = () =>
        {
            _ = new LoggingService(
                this.mockAppSettingsService,
                this.mockConsoleLoggerService,
                this.mockFileLoggerService,
                this.mockEventLoggerService,
                this.mockPath,
                null);
        };

        // Assert
        var exception = act.ShouldThrow<ArgumentNullException>();
        exception.Message.ShouldBe("Value cannot be null. (Parameter 'debugService')");
    }
    #endregion

    #region Method Tests
    [Fact]
    public void Info_WithAllLoggingDisabledButConsoleAndFileLoggingEnabled_DoesNotLogAnything()
    {
        // Arrange
        var appSettings = new AppSettings
        {
            LoggingEnabled = false,
            ConsoleLoggingEnabled = true,
            FileLoggingEnabled = true,
        };

        this.mockAppSettingsService.Settings.Returns(appSettings);

        var sut = CreateSystemUnderTest();

        // Act
        sut.Info(string.Empty);

        // Assert
        VerifyConsoleLogs(0);
        VerifyFileLogs(0);
    }

    [Fact]
    public void Info_WithOnlyConsoleLoggingEnabled_LogsToConsole()
    {
        // Arrange
        var appSettings = new AppSettings
        {
            LoggingEnabled = true,
            ConsoleLoggingEnabled = true,
            FileLoggingEnabled = false,
        };

        this.mockAppSettingsService.Settings.Returns(appSettings);

        var sut = CreateSystemUnderTest();

        // Act
        sut.Info("test-info-msg");

        // Assert
        this.mockConsoleLogger.Received(1).Information("test-info-msg");
        this.mockConsoleLogger.DidNotReceive().Warning(Arg.Any<string>());
        this.mockConsoleLogger.DidNotReceive().Error(Arg.Any<string>());
        this.mockConsoleLogger.DidNotReceive().Fatal(Arg.Any<string>());
        VerifyFileLogs(0);
    }

    [Fact]
    public void Info_WithOnlyFileLoggingEnabled_LogsToConsole()
    {
        // Arrange
        var appSettings = new AppSettings
        {
            LoggingEnabled = true,
            ConsoleLoggingEnabled = false,
            FileLoggingEnabled = true,
        };

        this.mockAppSettingsService.Settings.Returns(appSettings);

        var sut = CreateSystemUnderTest();

        // Act
        sut.Info("test-info-msg");

        // Assert
        this.mockFileLogger.Received(1).Information("test-info-msg");
        this.mockFileLogger.DidNotReceive().Warning(Arg.Any<string>());
        this.mockFileLogger.DidNotReceive().Error(Arg.Any<string>());
        this.mockFileLogger.DidNotReceive().Fatal(Arg.Any<string>());
        VerifyConsoleLogs(0);
    }

    [Fact]
    public void Info_WithFileAndConsoleLoggingEnabled_LogsBothToConsoleAndFile()
    {
        // Arrange
        var appSettings = new AppSettings
        {
            LoggingEnabled = true,
            ConsoleLoggingEnabled = true,
            FileLoggingEnabled = true,
        };

        this.mockAppSettingsService.Settings.Returns(appSettings);

        var sut = CreateSystemUnderTest();

        // Act
        sut.Info("test-info-msg");

        // Assert
        this.mockConsoleLogger.Received(1).Information("test-info-msg");
        this.mockConsoleLogger.DidNotReceive().Warning(Arg.Any<string>());
        this.mockConsoleLogger.DidNotReceive().Error(Arg.Any<string>());
        this.mockConsoleLogger.DidNotReceive().Fatal(Arg.Any<string>());
        this.mockFileLogger.Received(1).Information("test-info-msg");
        this.mockFileLogger.DidNotReceive().Warning(Arg.Any<string>());
        this.mockFileLogger.DidNotReceive().Error(Arg.Any<string>());
        this.mockFileLogger.DidNotReceive().Fatal(Arg.Any<string>());
    }

    [Fact]
    public void Warning_WithAllLoggingDisabledButConsoleAndFileLoggingEnabled_DoesNotLogAnything()
    {
        // Arrange
        var appSettings = new AppSettings
        {
            LoggingEnabled = false,
            ConsoleLoggingEnabled = true,
            FileLoggingEnabled = true,
        };

        this.mockAppSettingsService.Settings.Returns(appSettings);

        var sut = CreateSystemUnderTest();

        // Act
        sut.Warning(string.Empty);

        // Assert
        VerifyConsoleLogs(0);
        VerifyFileLogs(0);
    }

    [Fact]
    public void Warning_WithOnlyConsoleLoggingEnabled_LogsToConsole()
    {
        // Arrange
        var appSettings = new AppSettings
        {
            LoggingEnabled = true,
            ConsoleLoggingEnabled = true,
            FileLoggingEnabled = false,
        };

        this.mockAppSettingsService.Settings.Returns(appSettings);

        var sut = CreateSystemUnderTest();

        // Act
        sut.Warning("test-info-msg");

        // Assert
        this.mockConsoleLogger.DidNotReceive().Information(Arg.Any<string>());
        this.mockConsoleLogger.Received(1).Warning("test-info-msg");
        this.mockConsoleLogger.DidNotReceive().Error(Arg.Any<string>());
        this.mockConsoleLogger.DidNotReceive().Fatal(Arg.Any<string>());
        VerifyFileLogs(0);
    }

    [Fact]
    public void Warning_WithOnlyFileLoggingEnabled_LogsToConsole()
    {
        // Arrange
        var appSettings = new AppSettings
        {
            LoggingEnabled = true,
            ConsoleLoggingEnabled = false,
            FileLoggingEnabled = true,
        };

        this.mockAppSettingsService.Settings.Returns(appSettings);

        var sut = CreateSystemUnderTest();

        // Act
        sut.Warning("test-info-msg");

        // Assert
        this.mockFileLogger.DidNotReceive().Information(Arg.Any<string>());
        this.mockFileLogger.Received(1).Warning("test-info-msg");
        this.mockFileLogger.DidNotReceive().Error(Arg.Any<string>());
        this.mockFileLogger.DidNotReceive().Fatal(Arg.Any<string>());
        VerifyConsoleLogs(0);
    }

    [Fact]
    public void Warning_WithFileAndConsoleLoggingEnabled_LogsBothToConsoleAndFile()
    {
        // Arrange
        var appSettings = new AppSettings
        {
            LoggingEnabled = true,
            ConsoleLoggingEnabled = true,
            FileLoggingEnabled = true,
        };

        this.mockAppSettingsService.Settings.Returns(appSettings);

        var sut = CreateSystemUnderTest();

        // Act
        sut.Warning("test-info-msg");

        // Assert
        this.mockConsoleLogger.Received(1).Warning("test-info-msg");
        this.mockConsoleLogger.DidNotReceive().Information(Arg.Any<string>());
        this.mockConsoleLogger.DidNotReceive().Error(Arg.Any<string>());
        this.mockConsoleLogger.DidNotReceive().Fatal(Arg.Any<string>());
        this.mockFileLogger.DidNotReceive().Information(Arg.Any<string>());
        this.mockFileLogger.Received(1).Warning("test-info-msg");
        this.mockFileLogger.DidNotReceive().Error(Arg.Any<string>());
        this.mockFileLogger.DidNotReceive().Fatal(Arg.Any<string>());
    }

    [Fact]
    public void Error_WithAllLoggingDisabledButConsoleAndFileLoggingEnabled_DoesNotLogAnything()
    {
        // Arrange
        var appSettings = new AppSettings
        {
            LoggingEnabled = false,
            ConsoleLoggingEnabled = true,
            FileLoggingEnabled = true,
        };

        this.mockAppSettingsService.Settings.Returns(appSettings);

        var sut = CreateSystemUnderTest();

        // Act
        sut.Error(string.Empty);

        // Assert
        VerifyConsoleLogs(0);
        VerifyFileLogs(0);
    }

    [Fact]
    public void Error_WithOnlyConsoleLoggingEnabled_LogsToConsole()
    {
        // Arrange
        var appSettings = new AppSettings
        {
            LoggingEnabled = true,
            ConsoleLoggingEnabled = true,
            FileLoggingEnabled = false,
        };

        this.mockAppSettingsService.Settings.Returns(appSettings);

        var sut = CreateSystemUnderTest();

        // Act
        sut.Error("test-info-msg");

        // Assert
        this.mockConsoleLogger.DidNotReceive().Information(Arg.Any<string>());
        this.mockConsoleLogger.DidNotReceive().Warning(Arg.Any<string>());
        this.mockConsoleLogger.Received(1).Error("test-info-msg");
        this.mockConsoleLogger.DidNotReceive().Fatal(Arg.Any<string>());
        VerifyFileLogs(0);
    }

    [Fact]
    public void Error_WithOnlyFileLoggingEnabled_LogsToConsole()
    {
        // Arrange
        var appSettings = new AppSettings
        {
            LoggingEnabled = true,
            ConsoleLoggingEnabled = false,
            FileLoggingEnabled = true,
        };

        this.mockAppSettingsService.Settings.Returns(appSettings);

        var sut = CreateSystemUnderTest();

        // Act
        sut.Error("test-info-msg");

        // Assert
        this.mockFileLogger.DidNotReceive().Information(Arg.Any<string>());
        this.mockFileLogger.DidNotReceive().Warning(Arg.Any<string>());
        this.mockFileLogger.Received(1).Error("test-info-msg");
        this.mockFileLogger.DidNotReceive().Fatal(Arg.Any<string>());
        VerifyConsoleLogs(0);
    }

    [Fact]
    public void Error_WithMsgParamAndFileAndConsoleLoggingEnabled_LogsBothToConsoleAndFile()
    {
        // Arrange
        var appSettings = new AppSettings
        {
            LoggingEnabled = true,
            ConsoleLoggingEnabled = true,
            FileLoggingEnabled = true,
        };

        this.mockAppSettingsService.Settings.Returns(appSettings);

        var sut = CreateSystemUnderTest();

        // Act
        sut.Error("test-info-msg");

        // Assert
        this.mockConsoleLogger.DidNotReceive().Information(Arg.Any<string>());
        this.mockConsoleLogger.DidNotReceive().Warning(Arg.Any<string>());
        this.mockConsoleLogger.Received(1).Error("test-info-msg");
        this.mockConsoleLogger.DidNotReceive().Fatal(Arg.Any<string>());
        this.mockFileLogger.DidNotReceive().Information(Arg.Any<string>());
        this.mockFileLogger.DidNotReceive().Warning(Arg.Any<string>());
        this.mockFileLogger.Received(1).Error("test-info-msg");
        this.mockFileLogger.DidNotReceive().Fatal(Arg.Any<string>());
    }

    [Fact]
    public void Error_WithExceptionParamAndFileAndConsoleLoggingEnabled_LogsError()
    {
        // Arrange
        var appSettings = new AppSettings
        {
            LoggingEnabled = true,
            ConsoleLoggingEnabled = true,
            FileLoggingEnabled = true,
        };

        var exception = new Exception("test-exception");

        this.mockAppSettingsService.Settings.Returns(appSettings);
        this.mockConsoleLogger.When(x => x.Error(Arg.Any<string>()))
            .Do(callInfo =>
            {
                var errorMsg = callInfo.Arg<string>();

                // NOTE: The line number could change if we change the code in this test file.
                // Due to this, only assert the text around the line number.
                errorMsg.ShouldStartWith("LoggingServiceTests.cs#");
                errorMsg.ShouldEndWith(" - test-exception");
            });
        this.mockPath.GetFileName(Arg.Any<string>()).Returns($"{nameof(LoggingServiceTests)}.cs");

        var sut = CreateSystemUnderTest();

        // Act
        try
        {
            // Throw an exception so we can get a stack trace.
            throw exception;
        }
        catch (Exception e)
        {
            sut.Error(e);
        }

        // Assert
        this.mockConsoleLogger.Received(1).Error(Arg.Any<string>());
        this.mockFileLogger.Received(1).Error(Arg.Any<string>());
        this.mockConsoleLogger.DidNotReceive().Information(Arg.Any<string>());
        this.mockConsoleLogger.DidNotReceive().Warning(Arg.Any<string>());
        this.mockConsoleLogger.DidNotReceive().Fatal(Arg.Any<string>());
        this.mockFileLogger.DidNotReceive().Information(Arg.Any<string>());
        this.mockFileLogger.DidNotReceive().Warning(Arg.Any<string>());
        this.mockFileLogger.DidNotReceive().Fatal(Arg.Any<string>());
    }

    [Fact]
    public void Event_WhenInvoked_LogsEvent()
    {
        // Arrange
        var sut = CreateSystemUnderTest();

        // Act
        sut.Event("test-event", "test msg");

        // Assert
        this.mockEventLoggerService.Received(1).Event("test-event", "test msg");
    }

    [Fact]
    public void DebugWriteLine_WhenInvoked_WritesDebugLine()
    {
        // Arrange
        var sut = CreateSystemUnderTest();

        // Act
        sut.DebugWriteLine("test-value");

        // Assert
        this.mockDebugService.Received(1).WriteLine("test-value");
    }
    #endregion

    /// <summary>
    /// Creates a new instance of <see cref="LoggingService"/> for the purpose of testing.
    /// </summary>
    /// <returns>The instance to test.</returns>
    private LoggingService CreateSystemUnderTest()
        => new(this.mockAppSettingsService,
            this.mockConsoleLoggerService,
            this.mockFileLoggerService,
            this.mockEventLoggerService,
            this.mockPath,
            this.mockDebugService);

    /// <summary>
    /// Verifies that logging methods for the file logger were not invoked.
    /// </summary>
    private void VerifyFileLogs(int times)
    {
        this.mockFileLogger.Received(times).Information(Arg.Any<string>());
        this.mockFileLogger.Received(times).Warning(Arg.Any<string>());
        this.mockFileLogger.Received(times).Error(Arg.Any<string>());
        this.mockFileLogger.Received(times).Fatal(Arg.Any<string>());
    }

    /// <summary>
    /// Verifies that logging methods for the console logger were not invoked.
    /// </summary>
    private void VerifyConsoleLogs(int times)
    {
        this.mockConsoleLogger.Received(times).Information(Arg.Any<string>());
        this.mockConsoleLogger.Received(times).Warning(Arg.Any<string>());
        this.mockConsoleLogger.Received(times).Error(Arg.Any<string>());
        this.mockConsoleLogger.Received(times).Fatal(Arg.Any<string>());
    }
}
