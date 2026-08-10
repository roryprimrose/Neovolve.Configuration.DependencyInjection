namespace Neovolve.Configuration.DependencyInjection
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.ComponentModel;

    /// <summary>
    ///     The <see cref="IConfigChangeTracker" /> interface defines the operations a generated
    ///     <see cref="Generator.IConfigValueApplier{T}" /> uses to report configuration changes, read only properties and copy
    ///     failures while applying updated configuration values.
    /// </summary>
    /// <remarks>
    ///     A context instance is created for a single <c>UpdateConfig</c> call and carries the target type and logging
    ///     policy. The generated applier classifies each property at compile time and calls the matching report method, so
    ///     no runtime type inspection or boxing of value types is required. This type is infrastructure for generated code
    ///     and is not intended to be used directly from application code.
    /// </remarks>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public interface IConfigChangeTracker
    {
        /// <summary>
        ///     Gets a value indicating whether nested property changes should be logged with a full property path.
        /// </summary>
        /// <returns><c>true</c> if nested changes should be logged; otherwise <c>false</c>.</returns>
        /// <remarks>
        ///     Generated code checks this before walking class properties and collections of classes, so the deeper change
        ///     detection only runs when it is enabled.
        /// </remarks>
        bool LogNestedChanges { get; }

        /// <summary>
        ///     Reports a scalar property whose value may have changed and logs the difference when change logging is
        ///     enabled.
        /// </summary>
        /// <typeparam name="TValue">The compile time type of the property value.</typeparam>
        /// <param name="propertyPath">The name of the property.</param>
        /// <param name="previousValue">The value before the update.</param>
        /// <param name="updatedValue">The value after the update.</param>
        /// <returns><c>true</c> if a change was detected (logged when change logging is enabled); otherwise <c>false</c>.</returns>
        /// <remarks>
        ///     The method is generic so value types are compared and formatted without boxing.
        /// </remarks>
        bool ReportValue<TValue>(string propertyPath, TValue previousValue, TValue updatedValue);

        /// <summary>
        ///     Reports a complex (child object) property change through a custom <see cref="IConfigChangeReporter{T}" />
        ///     when one is registered for <typeparamref name="T" />.
        /// </summary>
        /// <typeparam name="T">The compile time type of the complex property value.</typeparam>
        /// <param name="propertyPath">The property path.</param>
        /// <param name="previousValue">The value before the update.</param>
        /// <param name="updatedValue">The value after the update.</param>
        /// <returns>
        ///     <c>true</c> if a custom reporter handled the change; otherwise <c>false</c>, in which case generated code
        ///     performs its default deep walk of the type's properties.
        /// </returns>
        bool TryReportComplex<T>(string propertyPath, T previousValue, T updatedValue);

        /// <summary>
        ///     Reports a collection of scalar values, logging an entry count change or any per-element value differences.
        /// </summary>
        /// <typeparam name="TItem">The compile time element type.</typeparam>
        /// <param name="propertyPath">The name of the property.</param>
        /// <param name="previousValues">The collection before the update.</param>
        /// <param name="updatedValues">The collection after the update.</param>
        /// <returns><c>true</c> if a change was detected (logged when change logging is enabled); otherwise <c>false</c>.</returns>
        bool ReportValues<TItem>(string propertyPath, IReadOnlyList<TItem>? previousValues,
            IReadOnlyList<TItem>? updatedValues);

        /// <summary>
        ///     Reports a collection whose elements are not scalars, logging only a change in the entry count.
        /// </summary>
        /// <param name="propertyPath">The name of the property.</param>
        /// <param name="previousValue">The collection before the update.</param>
        /// <param name="updatedValue">The collection after the update.</param>
        /// <returns><c>true</c> if a change was detected (logged when change logging is enabled); otherwise <c>false</c>.</returns>
        /// <remarks>
        ///     Per-element differences are not logged because the elements are complex types whose default formatting carries
        ///     no useful information.
        /// </remarks>
        bool ReportCount(string propertyPath, ICollection? previousValue, ICollection? updatedValue);

        /// <summary>
        ///     Reports a change in entry count for a collection or dictionary that does not implement
        ///     <see cref="ICollection" />.
        /// </summary>
        /// <param name="propertyPath">The name of the property.</param>
        /// <param name="previousCount">The number of entries before the update.</param>
        /// <param name="updatedCount">The number of entries after the update.</param>
        /// <returns><c>true</c> if a change was detected (logged when change logging is enabled); otherwise <c>false</c>.</returns>
        bool ReportCount(string propertyPath, int previousCount, int updatedCount);

        /// <summary>
        ///     Reports that a read only property cannot be updated, applying the configured read only logging policy.
        /// </summary>
        /// <param name="propertyPath">The name of the read only property.</param>
        /// <param name="isValueType"><c>true</c> if the property type is a value type or <see cref="string" />; otherwise <c>false</c>.</param>
        void ReportReadOnly(string propertyPath, bool isValueType);

        /// <summary>
        ///     Reports that copying a property value failed.
        /// </summary>
        /// <param name="propertyName">The name of the property that failed to copy.</param>
        /// <param name="exception">The exception that occurred while copying the value.</param>
        void ReportCopyFailure(string propertyName, Exception exception);
    }
}
