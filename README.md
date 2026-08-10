# Introduction

The **Neovolve.Configuration.DependencyInjection** NuGet package provides `IHostApplicationBuilder`, `IHostBuilder` and `IServiceCollection` extension methods for registering strong typed configuration bindings as services. It supports registration of nested configuration types and hot reload support.

[![GitHub license](https://img.shields.io/badge/License-MIT-blue.svg)](https://github.com/roryprimrose/Neovolve.Configuration.DependencyInjection/blob/master/LICENSE)&nbsp;&nbsp;&nbsp;[![Nuget](https://img.shields.io/nuget/v/Neovolve.Configuration.DependencyInjection.svg)&nbsp;&nbsp;&nbsp;![Nuget](https://img.shields.io/nuget/dt/Neovolve.Configuration.DependencyInjection.svg)](https://www.nuget.org/packages/Neovolve.Configuration.DependencyInjection)

[![Actions Status](https://github.com/roryprimrose/Neovolve.Configuration.DependencyInjection/workflows/CI/badge.svg)](https://github.com/roryprimrose/Neovolve.Configuration.DependencyInjection/actions)

# Contents

- [Installation](#installation)
- [Usage](#usage)
- [Hot reload support](#hot-reload-support)
  - [Configuration types must be mutable classes to hot reload](#configuration-types-must-be-mutable-classes-to-hot-reload)
- [Configuration validation](#configuration-validation)
  - [Fail on start](#fail-on-start)
  - [Validation on hot reload](#validation-on-hot-reload)
- [Options](#options)
- [Log event IDs and names](#log-event-ids-and-names)
- [Custom change reporters](#custom-change-reporters)
- [Source generator](#source-generator)
  - [Excluding properties and types](#excluding-properties-and-types)
- [Recommendations](#recommendations)
  - [Use read-only interface definitions for configuration types](#use-read-only-interface-definitions-for-configuration-types)
  - [Collection properties must be settable on the class to hot reload](#collection-properties-must-be-settable-on-the-class-to-hot-reload)
  - [Properties for child configuration types should be classes](#properties-for-child-configuration-types-should-be-classes)
  - [Avoid resolving the root config service](#avoid-resolving-the-root-config-service)

# Installation

The package can be installed from NuGet using 

```powershell
Install-Package Neovolve.Configuration.DependencyInjection
```

# Usage
This package requires that the application bootstrapping provide a root configuration class that matches the configuration structure that the application uses. The root type is a single central binding point that ties the configuration graph together; it is not intended to be injected or validated directly (see [Avoid resolving the root config service](#avoid-resolving-the-root-config-service)). The child types under the root are what applications inject and what validation applies to. `ConfigureWith<T>` is intended to be called once for the single application root; registering more than one root is not supported.

The `ConfigureWith<T>` extension method registers the configuration type, all nested configuration types and all interfaces found as services in the host application. It will also ensure that `IOptions<>`, `IOptionsSnapshot<>` and `IOptionsMonitor<>` types are registered with the class types found under the root config type as well as all their interfaces.

Each configuration type under the root is injected as a single instance resolved by its type. If the same configuration type appears at more than one path in the graph (for example two `EndpointConfig` properties bound to different sections), all of those occurrences resolve to the same injected instance rather than to independent per-path values.

For example consider the following nested configuration type structure:

```csharp

public interface IRootConfig
{
    string RootValue { get; }
}

public class RootConfig : IRootConfig
{
    public FirstConfig First { get; set; } = new();
    public string RootValue { get; set; } = string.Empty;
}

public interface IFirstConfig
{
    string FirstValue { get; }
}

public class FirstConfig : IFirstConfig
{
    public string FirstValue { get; set; } = string.Empty;
    public SecondConfig Second { get; set; } = new();
}

public interface ISecondConfig
{
    string SecondValue { get; }
}

public class SecondConfig : ISecondConfig
{
    public string SecondValue { get; set; } = string.Empty;
    public ThirdConfig Third { get; set; } = new();
}

public interface IThirdConfig
{
    string ThirdValue { get; }
    TimeSpan Timeout { get; }
}

public class ThirdConfig : IThirdConfig
{
    public int TimeoutInSeconds { get; set; } = 123;

    public TimeSpan Timeout => TimeSpan.FromSeconds(TimeoutInSeconds);

    public string ThirdValue { get; set; } = string.Empty;
}
```

The json configuration source for this data could be something like the following.

```json
{
  "RootValue": "This is the root value",
  "First": {
    "Second": {
      "Third": {
        "ThirdValue": "This is the third value",
        "TimeoutInSeconds":  123
      },
      "SecondValue": "This is the second value"
    },
    "FirstValue": "This is the first value"
  }
}
```

For an ASP.Net system, this would be registered like the following:

```csharp
var builder = WebApplication.CreateBuilder(args);

// Register all configuration types
builder.ConfigureWith<RootConfig>();
```

For other platforms, such as console applications, the host application builder is registered like the following:

```csharp
var builder = Host.CreateApplicationBuilder();

builder.ConfigureWith<RootConfig>();
```

Using `IHostApplicationBuilder` (returned by `WebApplication.CreateBuilder()` and `Host.CreateApplicationBuilder()`) is the recommended way to use this library. The classic `IHostBuilder` is also supported for applications still using `Host.CreateDefaultBuilder()`:

```csharp
var builder = Host.CreateDefaultBuilder()
    .ConfigureWith<RootConfig>();
```

For scenarios that work directly with an `IServiceCollection` and an `IConfiguration`, an equivalent overload is available. The host builder extension methods are thin wrappers over these.

```csharp
builder.Services.ConfigureWith<RootConfig>(builder.Configuration);
```

Given the above example, the following services would be registered with the host application:

| Type | IOptions&lt;T&gt; | IOptionsSnapshot&lt;T&gt; | IOptionsMonitor&lt;T&gt; | Supports hot reload |
|-|-|-|-|-|
| RootConfig | No | No | No | No |
| IRootConfig | No | No | No | No |
| FirstConfig | Yes | Yes | Yes | Yes, except for IOptions&lt;FirstConfig&gt; |
| IFirstConfig | Yes | Yes | Yes | Yes, except for IOptions&lt;IFirstConfig&gt; |
| SecondConfig | Yes | Yes | Yes | Yes, except for IOptions&lt;SecondConfig&gt; |
| ISecondConfig | Yes | Yes | Yes | Yes, except for IOptions&lt;ISecondConfig&gt; |
| ThirdConfig | Yes | Yes | Yes | Yes, except for IOptions&lt;ThirdConfig&gt; |
| IThirdConfig | Yes | Yes | Yes | Yes, except for IOptions&lt;IThirdConfig&gt; |

See [Options pattern in .NET -> Options interfaces](https://learn.microsoft.com/en-us/dotnet/core/extensions/options#options-interfaces) for more information on the `IOptions<>`, `IOptionsSnapshot<>` and `IOptionsMonitor<>` types.

# Hot reload support
The options binding system in .NET Core supports hot reload of configuration data which is implemented by some configuration providers like the providers for json and ini files. This is typically done by watching the configuration source for changes and then reloading the configuration data. This is useful for scenarios where configuration data is stored in a file and the application needs to react to changes in the file without needing to restart the application. This support is provided by the `IOptionsSnapshot<>` and `IOptionsMonitor<>` services.

One of the benefits of this package is that it supports hot reloading of injected raw configuration services by default. A raw type is a configuration class and its defined interfaces that are found under the root configuration type. In this definition, a raw type is anything other than `IOptions<>`, `IOptionsSnapshot<>` or `IOptionsMonitor<>`. 

In the above configuration example, the raw types that support hot reloading are:
- IFirstConfig
- FirstConfig
- ISecondConfig
- SecondConfig
- IThirdConfig
- ThirdConfig

This package detects when a configuration change has occurred by watching `IOptionsMonitor<>.OnChange` on all configuration services registered under the root configuration type. The package then updates the existing raw type in memory which works because the raw types are registered as singleton services. This allows the application class to receive updated configuration data at runtime by injecting a `T` configuration class/interface without needing to use `IOptionsMonitor<T>` or `IOptionsSnapshot<T>`. Logging is provided as the mechanism for recording that an injected raw type has been updated.

The reason to use `IOptionsMonitor<>` instead of the raw type is when the application class wants to hook into the `IOptionsMonitor.OnChange` method itself to run some custom code when the configuration changes.

The hot reload support for raw configuration types can be disabled by setting the `ReloadInjectedRawTypes` option to `false` in the `ConfigureWith<T>` overload.

## Configuration types must be mutable classes to hot reload
Hot reload works by updating the existing singleton instance of a configuration type in place when the configuration changes. That requires the type to be a reference type with writable properties. Two kinds of configuration type cannot be hot reloaded:

- **Value types** (`struct` and `record struct`). A struct is copied when it is injected, so updating the registered instance would not reach the copies already handed to application classes. Struct configuration types are bound and registered once as a snapshot of the configuration at startup, and they do not receive later updates.
- **Reference types with no writable properties** (for example a positional `record` whose properties are all `init`-only). There is nowhere to write the updated values, so the injected instance keeps its startup values.

The source generator reports these cases at compile time as warning **NCDI001** so the limitation is visible where the type is declared rather than failing silently at runtime. The warning also reports the root configuration type and the configuration path the offending type is bound at (for example `Service:Endpoint`), so a type buried deep in a complex configuration graph can be traced back to where it is referenced. The accompanying code fix converts a `struct` (or `record struct`) configuration type into a class so it can hot reload. For a record with no writable properties, add settable properties or convert it to a mutable class.

If a one-time snapshot is the intended behaviour for a given type, suppress the warning for that type:

```csharp
[System.Diagnostics.CodeAnalysis.SuppressMessage("Neovolve.Configuration", "NCDI001", Justification = "Snapshot binding is intended for this type.")]
public struct StartupOnlySettings
{
    public string Name { get; set; }
}
```

The warning can also be disabled project-wide with `<NoWarn>$(NoWarn);NCDI001</NoWarn>`.

# Configuration validation
`ConfigureWith<T>` enforces validation on the configuration graph so invalid configuration is rejected rather than silently bound. Validation runs through the standard options validation pipeline, so every validation source that produces an `IValidateOptions<T>` participates:

- **Data annotation attributes** (`[Range]`, `[Required]`, `[StringLength]`, and so on) on configuration properties are validated automatically. Each child configuration type is bound with `ValidateDataAnnotations()`, and the root type and any struct types are validated with their data annotation attributes as they are bound.
- **Source generated validators** declared with `[OptionsValidator]` on a partial `IValidateOptions<T>` implementation. This keeps validation reflection free and AOT friendly. Register the validator as `IValidateOptions<T>` so the library picks it up.
- **Custom validators** registered as `IValidateOptions<T>` for rules that cannot be expressed as attributes.

Custom and source generated `IValidateOptions<T>` validators run for class configuration types, which flow through the options pipeline. Struct (value type) configuration types bypass the options pipeline and are bound once at startup, so they are validated with their data annotation attributes only; register class types where custom validation rules are required.

```csharp
public class ThirdConfig : IThirdConfig
{
    [Range(5, 120)]
    public int TimeoutInSeconds { get; set; } = 30;

    public TimeSpan Timeout => TimeSpan.FromSeconds(TimeoutInSeconds);
}
```

## Fail on start
Invalid configuration fails fast at application startup. Child types are validated through `ValidateOnStart()`, while the root and struct configuration types are validated as they are bound. A failure throws an `OptionsValidationException` so the host does not start with invalid configuration.

## Validation on hot reload
When a configuration change is detected, the reloaded values for each configuration type are validated before being applied to that type's injected raw instance. Validation and application are scoped to a single configuration type: if a type fails validation, that type's change is rejected as a whole, the failure is logged and its previously valid configuration is retained, so a single invalid value never produces a fragmented update within that type where some properties change and others do not. Each configuration type under the root is validated and applied independently, so a reload that changes several types applies each type's changes separately rather than as one atomic graph-wide transaction. A reload that passes validation is applied as normal.

To supply your own validation behaviour, register a custom `IConfigValidator` before calling `ConfigureWith<T>`; the default implementation runs the registered `IValidateOptions<T>` validators.

# Options
The following are the default options that `ConfigureWith<T>` uses.

| Option | Type | Default | Description |
|-|-|-|-|
| CustomLogCategory | `string` | `Neovolve.Configuration.DependencyInjection.ConfigureWith` | The custom log category used when `LogCategoryType` is `LogCategoryType.Custom` |
| LogCategoryType | `LogCategoryType` | `LogCategoryType.TargetType` | The log category to use when logging messages for configuration updates on raw types. Supported values are `TargetType` or `Custom`. |
| LogPropertyChangeLevel | `LogLevel` | `LogLevel.Information` | The log level to use when logging that a property on an injected raw type has been updated when `ReloadInjectedRawTypes` is `true`. |
| LogReadOnlyPropertyLevel | `LogLevel` | `LogLevel.None` | The log level to use when logging that updates are detected for read-only properties on an injected raw type has been updated when `ReloadInjectedRawTypes` is `true`. |
| LogReadOnlyPropertyType | `LogReadOnlyPropertyType` | `LogReadOnlyPropertyType.ValueTypesOnly` | The types of read-only properties to log when they are updated. Supported values are `All`, `ValueTypesOnly` and `None.` |
| NestedChangeLogging | `NestedChangeLogging` | `NestedChangeLogging.Summary` | How much detail is logged when a class property or a collection of classes changes. `Summary` logs class properties independently and collections of classes as an entry count only. `Deep` also walks class properties and the elements of collections of classes, logging individual nested changes with a full property path (for example `FilterRules[0].Port`). |
| ReloadInjectedRawTypes | `bool` | `true` | Determines if raw types that are injected into the configuration system should be reloaded when the configuration changes |

These options can be set in the `ConfigureWith<T>` overload.

```csharp
var builder = Host.CreateDefaultBuilder()
    .ConfigureWith<RootConfig>(x => {
        x.CustomLogCategory = "MyCustomCategory";
        x.LogCategoryType = LogCategoryType.Custom;
        x.LogReadOnlyPropertyLevel = LogLevel.Information;
        x.LogReadOnlyPropertyType = LogReadOnlyPropertyType.All;
        x.NestedChangeLogging = NestedChangeLogging.Deep;
        x.ReloadInjectedRawTypes = false;
    });
```

# Log event IDs and names
All log events use the `Neovolve.Configuration.DependencyInjection` namespace as the event name prefix. The event name follows the pattern `Neovolve.Configuration.DependencyInjection:{Suffix}`.

| Event ID | Event Name Suffix | Level | Description |
|-|-|-|-|
| 5000 | `PropertyUpdated` | Configurable (`LogPropertyChangeLevel`) | A property value changed during hot reload. |
| 5000 | `CountUpdated` | Configurable (`LogPropertyChangeLevel`) | A collection or dictionary length changed during hot reload. |
| 5001 | `ConfigUpdated` | Information | A configuration type completed hot reload (at least one property changed). |
| 5002 | `UpdateFailed` | Error | Copying a property value failed with an exception. |
| 5002 | `ValidationFailed` | Error | A reload was rejected because validation failed. |
| 5003 | `UpdateDenied` | Configurable (`LogReadOnlyPropertyLevel`) | A read-only property was encountered during hot reload. |
| 5004 | `LogFailure` | Warning | Formatting or logging a change failed (library bug — please report). |

To exclude a property or type from the configuration graph, see [Excluding properties and types](#excluding-properties-and-types).

# Custom change reporters
The default change logging uses `ToString()` to format old and new values. For scenarios that need custom formatting — such as redacting sensitive values, formatting domain types, or suppressing changes entirely — implement `IConfigChangeReporter<T>` and register it with the service collection.

```csharp
public class ConnectionStringReporter : IConfigChangeReporter<string>
{
    public ChangeReporting Report(string propertyPath, string previousValue, string updatedValue,
        IConfigChangeWriter writer)
    {
        if (propertyPath.Contains("ConnectionString", StringComparison.OrdinalIgnoreCase))
        {
            writer.LogChange(propertyPath, "***", "***");
            return ChangeReporting.Handled;
        }

        return ChangeReporting.UseDefault;
    }
}

// Register in DI — the reporter can inject its own dependencies via the constructor.
builder.Services.AddConfigChangeReporter<string, ConnectionStringReporter>();
builder.Services.ConfigureWith<AppConfig>(builder.Configuration);
```

The `Report` method receives:
- `propertyPath` — the property name (e.g. `"ConnectionString"` or `"ApiKey"`).
- `previousValue` / `updatedValue` — the strongly typed previous and new values.
- `writer` — an `IConfigChangeWriter` used to emit the formatted log entry via `LogChange(propertyPath, previousFormatted, updatedFormatted)`.

Return `ChangeReporting.Handled` to indicate the change was handled (the log entry was emitted or intentionally suppressed). Return `ChangeReporting.UseDefault` to fall through to the default `ToString()`-based formatting.

Multiple reporters can be registered for different types. Each reporter is matched by the compile-time property type, so a reporter registered for `string` handles all `string` properties (including `string` elements of collections and dictionary values), and a reporter for `TimeSpan` handles all `TimeSpan` properties. Because reporters are resolved from DI, they can inject their own dependencies (e.g. `ILogger`, a secrets vault client, or other configuration).

A reporter can also be registered for a complex (child object) configuration type. When deep nested change logging is enabled, a registered reporter for a child type intercepts that child: return `ChangeReporting.Handled` to report the child change yourself and skip the per-property walk, or `ChangeReporting.UseDefault` to fall back to the default deep walk of the child's properties. A child object that appears or disappears (a `null` transition) is reported at the child's property path. This interception applies while a parent type walks the child in deep mode; a child type that hot reloads through its own configuration section is logged by its own value applier and its individual (scalar) property reporters, not through a child-type reporter.

# Source generator
This package includes a Roslyn source generator that runs in the project that calls `ConfigureWith<T>`. At compile time it walks the configuration type graph from each `ConfigureWith<T>` root and emits the registration code plus a strongly typed value applier for each configuration type. Each applier assigns the updated property values directly onto the injected instance, so the library applies hot reload changes without runtime reflection and without boxing value type properties on the update path. Initial binding and data annotation validation still use the framework's reflection based configuration binder; it is the change application (copying and comparing reloaded values) that is reflection free. The generator ships with the package and requires no configuration.

Because the generator knows each property's type at compile time, it also decides how a property change is logged (when change logging is enabled), without any runtime type inspection:

- Scalar values (numbers, strings, enums, and so on) are logged as `from 'old' to 'new'`.
- Collections of scalar values are logged as an entry count change, or as the individual element values that changed.
- Collections of complex types are logged only as an entry count change, because logging each element would just repeat the element type name.
- Dictionaries with scalar values are logged as an entry count change. In `Deep` mode, per-key value differences are also logged using the key's `ToString()` as the path segment (for example `Settings[ApiUrl]`).
- Dictionaries with complex values are logged as an entry count change. In `Deep` mode, per-key nested property changes are walked using the key as the path segment.
- Child configuration types are assigned but not logged at the parent, because each child type is registered and logs its own changes independently.

For example, given a `ServerConfig` with a `Name` string, a `Tags` collection of strings, a `Settings` dictionary and an `Endpoints` collection of `Endpoint` objects, a reload that renames the server, adds a tag and changes a setting logs the following in the default `Summary` mode:

```text
Configuration updated on property ServerConfig.Name from 'web-01' to 'web-02'
Configuration updated on property ServerConfig.Tags from 2 entries to 3 entries
Configuration updated on property ServerConfig.Settings from 1 entries to 2 entries
```

A change to an endpoint's port is not logged in `Summary` mode when the endpoint count is unchanged, because the elements are complex types. Setting the `NestedChangeLogging` option to `Deep` also logs the individual nested changes inside class properties, collections of classes, and dictionaries, using a full property path:

```text
Configuration updated on property ServerConfig.Endpoints[0].Port from '80' to '443'
Configuration updated on property ServerConfig.Settings[ApiUrl] from 'https://old' to 'https://new'
```

Deep logging costs more on deeper graphs and is off by default. It can also repeat a change that a registered child type already logs on its own, because both the parent (using a nested path) and the child type report it.

## Excluding properties and types
The generator always treats `IEnumerable`, `Type`, `Assembly` and `Stream` as leaf values rather than nested configuration sections. To exclude additional properties or types from the configuration graph (so they are not registered, copied or logged on hot reload), use the exclusion attributes.

Mark an individual property with `[SkipConfigProperty]`:

```csharp
using Neovolve.Configuration.DependencyInjection.Generator;

public class ServerConfig
{
    public string Name { get; set; } = string.Empty;

    [SkipConfigProperty]
    public string ComputedToken { get; set; } = string.Empty;
}
```

Mark a type with `[SkipConfigType]` to exclude it wherever it appears as a property, or list types at the assembly level:

```csharp
using Neovolve.Configuration.DependencyInjection.Generator;

[SkipConfigType]
public class DiagnosticState
{
    public string Value { get; set; } = string.Empty;
}

// or, for types declared elsewhere:
[assembly: SkipConfigType(typeof(SomeThirdPartyType))]
```

The generator also reports diagnostic **NCDI001** when a configuration type in the graph cannot be hot reloaded (see [Configuration types must be mutable classes to hot reload](#configuration-types-must-be-mutable-classes-to-hot-reload)). A code fix is included to convert a `struct` configuration type into a class. It reports diagnostic **NCDI002** for a get-only collection property that binds at startup but cannot be hot reloaded (see [Collection properties must be settable on the class to hot reload](#collection-properties-must-be-settable-on-the-class-to-hot-reload)), with code fixes that add the setter or apply `[SkipConfigProperty]`. It reports diagnostic **NCDI003** when `ConfigureWith` is called more than once in the same scope, because only a single root configuration type is supported per application; combine the configuration under one root type and call `ConfigureWith` once. A second root registration on the same service collection is also rejected at runtime with an `InvalidOperationException`.

# Recommendations

## Use read-only interface definitions for configuration types
Configuration class definitions require that properties are mutable to allow the configuration binding system to set the values. There is a risk of an application class mutating the configuration data after it is injected into a class constructor. The way to prevent unintended mutation of configuration data at runtime is to define a read-only interface for the configuration class. This will allow the configuration system to set the values but the application code will not be able to change the values.

The `ConfigureWith<T>` extension method supports this by registering any configuration interfaces found under the root configuration class.

Declare the properties as settable on the class so the configuration binder can assign the values and hot reload can update them, and expose them as get-only on the interface so application code cannot mutate the configuration after it is injected:

```csharp
public interface IServerConfig
{
    // Get-only on the interface: application code cannot change the values.
    string Name { get; }
    int Port { get; }
}

public class ServerConfig : IServerConfig
{
    // Get/set on the class: the binder assigns the values and hot reload updates them.
    public string Name { get; set; } = string.Empty;
    public int Port { get; set; }
}
```

Inject `IServerConfig` (rather than `ServerConfig`) into application classes so they get read-only access to the configuration while still receiving hot reload updates.

## Collection properties must be settable on the class to hot reload
A collection configuration property (for example `ICollection<T>`, `IList<T>`, `ISet<T>` or a concrete `List<T>`) is bound at application startup whether or not the property has a setter, because the configuration binder adds the items into the existing collection instance. This happens during startup before the instance is injected anywhere, so the in-place population is safe.

Hot reload is different. The library hot reloads by assigning the reloaded value onto the injected singleton, which is a single atomic reference assignment, so a reader sees either the whole previous value or the whole new value. A get-only collection property cannot be assigned, so the only way to update it at runtime would be to clear and refill the existing collection in place. That is not safe: application code enumerating the collection on another thread during the reload would observe a torn result or throw, because the mutation is not atomic. For this reason a get-only collection property is bound once at startup and is not hot reloaded.

This limitation applies only to the raw injected types (the configuration class and its interfaces). It does not affect `IOptionsSnapshot<T>` or `IOptionsMonitor<T>`. `IOptionsMonitor<T>` always reflects the latest configuration, and `IOptionsSnapshot<T>` binds a fresh instance once per scope (cached for the lifetime of that scope) with the collection populated from the configuration current when the scope first resolved it. If a configuration type has a get-only collection that must observe changes at runtime, either make the property settable on the class (see below) or consume the configuration through `IOptionsSnapshot<T>`/`IOptionsMonitor<T>` instead of the raw injected type.

To make a collection hot reload, declare it as a settable property (`{ get; set; }`) on the class so the reloaded collection is assigned atomically, and expose it as a get-only property on any interface so application code still cannot replace it:

```csharp
using System.Collections.Generic;
using System.Collections.ObjectModel;

public interface IRequiredDataConfig
{
    // Get-only on the interface: callers cannot replace the collection.
    ICollection<ConfiguredData> RequiredData { get; }
}

public class RequiredDataConfig : IRequiredDataConfig
{
    // Get/set on the class: hot reload assigns the reloaded collection atomically.
    public ICollection<ConfiguredData> RequiredData { get; set; } = new Collection<ConfiguredData>();
}
```

The source generator reports a get-only collection property as warning **NCDI002**. Two code fixes are offered: one adds the setter for you, and one applies `[SkipConfigProperty]` to the property. If startup-only binding is intentional and the collection does not need to hot reload, keep the get-only property and either suppress NCDI002 for it or exclude it with `[SkipConfigProperty]`.

## Properties for child configuration types should be classes
Assuming that any configuration interfaces hide unnecessary child configuration types, all properties that represent child configuration types should be defined as their classes rather than interfaces on the parent configuration class. The `ConfigureWith<T>` extension method walks the type hierarchy from the root configuration type at compile time using a source generator, finding and recursing through all the properties.

For example, if the `First` property on `RootConfig` above was defined as `IFirstConfig` rather than `FirstConfig` then the `Second` property on `FirstConfig` would not be found and registered as a service. This is because the `IFirstConfig` does not define the `Second` property but `FirstConfig` does.

## Avoid resolving the root config service

The root configuration type provided to `ConfigureWith<T>` is registered as a service of `T` however using this service would typically break [Law of Demeter](https://en.wikipedia.org/wiki/Law_of_Demeter) in the application. Additionally, `ConfigureWith<T>` overrides the `IOptions<T>`, `IOptionsSnapshot<T>` and `IOptionsMonitor<T>` registrations for the root config so that resolving them returns `null`, because those services do not support hot reload. If you really do need to resolve root level configuration then use an interface like `IRootConfig` in the example above. In this case, hot reloaded data will still not be available on these services.
