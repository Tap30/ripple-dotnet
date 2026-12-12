using System.IO;
using Tapsi.Ripple.Adapters;
using Xunit;

namespace Tapsi.Ripple.Tests;

public class LoggerTests
{
    private static (ConsoleLoggerAdapter Logger, StringWriter Output) Create(LogLevel level)
    {
        var output = new StringWriter();

        return (new ConsoleLoggerAdapter(level, output), output);
    }

    [RefFact("logger", 1)]
    public void LogsDebugMessagesWhenLevelIsDebug()
    {
        var (logger, output) = Create(LogLevel.Debug);

        logger.Debug("test message", "data=test");

        Assert.Equal("[Ripple] test message data=test" + System.Environment.NewLine, output.ToString());
    }

    [RefFact("logger", 2)]
    public void LogsInfoMessagesWhenLevelIsInfoOrLower()
    {
        var (logger, output) = Create(LogLevel.Info);

        logger.Info("test message", "data=test");

        Assert.Equal("[Ripple] test message data=test" + System.Environment.NewLine, output.ToString());
    }

    [RefFact("logger", 3)]
    public void LogsWarnMessagesWhenLevelIsWarnOrLower()
    {
        var (logger, output) = Create(LogLevel.Warn);

        logger.Warn("test message", "data=test");

        Assert.Equal("[Ripple] test message data=test" + System.Environment.NewLine, output.ToString());
    }

    [RefFact("logger", 4)]
    public void LogsErrorMessagesWhenLevelIsErrorOrLower()
    {
        var (logger, output) = Create(LogLevel.Error);

        logger.Error("test message", "data=test");

        Assert.Equal("[Ripple] test message data=test" + System.Environment.NewLine, output.ToString());
    }

    [RefFact("logger", 5)]
    public void DoesNotLogMessagesAboveTheConfiguredLevel()
    {
        var (logger, output) = Create(LogLevel.Error);

        logger.Debug("debug message");
        logger.Info("info message");
        logger.Warn("warn message");

        Assert.Equal(string.Empty, output.ToString());
    }

    [RefFact("logger", 6)]
    public void UsesWarnLevelByDefault()
    {
        var output = new StringWriter();
        var logger = new ConsoleLoggerAdapter(writer: output);

        logger.Warn("warn message");
        logger.Info("info message");

        Assert.Equal("[Ripple] warn message" + System.Environment.NewLine, output.ToString());
    }

    [RefFact("logger", 7)]
    public void DoesNotLogAnyMessagesWhenLevelIsNone()
    {
        var (logger, output) = Create(LogLevel.None);

        logger.Debug("debug message");
        logger.Info("info message");
        logger.Warn("warn message");
        logger.Error("error message");

        Assert.Equal(string.Empty, output.ToString());
    }

    [RefFact("logger", 8)]
    public void NoOpLoggerDoesNotWriteAnything()
    {
        var logger = new NoOpLoggerAdapter();
        var originalOut = System.Console.Out;
        var originalError = System.Console.Error;
        using var output = new StringWriter();

        try
        {
            System.Console.SetOut(output);
            System.Console.SetError(output);

            logger.Debug("debug message");
            logger.Info("info message");
            logger.Warn("warn message");
            logger.Error("error message");
        }
        finally
        {
            System.Console.SetOut(originalOut);
            System.Console.SetError(originalError);
        }

        Assert.Equal(string.Empty, output.ToString());
    }

    [RefFact("kt-log-formatter", 1)]
    public void AppendsArgsToMessage()
    {
        var (logger, output) = Create(LogLevel.Debug);

        logger.Error("Network error occurred", "error=timeout");

        Assert.Equal("[Ripple] Network error occurred error=timeout" + System.Environment.NewLine, output.ToString());
    }

    [RefFact("kt-log-formatter", 2)]
    public void LeavesMessageUnchangedWhenArgsAreEmpty()
    {
        var (logger, output) = Create(LogLevel.Debug);

        logger.Error("Network error occurred");

        Assert.Equal("[Ripple] Network error occurred" + System.Environment.NewLine, output.ToString());
    }

    [Fact]
    public void WritesDebugAndInfoToStandardOutputAndWarningsToStandardError()
    {
        var originalOut = System.Console.Out;
        var originalError = System.Console.Error;
        using var standardOut = new StringWriter();
        using var standardError = new StringWriter();

        try
        {
            System.Console.SetOut(standardOut);
            System.Console.SetError(standardError);

            var logger = new ConsoleLoggerAdapter(LogLevel.Debug);

            logger.Info("to out");
            logger.Warn("to error");
        }
        finally
        {
            System.Console.SetOut(originalOut);
            System.Console.SetError(originalError);
        }

        Assert.Contains("to out", standardOut.ToString(), System.StringComparison.Ordinal);
        Assert.Contains("to error", standardError.ToString(), System.StringComparison.Ordinal);
    }
}
