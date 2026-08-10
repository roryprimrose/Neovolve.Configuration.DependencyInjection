namespace Neovolve.Configuration.DependencyInjection
{
    /// <summary>
    ///     The <see cref="ConfigureWithRootMarker" /> class is a private marker service registered by the first
    ///     <c>ConfigureWith</c> call so that a second root registration on the same service collection can be detected and
    ///     rejected. Only a single root configuration type is supported per application.
    /// </summary>
    internal sealed class ConfigureWithRootMarker
    {
    }
}
