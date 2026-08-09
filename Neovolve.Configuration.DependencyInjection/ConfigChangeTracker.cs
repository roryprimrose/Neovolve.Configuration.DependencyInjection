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
        private readonly IConfigChangeReporterRegistry _registry;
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
        public ConfigChangeTracker(IConfigChangeReporterRegistry registry, IConfigureWithOptions options,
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

                _registry.Report(propertyPath, previousValue, updatedValue, this);

                return true;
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
                var previousCount = previousValues?.Count ?? 0;
                var updatedCount = updatedValues?.Count ?? 0;

                if (previousCount != updatedCount)
                {
                    LogCountChange(_logger, _options.LogPropertyChangeLevel, _targetType, propertyPath, previousCount, updatedCount);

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

                    LogValueChange(_logger, _options.LogPropertyChangeLevel, _targetType, $"{propertyPath}[{index}]", Format(previousValues[index]), Format(updatedValues[index]));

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

                LogCountChange(_logger, _options.LogPropertyChangeLevel, _targetType, propertyPath, previousCount, updatedCount);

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

                LogCountChange(_logger, _options.LogPropertyChangeLevel, _targetType, propertyPath, previousCount, updatedCount);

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

        private static string Format<T>(T value)
        {
            if (typeof(T).IsValueType)
            {
                // A value type is never null and calling ToString directly is a constrained virtual call, so the
                // value is not boxed.
                return value!.ToString() ?? string.Empty;
            }

            // A reference is cast to object without boxing; the runtime treats the box of a reference type as a no-op.
            var reference = (object?)value;

            return reference == null ? "null" : reference.ToString() ?? "null";
        }

        /// <inheritdoc />
        public bool IsChangeLoggingEnabled
        {
            get
            {
                if (_logger == null)
                {
                    return false;
                }

                return _logger.IsEnabled(_options.LogPropertyChangeLevel);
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
