namespace Microsoft.Extensions.DependencyInjection;

using Neovolve.Configuration.DependencyInjection;

/// <summary>
///     The <see cref="ServiceCollectionReporterExtensions" /> class provides extension methods for registering
///     per-type custom change reporters that control how property value changes are logged during hot reload.
/// </summary>
public static class ServiceCollectionReporterExtensions
{
    /// <summary>
    ///     Registers a custom change reporter implementation for configuration properties of type
    ///     <typeparamref name="T" />. When a property of this type changes during hot reload, the reporter is
    ///     invoked instead of the default <c>ToString()</c>-based formatting.
    /// </summary>
    /// <typeparam name="T">The property value type the reporter handles.</typeparam>
    /// <typeparam name="TReporter">
    ///     The reporter implementation type. Must implement <see cref="IConfigChangeReporter{T}" />.
    /// </typeparam>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection for chaining.</returns>
    /// <exception cref="ArgumentNullException">The <paramref name="services" /> parameter is <c>null</c>.</exception>
    public static IServiceCollection AddConfigChangeReporter<T, TReporter>(this IServiceCollection services)
        where TReporter : class, IConfigChangeReporter<T>
    {
        _ = services ?? throw new ArgumentNullException(nameof(services));

        services.AddSingleton<IConfigChangeReporter<T>, TReporter>();

        return services;
    }
}
