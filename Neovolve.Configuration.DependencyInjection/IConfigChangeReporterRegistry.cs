namespace Neovolve.Configuration.DependencyInjection;

/// <summary>
///     The <see cref="IConfigChangeReporterRegistry" /> interface defines the contract for reporting property value
///     changes during configuration hot reload. It checks for a custom <see cref="IConfigChangeReporter{T}" />
///     and falls back to default <c>ToString()</c>-based formatting when no custom reporter handles the change.
/// </summary>
public interface IConfigChangeReporterRegistry
{
    /// <summary>
    ///     Reports a property value change. If a custom <see cref="IConfigChangeReporter{T}" /> is registered and
    ///     handles the change, it is used. Otherwise the values are formatted with <c>ToString()</c> and logged
    ///     through the context.
    /// </summary>
    /// <typeparam name="T">The property value type.</typeparam>
    /// <param name="propertyPath">The property path.</param>
    /// <param name="previousValue">The previous value.</param>
    /// <param name="updatedValue">The updated value.</param>
    /// <param name="context">The report context used to emit the log entry.</param>
    void Report<T>(string propertyPath, T previousValue, T updatedValue, IConfigChangeWriter context);
}
