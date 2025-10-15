// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace Microsoft.EntityFrameworkCore.Metadata;

/// <summary>
///     <para>
///         Indicates whether an element in the <see cref="IMutableModel" /> was specified explicitly
///         using the fluent API in <see cref="DbContext.OnModelCreating" />, through use of a
///         .NET attribute (data annotation), or by convention via the EF Core model building conventions.
///         显示<see cref="IMutableModel" />中的元素是如何指定的，可以在<see cref="DbContext.OnModelCreating" />
///         使用fluentApi,也可以通过.NET特性（Data Annotation）指定，或者是由 EF Core 的约定（Convention） 自动推断生成的
///     </para>
///     <para>
///         This type is typically used by database providers (and other extensions). It is generally
///         not used in application code.
///     </para>
/// </summary>
/// <remarks>
///     See <see href="https://aka.ms/efcore-docs-conventions">Model building conventions</see> for more information and examples.
/// </remarks>
public enum ConfigurationSource
{
    /// <summary>
    ///     Indicates that the model element was explicitly specified using the fluent API in
    ///     <see cref="DbContext.OnModelCreating" />.
    /// </summary>
    Explicit,

    /// <summary>
    ///     Indicates that the model element was specified through use of a .NET attribute (data annotation).
    /// </summary>
    DataAnnotation,

    /// <summary>
    ///     Indicates that the model element was specified by convention via the EF Core model building conventions.
    /// </summary>
    Convention
}
