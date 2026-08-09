namespace Neovolve.Configuration.DependencyInjection.UnitTests;

using System;
using System.Collections.ObjectModel;
using System.Linq;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Neovolve.Configuration.DependencyInjection;
using Neovolve.Configuration.DependencyInjection.Generator;
using Neovolve.Logging.Xunit;
using Xunit;

public class ConfigChangeTrackerTests
{
    private readonly ITestOutputHelper _output;

    public ConfigChangeTrackerTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void IsChangeLoggingEnabledReturnsFalseWhenNoLogger()
    {
        var sut = new ConfigChangeTracker(EmptyRegistry(), new ConfigureWithOptions(), typeof(string), null);

        sut.IsChangeLoggingEnabled.Should().BeFalse();
    }

    [Fact]
    public void IsChangeLoggingEnabledReturnsTrueWithLogger()
    {
        var sut = new ConfigChangeTracker(EmptyRegistry(), new ConfigureWithOptions(), typeof(string), Logger());

        sut.IsChangeLoggingEnabled.Should().BeTrue();
    }

    [Theory]
    [InlineData(NestedChangeLogging.Deep, true)]
    [InlineData(NestedChangeLogging.Summary, false)]
    public void LogNestedChangesReflectsOption(NestedChangeLogging mode, bool expected)
    {
        var options = new ConfigureWithOptions { NestedChangeLogging = mode };

        var sut = new ConfigChangeTracker(EmptyRegistry(), options, typeof(string), Logger());

        sut.LogNestedChanges.Should().Be(expected);
    }

    [Fact]
    public void ReportCountReturnsTrueWhenCountChanges()
    {
        var sut = new ConfigChangeTracker(EmptyRegistry(), new ConfigureWithOptions(), typeof(string), Logger());

        var previous = new Collection<string> { "a" };
        var updated = new Collection<string> { "a", "b" };

        sut.ReportCount("Items", previous, updated).Should().BeTrue();
    }

    [Theory]
    [InlineData(1, 1, false)]
    [InlineData(1, 2, true)]
    public void ReportValueReturnsWhetherValueChanged(int previous, int updated, bool expected)
    {
        var sut = new ConfigChangeTracker(EmptyRegistry(), new ConfigureWithOptions(), typeof(string), Logger());

        sut.ReportValue("Name", previous, updated).Should().Be(expected);
    }

    [Fact]
    public void ReportValuesReturnsTrueWhenElementChanges()
    {
        var sut = new ConfigChangeTracker(EmptyRegistry(), new ConfigureWithOptions(), typeof(string), Logger());

        sut.ReportValues("Items", new[] { "a" }, new[] { "b" }).Should().BeTrue();
    }

    [Fact]
    public void ReportReadOnlyDoesNotThrowWhenNoneConfigured()
    {
        var options = new ConfigureWithOptions { LogReadOnlyPropertyType = LogReadOnlyPropertyType.None };

        var sut = new ConfigChangeTracker(EmptyRegistry(), options, typeof(string), Logger());

        var action = () => sut.ReportReadOnly("Name", true);

        action.Should().NotThrow();
    }

    [Fact]
    public void ReportReadOnlyDoesNotThrowWhenAllConfigured()
    {
        var options = new ConfigureWithOptions { LogReadOnlyPropertyType = LogReadOnlyPropertyType.All };

        var sut = new ConfigChangeTracker(EmptyRegistry(), options, typeof(string), Logger());

        var action = () => sut.ReportReadOnly("Name", false);

        action.Should().NotThrow();
    }

    [Fact]
    public void ReportCopyFailureDoesNotThrow()
    {
        var sut = new ConfigChangeTracker(EmptyRegistry(), new ConfigureWithOptions(), typeof(string), Logger());

        var action = () => sut.ReportCopyFailure("Name", new InvalidOperationException());

        action.Should().NotThrow();
    }

    [Fact]
    public void ReportCountReturnsFalseWhenUnchanged()
    {
        var sut = new ConfigChangeTracker(EmptyRegistry(), new ConfigureWithOptions(), typeof(string), Logger());

        var previous = new Collection<string> { "a" };
        var updated = new Collection<string> { "b" };

        sut.ReportCount("Items", previous, updated).Should().BeFalse();
    }

    [Fact]
    public void ReportCountIntReturnsTrueWhenCountChanges()
    {
        var sut = new ConfigChangeTracker(EmptyRegistry(), new ConfigureWithOptions(), typeof(string), Logger());

        sut.ReportCount("Items", 1, 2).Should().BeTrue();
    }

    [Fact]
    public void ReportCountIntReturnsFalseWhenCountUnchanged()
    {
        var sut = new ConfigChangeTracker(EmptyRegistry(), new ConfigureWithOptions(), typeof(string), Logger());

        sut.ReportCount("Items", 3, 3).Should().BeFalse();
    }

    [Fact]
    public void ReportCountIntReturnsFalseWhenNoLogger()
    {
        var sut = new ConfigChangeTracker(EmptyRegistry(), new ConfigureWithOptions(), typeof(string), null);

        sut.ReportCount("Items", 1, 2).Should().BeFalse();
    }

    [Fact]
    public void ReportReadOnlyLogsOnceWhenAllAndValueType()
    {
        var options = new ConfigureWithOptions
        {
            LogReadOnlyPropertyType = LogReadOnlyPropertyType.All,
            LogReadOnlyPropertyLevel = LogLevel.Warning
        };

        var logger = Logger();
        var sut = new ConfigChangeTracker(EmptyRegistry(), options, typeof(string), logger);

        sut.ReportReadOnly("Timeout", true);

        logger.Entries.Where(x => x.EventId.Id == 5003).Should().HaveCount(1);
    }

    [Fact]
    public void ReportReadOnlyLogsWhenValueTypesOnlyAndIsValueType()
    {
        var options = new ConfigureWithOptions
        {
            LogReadOnlyPropertyType = LogReadOnlyPropertyType.ValueTypesOnly,
            LogReadOnlyPropertyLevel = LogLevel.Warning
        };

        var logger = Logger();
        var sut = new ConfigChangeTracker(EmptyRegistry(), options, typeof(string), logger);

        sut.ReportReadOnly("Timeout", true);

        logger.Entries.Should().Contain(x => x.EventId.Id == 5003);
    }

    [Fact]
    public void ReportReadOnlyDoesNotLogWhenValueTypesOnlyAndIsReferenceType()
    {
        var options = new ConfigureWithOptions
        {
            LogReadOnlyPropertyType = LogReadOnlyPropertyType.ValueTypesOnly,
            LogReadOnlyPropertyLevel = LogLevel.Warning
        };

        var logger = Logger();
        var sut = new ConfigChangeTracker(EmptyRegistry(), options, typeof(string), logger);

        sut.ReportReadOnly("Child", false);

        logger.Entries.Should().NotContain(x => x.EventId.Id == 5003);
    }

    private ICacheLogger Logger()
    {
        return _output.BuildLogger();
    }

    private static IConfigChangeReporterRegistry EmptyRegistry()
    {
        var services = new Microsoft.Extensions.DependencyInjection.ServiceCollection();
        var provider = Microsoft.Extensions.DependencyInjection.ServiceCollectionContainerBuilderExtensions
            .BuildServiceProvider(services);

        return new ConfigChangeReporterRegistry(provider);
    }
}
