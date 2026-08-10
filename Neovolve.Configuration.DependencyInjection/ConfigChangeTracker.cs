namespace Neovolve.Configuration.DependencyInjection
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using Microsoft.Extensions.Logging;

    /// <summary>
    ///     The <see cref="ConfigChangeTracker" /> class is the default <see cref="IConfigChangeTracker" /> used by
    ///     <see cref="DefaultConfigUpdater" /> to detect and log configuration changes while a generated
    ///     <see cref="Generator.IConfigValueApplier{T}" /> applies updated values.
    /// </summary>
    internal sealed partial class ConfigChangeTracker : IConfigChangeTracker, IConfigChangeWriter
    {
        private readonly IConfigChangeReportHandler _registry;
        private readonly IConfigureWithOptions _options;
        private readonly Type _targetType;
        private readonly ILogger? _logger;

        /// <summary>
        ///     Initializes a new instance of the <see cref="ConfigChangeTracker" /> class.
        /// </summary>
        /// <param name="registry">The registry of custom change reporters.</param>
        /// <param name="options">The options that control logging behaviour.</param>
        /// <param name="targetType">The configuration type being updated.</param>
        /// <param name="logger">The optional logger used to record changes.</param>
        public ConfigChangeTracker(IConfigChangeReportHandler registry, IConfigureWithOptions options,
            Type targetType, ILogger? logger)
        {
            _registry = registry;
            _options = options;
            _targetType = targetType;
            _logger = logger;
        }

        /// <inheritdoc />
        public bool ReportValue<TValue>(string propertyPath, TValue previousValue, TValue updatedValue)
        {
            if (_logger == null)
            {
                return false;
            }

            try
            {
                if (EqualityComparer<TValue>.Default.Equals(previousValue, updatedValue))
                {
                    return false;
                }

                // Change detection is independent of the log level so the aggregate ConfigUpdated event is still
                // raised when per-property change logging is disabled. The change is only formatted and logged when
                // the configured property change level is enabled.
                if (_logger.IsEnabled(_options.LogPropertyChangeLevel))
                {
                    _registry.Report(propertyPath, previousValue, updatedValue, this);
                }

                return true;
            }
            catch (Exception ex)
            {
                LogConfigChangeFailed(_logger, _targetType, propertyPath, ex);

                return false;
            }
        }

        /// <inheritdoc />
        public bool TryReportComplex<T>(string propertyPath, T previousValue, T updatedValue)
        {
            if (_logger == null
                || _logger.IsEnabled(_options.LogPropertyChangeLevel) == false)
            {
                // A custom reporter exists to log or redact a change; when change logging is disabled there is
                // nothing for it to do, so the generated deep walk (also gated on logging) is used instead.
                return false;
            }

            try
            {
                return _registry.TryReport(propertyPath, previousValue, updatedValue, this);
            }
            catch (Exception ex)
            {
                LogConfigChangeFailed(_logger, _targetType, propertyPath, ex);

                return false;
            }
        }

        /// <inheritdoc />
        public bool ReportValues<TItem>(string propertyPath, IReadOnlyList<TItem>? previousValues,
            IReadOnlyList<TItem>? updatedValues)
        {
            if (_logger == null)
            {
                return false;
            }

            try
            {
                var loggingEnabled = _logger.IsEnabled(_options.LogPropertyChangeLevel);

                var previousCount = previousValues?.Count ?? 0;
                var updatedCount = updatedValues?.Count ?? 0;

                if (previousCount != updatedCount)
                {
                    if (loggingEnabled)
                    {
                        LogCountChange(_logger, _options.LogPropertyChangeLevel, _targetType, propertyPath, previousCount, updatedCount);
                    }

                    return true;
                }

                if (previousValues == null
                    || updatedValues == null)
                {
                    return false;
                }

                var changed = false;

                for (var index = 0; index < previousCount; index++)
                {
                    if (EqualityComparer<TItem>.Default.Equals(previousValues[index], updatedValues[index]))
                    {
                        continue;
                    }

                    if (loggingEnabled)
                    {
                        _registry.Report($"{propertyPath}[{index}]", previousValues[index], updatedValues[index], this);
                    }

                    changed = true;
                }

                return changed;
            }
            catch (Exception ex)
            {
                LogConfigChangeFailed(_logger, _targetType, propertyPath, ex);

                return false;
            }
        }

        /// <inheritdoc />
        public bool ReportCount(string propertyPath, ICollection? previousValue, ICollection? updatedValue)
        {
            if (_logger == null)
            {
                return false;
            }

            try
            {
                var previousCount = previousValue?.Count ?? 0;
                var updatedCount = updatedValue?.Count ?? 0;

                if (previousCount == updatedCount)
                {
                    return false;
                }

                if (_logger.IsEnabled(_options.LogPropertyChangeLevel))
                {
                    LogCountChange(_logger, _options.LogPropertyChangeLevel, _targetType, propertyPath, previousCount, updatedCount);
                }

                return true;
            }
            catch (Exception ex)
            {
                LogConfigChangeFailed(_logger, _targetType, propertyPath, ex);

                return false;
            }
        }

        /// <inheritdoc />
        public bool ReportCount(string propertyPath, int previousCount, int updatedCount)
        {
            if (_logger == null)
            {
                return false;
            }

            try
            {
                if (previousCount == updatedCount)
                {
                    return false;
                }

                if (_logger.IsEnabled(_options.LogPropertyChangeLevel))
                {
                    LogCountChange(_logger, _options.LogPropertyChangeLevel, _targetType, propertyPath, previousCount, updatedCount);
                }

                return true;
            }
            catch (Exception ex)
            {
                LogConfigChangeFailed(_logger, _targetType, propertyPath, ex);

                return false;
            }
        }

        /// <inheritdoc />
        public void ReportCopyFailure(string propertyName, Exception exception)
        {
            if (_logger == null)
            {
                return;
            }

            LogConfigCopyFail(_logger, _targetType, propertyName, exception);
        }

        /// <inheritdoc />
        public void ReportReadOnly(string propertyPath, bool isValueType)
        {
            if (_logger == null)
            {
                return;
            }

            if (_options.LogReadOnlyPropertyType == LogReadOnlyPropertyType.None)
            {
                // Logging of read only properties is disabled.
                return;
            }

            if (_options.LogReadOnlyPropertyType == LogReadOnlyPropertyType.All)
            {
                LogConfigCopyDenied(_logger, _options.LogReadOnlyPropertyLevel, _targetType, propertyPath);

                return;
            }

            if (isValueType)
            {
                LogConfigCopyDenied(_logger, _options.LogReadOnlyPropertyLevel, _targetType, propertyPath);
            }
        }

        /// <inheritdoc />
        public bool LogNestedChanges => _options.NestedChangeLogging == NestedChangeLogging.Deep;

        /// <inheritdoc />
        public void LogChange(string propertyPath, string previousFormatted, string updatedFormatted)
        {
            if (_logger == null)
            {
                return;
            }

            LogValueChange(_logger, _options.LogPropertyChangeLevel, _targetType, propertyPath, previousFormatted, updatedFormatted);
        }
    }
}
