namespace Neovolve.Configuration.DependencyInjection;

/// <summary>
///     The <see cref="ChangeReporting" /> enum defines the outcome of a custom
///     <see cref="IConfigChangeReporter{T}" /> invocation.
/// </summary>
public enum ChangeReporting
{
    /// <summary>
    ///     The custom reporter handled the change. Either a log entry was emitted via
    ///     <see cref="IConfigChangeWriter.LogChange" /> or the change was intentionally suppressed.
    ///     The default <c>ToString()</c>-based reporting is skipped.
    /// </summary>
    Handled,

    /// <summary>
    ///     The custom reporter declined to handle the change. The default <c>ToString()</c>-based
    ///     reporting is used.
    /// </summary>
    UseDefault
}
