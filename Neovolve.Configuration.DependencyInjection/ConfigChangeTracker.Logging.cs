namespace Neovolve.Configuration.DependencyInjection
{
    using System;
    using Microsoft.Extensions.Logging;

    internal sealed partial class ConfigChangeTracker
    {
        [LoggerMessage(EventId = 5000, EventName = Neovolve.Configuration.DependencyInjection.LogEventNames.Prefix + ":PropertyUpdated",
            Message = "Configuration updated on property {TargetType}.{PropertyPath} from '{OldValue}' to '{NewValue}'")]
        static partial void LogValueChange(ILogger logger, LogLevel logLevel, Type targetType, string propertyPath,
            string oldValue, string newValue);

        [LoggerMessage(EventId = 5000, EventName = Neovolve.Configuration.DependencyInjection.LogEventNames.Prefix + ":CountUpdated",
            Message = "Configuration updated on property {TargetType}.{PropertyPath} from {OldValue} entries to {NewValue} entries")]
        static partial void LogCountChange(ILogger logger, LogLevel logLevel, Type targetType, string propertyPath,
            int oldValue, int newValue);

        [LoggerMessage(EventId = 5004, EventName = Neovolve.Configuration.DependencyInjection.LogEventNames.Prefix + ":LogFailure", Level = LogLevel.Warning,
            Message =
                "Failed to log change of value for property {TargetType}.{Property}. Please report exception to https://github.com/roryprimrose/Neovolve.Configuration.DependencyInjection/issues")]
        static partial void LogConfigChangeFailed(ILogger logger, Type targetType, string property, Exception ex);

        [LoggerMessage(EventId = 5003, EventName = Neovolve.Configuration.DependencyInjection.LogEventNames.Prefix + ":UpdateDenied",
            Message =
                "Unable to update property {TargetType}.{Property} for config change because the property is read only")]
        static partial void LogConfigCopyDenied(ILogger logger, LogLevel logLevel, Type targetType, string property);

        [LoggerMessage(EventId = 5002, EventName = Neovolve.Configuration.DependencyInjection.LogEventNames.Prefix + ":UpdateFailed", Level = LogLevel.Error,
            Message = "Failed to copy hot reload config value for property {TargetType}.{Property}")]
        static partial void LogConfigCopyFail(ILogger logger, Type targetType, string property, Exception ex);
    }
}
