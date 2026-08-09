namespace WebTestHost;

using Neovolve.Configuration.DependencyInjection;

/// <summary>
///     Demonstrates a custom change reporter that redacts string properties containing "Value" in their name.
/// </summary>
public class RedactingStringReporter : IConfigChangeReporter<string>
{
    public ChangeReporting Report(string propertyPath, string previousValue, string updatedValue,
        IConfigChangeWriter writer)
    {
        if (propertyPath.Contains("Value", StringComparison.OrdinalIgnoreCase))
        {
            writer.LogChange(propertyPath, "[REDACTED]", "[REDACTED]");
            return ChangeReporting.Handled;
        }

        return ChangeReporting.UseDefault;
    }
}
