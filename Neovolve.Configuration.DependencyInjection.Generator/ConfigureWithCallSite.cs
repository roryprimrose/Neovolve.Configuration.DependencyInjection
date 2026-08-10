namespace Neovolve.Configuration.DependencyInjection.Generator;

/// <summary>
///     The <see cref="ConfigureWithCallSite" /> struct is a value-equatable record of a single <c>ConfigureWith</c>
///     invocation used to detect more than one root configuration registration within the same scope.
/// </summary>
internal readonly struct ConfigureWithCallSite : IEquatable<ConfigureWithCallSite>
{
    public ConfigureWithCallSite(string scopeKey, string rootTypeName, LocationInfo location)
    {
        ScopeKey = scopeKey;
        RootTypeName = rootTypeName;
        Location = location;
    }

    public bool Equals(ConfigureWithCallSite other)
    {
        return ScopeKey == other.ScopeKey
            && RootTypeName == other.RootTypeName
            && Location.Equals(other.Location);
    }

    public override bool Equals(object? obj)
    {
        return obj is ConfigureWithCallSite other && Equals(other);
    }

    public override int GetHashCode()
    {
        var hash = 17;

        hash = (hash * 31) + ScopeKey.GetHashCode();
        hash = (hash * 31) + RootTypeName.GetHashCode();
        hash = (hash * 31) + Location.GetHashCode();

        return hash;
    }

    public LocationInfo Location { get; }

    public string RootTypeName { get; }

    public string ScopeKey { get; }
}
