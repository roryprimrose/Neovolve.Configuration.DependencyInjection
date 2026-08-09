namespace Neovolve.Configuration.DependencyInjection.UnitTests.Models
{
    using System.Collections.ObjectModel;
    using System.Diagnostics.CodeAnalysis;
    using Neovolve.Configuration.DependencyInjection.Generator;

    internal class EmptyClass
    {
    }

    [SuppressMessage("ReSharper", "AutoPropertyCanBeMadeGetOnly.Local")]
    internal class GetExceptionType
    {
        private string _second = Guid.NewGuid().ToString();
        public string First { get; set; } = Guid.NewGuid().ToString();

        public string Second { get => throw new InvalidOperationException(); set => _second = value; }

        public string Third { get; set; } = Guid.NewGuid().ToString();
    }

    internal class InheritedType : SimpleType
    {
        public Guid Other { get; set; }
    }

    internal class NestedRecords
    {
        public ChildRecord? First { get; set; }
        public ChildRecord? Second { get; set; }
    }

    internal class NestedType
    {
        public InheritedType Child { get; set; } = new();
        public int Something { get; set; }
    }

    [SuppressMessage("ReSharper", "AutoPropertyCanBeMadeGetOnly.Local")]
    internal class PrivateSetType : ISimpleType
    {
        public string? First { get; set; } = Guid.NewGuid().ToString();
        public string? Second { get; private set; } = Guid.NewGuid().ToString();
        public string? Third { get; set; } = Guid.NewGuid().ToString();
    }

    internal interface ISimpleType
    {
        string? First { get; }
        string? Second { get; }
        string? Third { get; }
    }

    internal class ReadOnlyType<T>
    {
        public ReadOnlyType(T value)
        {
            Value = value;
        }

        public T Value { get; }
    }

    [SuppressMessage("ReSharper", "AutoPropertyCanBeMadeGetOnly.Local")]
    internal class ReadOnlyType : ISimpleType
    {
        public string? First { get; set; } = Guid.NewGuid().ToString();
        public string? Second { get; } = Guid.NewGuid().ToString();
        public string? Third { get; set; } = Guid.NewGuid().ToString();
    }

    [SuppressMessage("ReSharper", "AutoPropertyCanBeMadeGetOnly.Local")]
    internal class SetExceptionType
    {
        private readonly string _second = Guid.NewGuid().ToString();
        public string First { get; set; } = Guid.NewGuid().ToString();

        public string Second { get => _second; set => throw new InvalidOperationException(); }

        public string Third { get; set; } = Guid.NewGuid().ToString();
    }

    internal class SimpleType : ISimpleType
    {
        public string? First { get; set; }
        public string? Second { get; set; }
        public string? Third { get; set; }
    }

    internal class ValueOnlyType
    {
        public int Number { get; set; }
    }

    internal class DeepItem
    {
        public string Value { get; set; } = string.Empty;
    }

    internal class DeepRoot
    {
        public Collection<DeepItem> Items { get; set; } = new();
    }

    internal class SkipPropertyType
    {
        public string Kept { get; set; } = string.Empty;

        [SkipConfigProperty]
        public string Ignored { get; set; } = string.Empty;
    }

    internal record ChildRecord(string Name, int Start, bool End);

    internal class DictionaryScalarType
    {
        public Dictionary<string, string> Tags { get; set; } = new();
    }

    internal class DictionaryComplexType
    {
        public Dictionary<string, DeepItem> Endpoints { get; set; } = new();
    }

    /// <summary>
    ///     A type that is deliberately NOT listed in [GenerateConfigAccessors] so it has no generated registrar.
    ///     Used to test the InvalidOperationException path in ConfigureWith.
    /// </summary>
    internal class TypeWithNoRegistrar
    {
        public string Name { get; set; } = string.Empty;
    }
}