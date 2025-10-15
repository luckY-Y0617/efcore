// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace Microsoft.EntityFrameworkCore.Infrastructure;

/// <summary>
///     <para>
///         This interface is explicitly implemented by type to hide properties that are not intended to be used in application code
///         but can be used in extension methods written by database providers etc.
///     </para>
///     <para>
///         This interface is typically used by database providers (and other extensions). It is generally
///         not used in application code.
///     </para>
///     <para>
///         “基础设施暴露接口（Infrastructure Exposure Pattern）” 的设计思想，能够让框架能够访问对象内部的底层实现，而不必暴露在公共 API 上。
///     </para>
/// </summary>
/// <remarks>
///     See <see href="https://aka.ms/efcore-docs-providers">Implementation of database providers and extensions</see>
///     for more information and examples.
/// </remarks>
/// <typeparam name="T">The type of the property being hidden.</typeparam>
public interface IInfrastructure<T>
{
    /// <summary>
    ///     Gets the value of the property being hidden.
    /// </summary>
    T Instance { get; }
}
