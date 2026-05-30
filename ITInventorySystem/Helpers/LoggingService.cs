using Microsoft.Extensions.Logging;

namespace ITInventorySystem.Helpers;

public static class LoggingService
{
    private static ILogger? _logger;

    public static void Initialize(ILogger logger)
    {
        _logger = logger;
    }

    public static void LogInformation(string message)
    {
        _logger?.LogInformation(message);
    }

    public static void LogWarning(string message)
    {
        _logger?.LogWarning(message);
    }

    public static void LogError(string message, Exception? exception = null)
    {
        _logger?.LogError(exception, message);
    }

    public static void LogDebug(string message)
    {
        _logger?.LogDebug(message);
    }

    public static void LogCritical(string message, Exception? exception = null)
    {
        _logger?.LogCritical(exception, message);
    }
}
