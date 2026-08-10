namespace Neovolve.Configuration.DependencyInjection.UnitTests;

using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Neovolve.Configuration.DependencyInjection.Generator;
using Neovolve.Configuration.DependencyInjection.UnitTests.Models;
using Neovolve.Logging.Xunit;
using NSubstitute;
using Xunit;

public class ConfigChangeReporterTests
{
    private readonly ITestOutputHelper _output;

    public ConfigChangeReporterTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void ReportValueUsesCustomReporterWhenRegistered()
    {
        var reporter = Substitute.For<IConfigChangeReporter<string>>();

        reporter.Report("First", "old-value", "new-value", Arg.Any<IConfigChangeWriter>())
            .Returns(ChangeReporting.Handled);

        var registry = BuildRegistry(reporter);
        var sut = new ConfigChangeTracker(registry, new ConfigureWithOptions(), typeof(SimpleType), Logger());

        var result = sut.ReportValue("First", "old-value", "new-value");

        result.Should().BeTrue();
        reporter.Received(1).Report("First", "old-value", "new-value", Arg.Any<IConfigChangeWriter>());
    }

    [Fact]
    public void ReportValueFallsBackToDefaultWhenReporterReturnsFalse()
    {
        var reporter = Substitute.For<IConfigChangeReporter<string>>();

        reporter.Report(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(),
            Arg.Any<IConfigChangeWriter>()).Returns(ChangeReporting.UseDefault);

        var registry = BuildRegistry(reporter);
        var logger = Logger();
        var sut = new ConfigChangeTracker(registry, new ConfigureWithOptions(), typeof(SimpleType), logger);

        var result = sut.ReportValue("First", "old-value", "new-value");

        result.Should().BeTrue();
        logger.Entries.Should().Contain(x =>
            x.Message.Contains("old-value") && x.Message.Contains("new-value"));
    }

    [Fact]
    public void ReportValueUsesDefaultWhenNoReporterRegistered()
    {
        var registry = BuildRegistryWithNoReporters();
        var logger = Logger();
        var sut = new ConfigChangeTracker(registry, new ConfigureWithOptions(), typeof(SimpleType), logger);

        var result = sut.ReportValue("First", "old-value", "new-value");

        result.Should().BeTrue();
        logger.Entries.Should().Contain(x =>
            x.Message.Contains("old-value") && x.Message.Contains("new-value"));
    }

    [Fact]
    public void ReportValueUsesDefaultWhenNoReporterRegisteredForType()
    {
        var registry = BuildRegistryWithNoReporters();
        var logger = Logger();
        var sut = new ConfigChangeTracker(registry, new ConfigureWithOptions(), typeof(SimpleType), logger);

        // No IConfigChangeReporter<int> is registered, so default formatting is used.
        var result = sut.ReportValue("Number", 1, 2);

        result.Should().BeTrue();
        logger.Entries.Should().Contain(x =>
            x.Message.Contains("1") && x.Message.Contains("2"));
    }

    [Fact]
    public void ReportValueCustomReporterCanSuppressLogging()
    {
        var reporter = Substitute.For<IConfigChangeReporter<string>>();

        reporter.Report(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(),
            Arg.Any<IConfigChangeWriter>()).Returns(ChangeReporting.Handled);

        var registry = BuildRegistry(reporter);
        var logger = Logger();
        var sut = new ConfigChangeTracker(registry, new ConfigureWithOptions(), typeof(SimpleType), logger);

        var result = sut.ReportValue("First", "old-value", "new-value");

        // Reporter returned true (handled) so result is true but no default log entry.
        result.Should().BeTrue();
        logger.Entries.Should().NotContain(x => x.Message.Contains("old-value"));
    }

    [Fact]
    public void ReportValueCustomReporterReceivesCorrectArguments()
    {
        var reporter = Substitute.For<IConfigChangeReporter<int>>();

        reporter.Report(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>(),
            Arg.Any<IConfigChangeWriter>()).Returns(ChangeReporting.Handled);

        var services = new ServiceCollection();
        services.AddSingleton(reporter);

        var registry = new ConfigChangeReportHandler(services.BuildServiceProvider());
        var sut = new ConfigChangeTracker(registry, new ConfigureWithOptions(), typeof(SimpleType), Logger());

        sut.ReportValue("Number", 42, 100);

        reporter.Received(1).Report("Number", 42, 100, Arg.Any<IConfigChangeWriter>());
    }

    [Fact]
    public void LogChangeWritesFormattedValuesToLogger()
    {
        var reporter = Substitute.For<IConfigChangeReporter<string>>();

        reporter.Report(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(),
                Arg.Any<IConfigChangeWriter>())
            .Returns(call =>
            {
                var ctx = call.ArgAt<IConfigChangeWriter>(3);
                ctx.LogChange(call.ArgAt<string>(0), "[REDACTED]", "[REDACTED]");
                return ChangeReporting.Handled;
            });

        var registry = BuildRegistry(reporter);
        var logger = Logger();
        var sut = new ConfigChangeTracker(registry, new ConfigureWithOptions(), typeof(SimpleType), logger);

        sut.ReportValue("Secret", "actual-password", "new-password");

        logger.Entries.Should().Contain(x =>
            x.Message.Contains("[REDACTED]") && x.Message.Contains("Secret"));
        logger.Entries.Should().NotContain(x =>
            x.Message.Contains("actual-password") || x.Message.Contains("new-password"));
    }

    [Fact]
    public void UpdateConfigResolvesReporterFromDI()
    {
        var reporter = Substitute.For<IConfigChangeReporter<string>>();

        reporter.Report(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(),
            Arg.Any<IConfigChangeWriter>()).Returns(ChangeReporting.Handled);

        var services = new ServiceCollection();
        services.AddSingleton(reporter);
        services.AddSingleton<IConfigureWithOptions>(new ConfigureWithOptions());
        services.AddSingleton<IConfigChangeReportHandler, ConfigChangeReportHandler>();
        services.AddTransient<IConfigUpdater, DefaultConfigUpdater>();

        var provider = services.BuildServiceProvider();
        var updater = provider.GetRequiredService<IConfigUpdater>();

        var injected = new SimpleType { First = "old" };
        var updated = new SimpleType { First = "new" };

        updater.UpdateConfig(injected, updated, null, Logger());

        reporter.Received().Report("First", "old", "new", Arg.Any<IConfigChangeWriter>());
        injected.First.Should().Be("new");
    }

    [Fact]
    public void ReportValuesUsesCustomReporterForChangedListElements()
    {
        var reporter = Substitute.For<IConfigChangeReporter<string>>();

        reporter.Report(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(),
                Arg.Any<IConfigChangeWriter>())
            .Returns(call =>
            {
                var writer = call.ArgAt<IConfigChangeWriter>(3);
                writer.LogChange(call.ArgAt<string>(0), "[REDACTED]", "[REDACTED]");
                return ChangeReporting.Handled;
            });

        var registry = BuildRegistry(reporter);
        var logger = Logger();
        var sut = new ConfigChangeTracker(registry, new ConfigureWithOptions(), typeof(SimpleType), logger);

        var result = sut.ReportValues("Tags", new[] { "public" }, new[] { "s3cr3t" });

        result.Should().BeTrue();
        reporter.Received(1).Report("Tags[0]", "public", "s3cr3t", Arg.Any<IConfigChangeWriter>());
        logger.Entries.Should().Contain(x => x.Message.Contains("[REDACTED]") && x.Message.Contains("Tags[0]"));
        logger.Entries.Should().NotContain(x => x.Message.Contains("s3cr3t"));
    }

    [Fact]
    public void ReportValuesUsesDefaultFormattingWhenNoReporterForElementType()
    {
        var registry = BuildRegistryWithNoReporters();
        var logger = Logger();
        var sut = new ConfigChangeTracker(registry, new ConfigureWithOptions(), typeof(SimpleType), logger);

        var result = sut.ReportValues("Tags", new[] { "old" }, new[] { "new" });

        result.Should().BeTrue();
        logger.Entries.Should().Contain(x =>
            x.Message.Contains("Tags[0]") && x.Message.Contains("old") && x.Message.Contains("new"));
    }

    [Fact]
    public void AddConfigChangeReporterThrowsWithNullServices()
    {
        IServiceCollection services = null!;

        var action = () => services.AddConfigChangeReporter<string, RedactingStringReporter>();

        action.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void AddConfigChangeReporterRegistersImplementation()
    {
        var services = new ServiceCollection();

        services.AddConfigChangeReporter<string, RedactingStringReporter>();

        var provider = services.BuildServiceProvider();
        var reporter = provider.GetService<IConfigChangeReporter<string>>();

        reporter.Should().NotBeNull();
        reporter.Should().BeOfType<RedactingStringReporter>();
    }

    [Fact]
    public void ReportValueHandlesReporterExceptionGracefully()
    {
        var reporter = Substitute.For<IConfigChangeReporter<string>>();

        reporter.Report(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(),
            Arg.Any<IConfigChangeWriter>()).Returns(_ => throw new InvalidOperationException("boom"));

        var registry = BuildRegistry(reporter);
        var logger = Logger();
        var sut = new ConfigChangeTracker(registry, new ConfigureWithOptions(), typeof(SimpleType), logger);

        // The exception is caught and logged rather than propagating.
        var result = sut.ReportValue("First", "old-value", "new-value");

        result.Should().BeFalse();
        logger.Entries.Should().Contain(x =>
            x.EventId.Id == 5004 && x.Message.Contains("First"));
    }

    [Fact]
    public void TryReportReturnsTrueWhenReporterHandles()
    {
        var reporter = Substitute.For<IConfigChangeReporter<string>>();

        reporter.Report(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(),
            Arg.Any<IConfigChangeWriter>()).Returns(ChangeReporting.Handled);

        var registry = BuildRegistry(reporter);
        var writer = Substitute.For<IConfigChangeWriter>();

        registry.TryReport("First", "old", "new", writer).Should().BeTrue();
    }

    [Fact]
    public void TryReportReturnsFalseWhenReporterUsesDefault()
    {
        var reporter = Substitute.For<IConfigChangeReporter<string>>();

        reporter.Report(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(),
            Arg.Any<IConfigChangeWriter>()).Returns(ChangeReporting.UseDefault);

        var registry = BuildRegistry(reporter);
        var writer = Substitute.For<IConfigChangeWriter>();

        registry.TryReport("First", "old", "new", writer).Should().BeFalse();
    }

    [Fact]
    public void TryReportReturnsFalseWhenNoReporterRegistered()
    {
        var registry = BuildRegistryWithNoReporters();
        var writer = Substitute.For<IConfigChangeWriter>();

        registry.TryReport("First", "old", "new", writer).Should().BeFalse();
    }

    private IConfigChangeReportHandler BuildRegistry<T>(IConfigChangeReporter<T> reporter)
    {
        var services = new ServiceCollection();
        services.AddSingleton(reporter);

        return new ConfigChangeReportHandler(services.BuildServiceProvider());
    }

    private IConfigChangeReportHandler BuildRegistryWithNoReporters()
    {
        var services = new ServiceCollection();

        return new ConfigChangeReportHandler(services.BuildServiceProvider());
    }

    [Fact]
    public void ReporterWithConstructorDependenciesIsResolvedFromDI()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IDependency, FakeDependency>();
        services.AddConfigChangeReporter<string, DependencyInjectedReporter>();
        services.AddSingleton<IConfigureWithOptions>(new ConfigureWithOptions());
        services.AddSingleton<IConfigChangeReportHandler, ConfigChangeReportHandler>();
        services.AddTransient<IConfigUpdater, DefaultConfigUpdater>();

        var provider = services.BuildServiceProvider();
        var updater = provider.GetRequiredService<IConfigUpdater>();

        var injected = new SimpleType { First = "old" };
        var updated = new SimpleType { First = "new" };

        updater.UpdateConfig(injected, updated, null, Logger());

        var dep = provider.GetRequiredService<IDependency>() as FakeDependency;
        dep!.WasCalled.Should().BeTrue();
    }

    private ICacheLogger Logger()
    {
        return _output.BuildLogger();
    }

    private sealed class RedactingStringReporter : IConfigChangeReporter<string>
    {
        public ChangeReporting Report(string propertyPath, string previousValue, string updatedValue,
            IConfigChangeWriter context)
        {
            context.LogChange(propertyPath, "***", "***");
            return ChangeReporting.Handled;
        }
    }

    internal interface IDependency
    {
        bool WasCalled { get; }
    }

    private sealed class FakeDependency : IDependency
    {
        public bool WasCalled { get; set; }
    }

    private sealed class DependencyInjectedReporter : IConfigChangeReporter<string>
    {
        private readonly IDependency _dep;

        public DependencyInjectedReporter(IDependency dep)
        {
            _dep = dep;
        }

        public ChangeReporting Report(string propertyPath, string previousValue, string updatedValue,
            IConfigChangeWriter writer)
        {
            ((FakeDependency)_dep).WasCalled = true;
            writer.LogChange(propertyPath, "dep-handled", "dep-handled");
            return ChangeReporting.Handled;
        }
    }
}
