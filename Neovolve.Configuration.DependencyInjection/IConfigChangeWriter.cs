namespace Neovolve.Configuration.DependencyInjection;

/// <summary>
///     The <see cref="IConfigChangeWriter" /> interface provides the logging operations available to a custom
///     <see cref="IConfigChangeReporter{T}" /> implementation. The reporter uses this interface to emit formatted
///     change log entries without going through the generic type-checked pipeline.
/// </summary>
public interface IConfigChangeWriter
{
    /// <summary>
    ///     Logs a property change with pre-formatted display values.
    /// </summary>
    /// <param name="propertyPath">The property path to log (e.g. "Name" or "Endpoints[0].Port").</param>
    /// <param name="previousFormatted">The formatted display value before the change.</param>
    /// <param name="updatedFormatted">The formatted display value after the change.</param>
    void LogChange(string propertyPath, string previousFormatted, string updatedFormatted);
}
