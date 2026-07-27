namespace Neovolve.Configuration.DependencyInjection.IntegrationTests;

using System.Diagnostics;
using FluentAssertions;
using ModelBuilder;
using Newtonsoft.Json;
using WebTestHost;
using Xunit;

public sealed class InjectionTests
    : IClassFixture<CustomWebApplicationFactory<Program>>
{
    private readonly CustomWebApplicationFactory<Program> _factory;
    private readonly ITestOutputHelper _output;
    private RootConfig? _originalConfig;

    private string? _originalData;

    public InjectionTests(CustomWebApplicationFactory<Program> factory, ITestOutputHelper output)
    {
        _factory = factory;
        _output = output;
    }

    [Theory]
    [InlineData("/ConfigConcrete")]
    [InlineData("/ConfigInterface")]
    [InlineData("/FirstConcrete")]
    [InlineData("/FirstOptionsConcrete")]
    [InlineData("/FirstSnapshotConcrete")]
    [InlineData("/FirstMonitorConcrete")]
    [InlineData("/FirstInterface")]
    [InlineData("/FirstOptionsInterface")]
    [InlineData("/FirstSnapshotInterface")]
    [InlineData("/FirstMonitorInterface")]
    [InlineData("/SecondConcrete")]
    [InlineData("/SecondOptionsConcrete")]
    [InlineData("/SecondSnapshotConcrete")]
    [InlineData("/SecondMonitorConcrete")]
    [InlineData("/SecondInterface")]
    [InlineData("/SecondOptionsInterface")]
    [InlineData("/SecondSnapshotInterface")]
    [InlineData("/SecondMonitorInterface")]
    [InlineData("/ThirdConcrete")]
    [InlineData("/ThirdOptionsConcrete")]
    [InlineData("/ThirdSnapshotConcrete")]
    [InlineData("/ThirdMonitorConcrete")]
    [InlineData("/ThirdInterface")]
    [InlineData("/ThirdOptionsInterface")]
    [InlineData("/ThirdSnapshotInterface")]
    [InlineData("/ThirdMonitorInterface")]
    public async Task GetInjectsExpectedTypes(string url)
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync(url, TestContext.Current.CancellationToken);

        var content = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        _output.WriteLine(content);

        response.EnsureSuccessStatusCode(); // Status Code 200-299

        response.Content.Headers.ContentType.Should().NotBeNull();
        response.Content.Headers.ContentType!.ToString().Should().Be("application/json; charset=utf-8");
        content.Should().NotBeNullOrWhiteSpace();
    }

    [Theory]
    [InlineData("/ConfigConcrete")]
    [InlineData("/ConfigInterface")]
    public async Task GetReturnsCurrentConfig(string url)
    {
        using var client = _factory.CreateClient();

        var expected = await GetConfig();

        var actual = await GetData<RootConfig>(client, url);

        actual.Should().BeEquivalentTo(expected);
    }

    [Theory]
    [InlineData("/FirstConcrete")]
    [InlineData("/FirstOptionsConcrete")]
    [InlineData("/FirstSnapshotConcrete")]
    [InlineData("/FirstMonitorConcrete")]
    [InlineData("/FirstInterface")]
    [InlineData("/FirstOptionsInterface")]
    [InlineData("/FirstSnapshotInterface")]
    [InlineData("/FirstMonitorInterface")]
    public async Task GetReturnsCurrentFirst(string url)
    {
        using var client = _factory.CreateClient();

        var expected = await GetConfig();

        var actual = await GetData<FirstConfig>(client, url);

        actual.Should().BeEquivalentTo(expected.First);
    }

    [Theory]
    [InlineData("/SecondConcrete")]
    [InlineData("/SecondOptionsConcrete")]
    [InlineData("/SecondSnapshotConcrete")]
    [InlineData("/SecondMonitorConcrete")]
    [InlineData("/SecondInterface")]
    [InlineData("/SecondOptionsInterface")]
    [InlineData("/SecondSnapshotInterface")]
    [InlineData("/SecondMonitorInterface")]
    public async Task GetReturnsCurrentSecond(string url)
    {
        using var client = _factory.CreateClient();

        var expected = await GetConfig();

        var actual = await GetData<SecondConfig>(client, url);

        actual.Should().BeEquivalentTo(expected.First.Second);
    }

    [Theory]
    [InlineData("/ThirdConcrete")]
    [InlineData("/ThirdOptionsConcrete")]
    [InlineData("/ThirdSnapshotConcrete")]
    [InlineData("/ThirdMonitorConcrete")]
    [InlineData("/ThirdInterface")]
    [InlineData("/ThirdOptionsInterface")]
    [InlineData("/ThirdSnapshotInterface")]
    [InlineData("/ThirdMonitorInterface")]
    public async Task GetReturnsCurrentThird(string url)
    {
        using var client = _factory.CreateClient();

        var expected = await GetConfig();

        var actual = await GetData<ThirdConfig>(client, url);

        actual.Should().BeEquivalentTo(expected.First.Second.Third);
    }

    [Theory]
    [InlineData("/FirstOptionsConcrete")]
    [InlineData("/FirstOptionsInterface")]
    public async Task GetReturnsOriginalFirstDataWhenDataUpdatedForOptionsUsage(string url)
    {
        using var client = _factory.CreateClient();

        try
        {
            var firstExpected = await GetConfig();

            var firstActual = await GetData<FirstConfig>(client, url);

            firstActual.Should().BeEquivalentTo(firstExpected.First);

            var secondExpected = await UpdateConfig();

            await Task.Delay(2000, TestContext.Current.CancellationToken);

            var secondActual = await GetData<FirstConfig>(client, url);

            firstActual.Should().BeEquivalentTo(secondActual);
            secondActual.Should().NotBeEquivalentTo(secondExpected.First);
        }
        finally
        {
            await RestoreConfig(client);
        }
    }

    [Theory]
    [InlineData("/ConfigConcrete")]
    [InlineData("/ConfigInterface")]
    public async Task GetReturnsOriginalRootConfigWhenDataChanged(string url)
    {
        using var client = _factory.CreateClient();

        try
        {
            var firstExpected = await GetConfig();

            await UpdateConfig();

            var secondActual = await GetData<RootConfig>(client, url);

            secondActual.Should().BeEquivalentTo(firstExpected);
        }
        finally
        {
            await RestoreConfig(client);
        }
    }

    [Theory]
    [InlineData("/SecondOptionsConcrete")]
    [InlineData("/SecondOptionsInterface")]
    public async Task GetReturnsOriginalSecondDataWhenDataUpdatedForOptionsUsage(string url)
    {
        using var client = _factory.CreateClient();

        try
        {
            var firstExpected = await GetConfig();

            var firstActual = await GetData<SecondConfig>(client, url);

            firstActual.Should().BeEquivalentTo(firstExpected.First.Second);

            var secondExpected = await UpdateConfig();

            await Task.Delay(2000, TestContext.Current.CancellationToken);

            var secondActual = await GetData<SecondConfig>(client, url);

            firstActual.Should().BeEquivalentTo(secondActual);
            secondActual.Should().NotBeEquivalentTo(secondExpected.First.Second);
        }
        finally
        {
            await RestoreConfig(client);
        }
    }

    [Theory]
    [InlineData("/ThirdOptionsConcrete")]
    [InlineData("/ThirdOptionsInterface")]
    public async Task GetReturnsOriginalThirdDataWhenDataUpdatedForOptionsUsage(string url)
    {
        using var client = _factory.CreateClient();

        try
        {
            var firstExpected = await GetConfig();

            var firstActual = await GetData<ThirdConfig>(client, url);

            firstActual.Should().BeEquivalentTo(firstExpected.First.Second.Third);

            var secondExpected = await UpdateConfig();

            await Task.Delay(2000, TestContext.Current.CancellationToken);

            var secondActual = await GetData<ThirdConfig>(client, url);

            firstActual.Should().BeEquivalentTo(secondActual);
            secondActual.Should().NotBeEquivalentTo(secondExpected.First.Second.Third);
        }
        finally
        {
            await RestoreConfig(client);
        }
    }

    [Theory]
    [InlineData("/FirstConcrete")]
    [InlineData("/FirstSnapshotConcrete")]
    [InlineData("/FirstMonitorConcrete")]
    [InlineData("/FirstInterface")]
    [InlineData("/FirstSnapshotInterface")]
    [InlineData("/FirstMonitorInterface")]
    public async Task GetReturnsUpdatedFirst(string url)
    {
        using var client = _factory.CreateClient();

        try
        {
            var firstExpected = await GetConfig();

            var firstActual = await GetData<FirstConfig>(client, url);

            firstActual.Should().BeEquivalentTo(firstExpected.First);

            var secondExpected = await UpdateConfig();

            var secondActual =
                await WaitForUpdatedData<FirstConfig>(client, url,
                    x => x.FirstValue == secondExpected.First.FirstValue);

            firstActual.Should().NotBeEquivalentTo(secondActual);
            secondActual.Should().BeEquivalentTo(secondExpected.First);
        }
        finally
        {
            await RestoreConfig(client);
        }
    }

    [Theory]
    [InlineData("/SecondConcrete")]
    [InlineData("/SecondSnapshotConcrete")]
    [InlineData("/SecondMonitorConcrete")]
    [InlineData("/SecondInterface")]
    [InlineData("/SecondSnapshotInterface")]
    [InlineData("/SecondMonitorInterface")]
    public async Task GetReturnsUpdatedSecond(string url)
    {
        using var client = _factory.CreateClient();

        try
        {
            var firstExpected = await GetConfig();

            var firstActual = await GetData<SecondConfig>(client, url);

            firstActual.Should().BeEquivalentTo(firstExpected.First.Second);

            var secondExpected = await UpdateConfig();

            var secondActual =
                await WaitForUpdatedData<SecondConfig>(client, url,
                    x => x.SecondValue == secondExpected.First.Second.SecondValue
                         && x.MoreValues.Count == secondExpected.First.Second.MoreValues.Count);

            firstActual.Should().NotBeEquivalentTo(secondActual);
            secondActual.Should().BeEquivalentTo(secondExpected.First.Second);
        }
        finally
        {
            await RestoreConfig(client);
        }
    }

    [Theory]
    [InlineData("/ThirdConcrete")]
    [InlineData("/ThirdSnapshotConcrete")]
    [InlineData("/ThirdMonitorConcrete")]
    [InlineData("/ThirdInterface")]
    [InlineData("/ThirdSnapshotInterface")]
    [InlineData("/ThirdMonitorInterface")]
    public async Task GetReturnsUpdatedThird(string url)
    {
        using var client = _factory.CreateClient();

        try
        {
            var firstExpected = await GetConfig();

            var firstActual = await GetData<ThirdConfig>(client, url);

            firstActual.Should().BeEquivalentTo(firstExpected.First.Second.Third);

            var secondExpected = await UpdateConfig();

            var secondActual =
                await WaitForUpdatedData<ThirdConfig>(client, url,
                    x => x.ThirdValue == secondExpected.First.Second.Third.ThirdValue);

            firstActual.Should().NotBeEquivalentTo(secondActual);
            secondActual.Should().BeEquivalentTo(secondExpected.First.Second.Third);
        }
        finally
        {
            await RestoreConfig(client);
        }
    }

    [Fact]
    public async Task UpdateFirstValueLogsPropertyChange()
    {
        using var client = _factory.CreateClient();

        try
        {
            await GetConfig();

            var logCountBefore = _factory.LogCapture.Count;

            await UpdateConfigProperty("FirstValue", "updated-first-value");

            await WaitForUpdatedData<FirstConfig>(client, "/FirstMonitorConcrete",
                x => x.FirstValue == "updated-first-value");

            var newEntries = _factory.LogCapture.GetEntriesSince(logCountBefore);

            // The property change should be logged with the old and new values.
            newEntries.Should().Contain(x =>
                x.EventId.Id == 5000
                && x.Category == "WebTestHost.FirstConfig"
                && x.Message.Contains("FirstValue")
                && x.Message.Contains("This is the first value")
                && x.Message.Contains("updated-first-value"));

            // The overall config updated message should be logged.
            newEntries.Should().Contain(x =>
                x.EventId.Id == 5001
                && x.Category == "WebTestHost.FirstConfig");
        }
        finally
        {
            await RestoreConfig(client);
        }
    }

    [Fact]
    public async Task UpdateSecondValueLogsPropertyChange()
    {
        using var client = _factory.CreateClient();

        try
        {
            await GetConfig();

            var logCountBefore = _factory.LogCapture.Count;

            await UpdateConfigProperty("SecondValue", "updated-second-value");

            await WaitForUpdatedData<SecondConfig>(client, "/SecondMonitorConcrete",
                x => x.SecondValue == "updated-second-value");

            var newEntries = _factory.LogCapture.GetEntriesSince(logCountBefore);

            newEntries.Should().Contain(x =>
                x.EventId.Id == 5000
                && x.Category == "WebTestHost.SecondConfig"
                && x.Message.Contains("SecondValue")
                && x.Message.Contains("This is the second value")
                && x.Message.Contains("updated-second-value"));

            newEntries.Should().Contain(x =>
                x.EventId.Id == 5001
                && x.Category == "WebTestHost.SecondConfig");
        }
        finally
        {
            await RestoreConfig(client);
        }
    }

    [Fact]
    public async Task UpdateThirdValueLogsPropertyChange()
    {
        using var client = _factory.CreateClient();

        try
        {
            await GetConfig();

            var logCountBefore = _factory.LogCapture.Count;

            await UpdateConfigProperty("ThirdValue", "updated-third-value");

            await WaitForUpdatedData<ThirdConfig>(client, "/ThirdMonitorConcrete",
                x => x.ThirdValue == "updated-third-value");

            var newEntries = _factory.LogCapture.GetEntriesSince(logCountBefore);

            newEntries.Should().Contain(x =>
                x.EventId.Id == 5000
                && x.Category == "WebTestHost.ThirdConfig"
                && x.Message.Contains("ThirdValue")
                && x.Message.Contains("This is the third value")
                && x.Message.Contains("updated-third-value"));

            newEntries.Should().Contain(x =>
                x.EventId.Id == 5001
                && x.Category == "WebTestHost.ThirdConfig");
        }
        finally
        {
            await RestoreConfig(client);
        }
    }

    [Fact]
    public async Task UpdateTimeoutLogsValueTypeChange()
    {
        using var client = _factory.CreateClient();

        try
        {
            await GetConfig();

            var logCountBefore = _factory.LogCapture.Count;

            await UpdateConfigProperty("TimeoutInSeconds", 90);

            await WaitForUpdatedData<ThirdConfig>(client, "/ThirdMonitorConcrete",
                x => x.TimeoutInSeconds == 90);

            var newEntries = _factory.LogCapture.GetEntriesSince(logCountBefore);

            // The integer property change should log the old and new values.
            newEntries.Should().Contain(x =>
                x.EventId.Id == 5000
                && x.Category == "WebTestHost.ThirdConfig"
                && x.Message.Contains("TimeoutInSeconds")
                && x.Message.Contains("30")
                && x.Message.Contains("90"));

            newEntries.Should().Contain(x =>
                x.EventId.Id == 5001
                && x.Category == "WebTestHost.ThirdConfig");
        }
        finally
        {
            await RestoreConfig(client);
        }
    }

    [Fact]
    public async Task UpdateCollectionLogsCountChange()
    {
        using var client = _factory.CreateClient();

        try
        {
            await GetConfig();

            var logCountBefore = _factory.LogCapture.Count;

            // The original config has no MoreValues entries. Add some to trigger a count change.
            await UpdateConfigValues("MoreValues", new[] { "value-a", "value-b" });

            await WaitForUpdatedData<SecondConfig>(client, "/SecondMonitorConcrete",
                x => x.MoreValues.Count == 2);

            var newEntries = _factory.LogCapture.GetEntriesSince(logCountBefore);

            // The collection change should log the entry count difference.
            newEntries.Should().Contain(x =>
                x.EventId.Id == 5000
                && x.Category == "WebTestHost.SecondConfig"
                && x.Message.Contains("MoreValues")
                && x.Message.Contains("entries"));
        }
        finally
        {
            await RestoreConfig(client);
        }
    }

    [Fact]
    public async Task UpdateOnlyFirstValueDoesNotLogSecondOrThirdChanges()
    {
        using var client = _factory.CreateClient();

        try
        {
            await GetConfig();

            var logCountBefore = _factory.LogCapture.Count;

            await UpdateConfigProperty("FirstValue", "only-first-changed");

            await WaitForUpdatedData<FirstConfig>(client, "/FirstMonitorConcrete",
                x => x.FirstValue == "only-first-changed");

            var newEntries = _factory.LogCapture.GetEntriesSince(logCountBefore);

            // FirstConfig should be logged as updated.
            newEntries.Should().Contain(x =>
                x.EventId.Id == 5001
                && x.Category == "WebTestHost.FirstConfig");

            // SecondConfig should NOT be logged as updated because its values did not change.
            newEntries.Should().NotContain(x =>
                x.EventId.Id == 5001
                && x.Category == "WebTestHost.SecondConfig");

            // ThirdConfig should NOT be logged as updated because its values did not change.
            newEntries.Should().NotContain(x =>
                x.EventId.Id == 5001
                && x.Category == "WebTestHost.ThirdConfig");
        }
        finally
        {
            await RestoreConfig(client);
        }
    }

    private async Task<RootConfig> GetConfig()
    {
        var data = await File.ReadAllTextAsync(_factory.ConfigPath).ConfigureAwait(false);

        _output.WriteLine("Disk config: " + data);

        var config = JsonConvert.DeserializeObject<RootConfig>(data)!;

        if (_originalData == null)
        {
            _originalData = data;
            _originalConfig = config;
        }

        return config;
    }

    private async Task<T> GetData<T>(HttpClient client, string url)
    {
        var response = await client.GetAsync(url).ConfigureAwait(false);

        response.EnsureSuccessStatusCode(); // Status Code 200-299

        var data = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

        _output.WriteLine(url + ": " + data);

        var actual = JsonConvert.DeserializeObject<T>(data);

        actual.Should().NotBeNull();

        return actual!;
    }

    private async Task RestoreConfig(HttpClient client)
    {
        if (string.IsNullOrWhiteSpace(_originalData) == false
            && _originalConfig != null)
        {
            // Check if FirstValue was modified by this test. If it was, a simple write-and-wait is
            // sufficient because the predicate will detect the transition back to the original value.
            var current = await GetData<FirstConfig>(client, "/FirstMonitorConcrete").ConfigureAwait(false);
            var firstValueChanged = current.FirstValue != _originalConfig.First.FirstValue;

            if (firstValueChanged)
            {
                await File.WriteAllTextAsync(_factory.ConfigPath, _originalData).ConfigureAwait(false);

                await WaitForUpdatedData<FirstConfig>(client, "/FirstMonitorConcrete",
                    x => x.FirstValue == _originalConfig.First.FirstValue).ConfigureAwait(false);
            }
            else
            {
                // The targeted update did not change FirstValue so the simple predicate would be true
                // immediately. Force a detectable intermediate change so we can confirm the file watcher
                // fired and all config types reloaded.
                var marker = "__restore_marker_" + Guid.NewGuid().ToString("N");
                var markerData = _originalData.Replace(_originalConfig.First.FirstValue, marker);

                await File.WriteAllTextAsync(_factory.ConfigPath, markerData).ConfigureAwait(false);

                await WaitForUpdatedData<FirstConfig>(client, "/FirstMonitorConcrete",
                    x => x.FirstValue == marker).ConfigureAwait(false);

                await File.WriteAllTextAsync(_factory.ConfigPath, _originalData).ConfigureAwait(false);

                await WaitForUpdatedData<FirstConfig>(client, "/FirstMonitorConcrete",
                    x => x.FirstValue == _originalConfig.First.FirstValue).ConfigureAwait(false);
            }
        }
    }

    private async Task<RootConfig> UpdateConfig()
    {
        var newConfig = Model.Create<RootConfig>();

        // Keep TimeoutInSeconds within the [Range(10, 120)] on ThirdConfig so the reload passes validation.
        newConfig.First.Second.Third.TimeoutInSeconds = 60;

        var data = JsonConvert.SerializeObject(newConfig);

        _output.WriteLine("Updated disk config: " + data);

        await File.WriteAllTextAsync(_factory.ConfigPath, data).ConfigureAwait(false);

        await Task.Delay(1000).ConfigureAwait(false);

        return newConfig;
    }

    private async Task<T> WaitForUpdatedData<T>(HttpClient client, string url, Predicate<T> predicate)
    {
        var timestamp = Stopwatch.StartNew();
        var maxTime = TimeSpan.FromSeconds(10);
        T data;

        do
        {
            if (timestamp.Elapsed > maxTime)
            {
                throw new TimeoutException();
            }

            _output.WriteLine("Waiting for data change " + timestamp.ElapsedMilliseconds);

            await Task.Delay(100).ConfigureAwait(false);

            data = await GetData<T>(client, url).ConfigureAwait(false);
        } while (predicate(data) == false);

        return data;
    }

    private async Task UpdateConfigProperty(string propertyName, object newValue)
    {
        var data = await File.ReadAllTextAsync(_factory.ConfigPath).ConfigureAwait(false);

        var config = Newtonsoft.Json.Linq.JObject.Parse(data);

        var token = config.SelectToken("$.." + propertyName);

        if (token == null)
        {
            throw new InvalidOperationException($"Property '{propertyName}' not found in config JSON.");
        }

        token.Replace(Newtonsoft.Json.Linq.JToken.FromObject(newValue));

        var updatedData = config.ToString(Formatting.Indented);

        _output.WriteLine("Updated disk config: " + updatedData);

        await File.WriteAllTextAsync(_factory.ConfigPath, updatedData).ConfigureAwait(false);

        await Task.Delay(1000).ConfigureAwait(false);
    }

    private async Task UpdateConfigValues(string propertyName, string[] values)
    {
        var data = await File.ReadAllTextAsync(_factory.ConfigPath).ConfigureAwait(false);

        var config = Newtonsoft.Json.Linq.JObject.Parse(data);

        var token = config.SelectToken("$.." + propertyName);

        if (token != null)
        {
            token.Replace(new Newtonsoft.Json.Linq.JArray(values));
        }
        else
        {
            // The property doesn't exist in the JSON yet (e.g. MoreValues is not in the initial config).
            // Find the parent object and add it.
            var second = config.SelectToken("$..SecondValue")?.Parent?.Parent;
            second?.Last?.AddAfterSelf(
                new Newtonsoft.Json.Linq.JProperty(propertyName,
                    new Newtonsoft.Json.Linq.JArray(values)));
        }

        var updatedData = config.ToString(Formatting.Indented);

        _output.WriteLine("Updated disk config: " + updatedData);

        await File.WriteAllTextAsync(_factory.ConfigPath, updatedData).ConfigureAwait(false);

        await Task.Delay(1000).ConfigureAwait(false);
    }
}