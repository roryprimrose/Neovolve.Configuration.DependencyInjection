namespace Neovolve.Configuration.DependencyInjection;

using Microsoft.Extensions.DependencyInjection;

/// <summary>
///     The <see cref="ConfigChangeReporterRegistry" /> class reports property value changes during configuration hot
///     reload by delegating to a custom <see cref="IConfigChangeReporter{T}" /> when registered, or falling back to
///     default <c>ToString()</c>-based formatting.
/// </summary>
internal sealed class ConfigChangeReporterRegistry : IConfigChangeReporterRegistry
{
    private readonly IServiceProvider _serviceProvider;

    public ConfigChangeReporterRegistry(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    /// <inheritdoc />
    public void Report<T>(string propertyPath, T previousValue, T updatedValue, IConfigChangeWriter context)
    {
        var reporter = _serviceProvider.GetService<IConfigChangeReporter<T>>();

        if (reporter != null && reporter.Report(propertyPath, previousValue, updatedValue, context) == ChangeReporting.Handled)
        {
            // The custom reporter handled the change (logged or intentionally suppressed).
            return;
        }

        // Default: format with ToString and log through the context.
        var previousFormatted = Format(previousValue);
        var updatedFormatted = Format(updatedValue);

        context.LogChange(propertyPath, previousFormatted, updatedFormatted);
    }

    private static string Format<T>(T value)
    {
        if (typeof(T).IsValueType)
        {
            return value!.ToString() ?? string.Empty;
        }

        var reference = (object?)value;

        return reference == null ? "null" : reference.ToString() ?? "null";
    }
}
