namespace Neovolve.Configuration.DependencyInjection.UnitTests
{
    using FluentAssertions;
    using ModelBuilder;
    using Neovolve.Configuration.DependencyInjection.UnitTests.Models;

    public class MonitorProxyTests
    {
        [Fact]
        public void CurrentValueReturnsFromSource()
        {
            var expected = Model.Create<SimpleType>();

            var source = new WrapperMonitor<SimpleType>(expected);

            var sut = new MonitorProxy<SimpleType, ISimpleType>(source);

            var actual = sut.CurrentValue;

            actual.Should().Be(expected);
        }

        [Fact]
        public void GetReturnsValueFromSourceValue()
        {
            var name = Guid.NewGuid().ToString();
            var expected = Model.Create<SimpleType>();

            var source = new WrapperMonitor<SimpleType>(expected);

            var sut = new MonitorProxy<SimpleType, ISimpleType>(source);

            var actual = sut.Get(name);

            actual.Should().Be(expected);
        }

        [Fact]
        public void OnChangeRegistersListenerForConfigChangedEvent()
        {
            var name = Guid.NewGuid().ToString();
            var expected = Model.Create<SimpleType>();
            var updatedConfig = Model.Create<SimpleType>();
            var listenerTriggered = false;

            var source = new WrapperMonitor<SimpleType>(expected);

            var sut = new MonitorProxy<SimpleType, ISimpleType>(source);

            using var actual = sut.OnChange((config, updatedName) =>
            {
                config.Should().Be(updatedConfig);
                updatedName.Should().Be(name);
                listenerTriggered = true;
            });

            source.UpdateConfig(updatedConfig, name);

            listenerTriggered.Should().BeTrue();
        }

        [Fact]
        public void OnChangeDisposableStopsNotifications()
        {
            var name = Guid.NewGuid().ToString();
            var expected = Model.Create<SimpleType>();
            var callCount = 0;

            var source = new WrapperMonitor<SimpleType>(expected);

            var sut = new MonitorProxy<SimpleType, ISimpleType>(source);

            var disposable = sut.OnChange((_, _) => { callCount++; });

            source.UpdateConfig(Model.Create<SimpleType>(), name);
            callCount.Should().Be(1);

            disposable.Dispose();

            source.UpdateConfig(Model.Create<SimpleType>(), name);
            callCount.Should().Be(1); // No further notifications after dispose
        }
    }
}