namespace Neovolve.Configuration.DependencyInjection;

/// <summary>
///     The <see cref="IConfigChangeReporter{T}" /> interface defines a custom change reporter for configuration
///     properties of type <typeparamref name="T" />. Implement this interface and register it with the service
///     collection to control how property value changes are logged during hot reload.
/// </summary>
/// <typeparam name="T">The property value type this reporter handles.</typeparam>
/// <remarks>
///     The reporter is resolved from DI when a property of type <typeparamref name="T" /> changes during hot reload.
///     This allows the reporter to use constructor-injected dependencies such as loggers, secrets vaults, or
///     configuration services.
/// </remarks>
public interface IConfigChangeReporter<in T>
{
    /// <summary>
    ///     Reports a property change with custom formatting or suppression logic.
    /// </summary>
    /// <param name="propertyPath">The property path being reported (e.g. "ConnectionString").</param>
    /// <param name="previousValue">The value before the configuration change.</param>
    /// <param name="updatedValue">The value after the configuration change.</param>
    /// <param name="context">
    ///     The report context used to emit log entries. Call <see cref="IConfigChangeWriter.LogChange" />
    ///     to produce the log message with custom formatted values.
    /// </param>
    /// <returns>
    ///     <see cref="ChangeReporting.Handled" /> if the reporter handled the change (a log entry was
    ///     emitted or the change was intentionally suppressed); <see cref="ChangeReporting.UseDefault" />
    ///     to fall through to the default <c>ToString()</c>-based reporting.
    /// </returns>
    ChangeReporting Report(string propertyPath, T previousValue, T updatedValue, IConfigChangeWriter context);
}
