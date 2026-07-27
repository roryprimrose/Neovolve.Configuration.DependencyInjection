namespace Neovolve.Configuration.DependencyInjection.IntegrationTests;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Logging;

public class CustomWebApplicationFactory<TProgram>
    : WebApplicationFactory<TProgram> where TProgram : class
{
    public LogCapture LogCapture { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureLogging(logging =>
        {
            logging.AddProvider(LogCapture);
            logging.SetMinimumLevel(LogLevel.Trace);
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        var environment = host.Services.GetRequiredService<IWebHostEnvironment>();

        ConfigPath = Path.Combine(environment.ContentRootPath, "appsettings.json");

        return host;
    }

    public string ConfigPath { get; set; } = string.Empty;
}