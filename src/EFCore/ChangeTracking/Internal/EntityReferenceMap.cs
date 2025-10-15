// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Diagnostics.CodeAnalysis;

namespace Microsoft.EntityFrameworkCore.ChangeTracking.Internal;

/// <summary>
///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
///     the same compatibility standards as public APIs. It may be changed or removed without notice in
///     any release. You should only use it directly in your code with extreme caution and knowing that
///     doing so can result in application failures when updating to a new Entity Framework Core release.
/// </summary>
/// <remarks>
///     根据entity找entry
/// </remarks>
public class EntityReferenceMap
{
    private readonly bool _hasSubMap;
    private Dictionary<object, InternalEntityEntry>? _detachedReferenceMap;
    private Dictionary<object, InternalEntityEntry>? _unchangedReferenceMap;
    private Dictionary<object, InternalEntityEntry>? _addedReferenceMap;
    private Dictionary<object, InternalEntityEntry>? _modifiedReferenceMap;
    private Dictionary<object, InternalEntityEntry>? _deletedReferenceMap;
    private Dictionary<IEntityType, EntityReferenceMap>? _sharedTypeReferenceMap;

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    /// <remarks>
    ///     对于共享类型实体（Shared-type entity）或复杂导航属性，EF Core 需要在主映射之外再维护一个内部嵌套映射表。
    ///     _sharedTypeReferenceMap 就是这个“子映射”的具体字典,注意到_sharedTypeReferenceMap是根据EnityType
    ///     找到EntityReferenceMap（子映射）
    /// </remarks>
    public EntityReferenceMap(bool hasSubMap)
        => _hasSubMap = hasSubMap;

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    public virtual void Update(
        InternalEntityEntry entry,
        EntityState state,
        EntityState? oldState)
    {
        var entityType = entry.EntityType;
        // 如果当前映射表支持子映射且该实体类型属于共享 CLR 类型，
        // 则在引用跟踪（reference map）中需要额外逻辑区分不同的 EntityType 实例。
        if (_hasSubMap
            && entityType.HasSharedClrType)
        {
            _sharedTypeReferenceMap ??= new Dictionary<IEntityType, EntityReferenceMap>();

            if (!_sharedTypeReferenceMap.TryGetValue(entityType, out var sharedMap))
            {
                sharedMap = new EntityReferenceMap(hasSubMap: false);
                _sharedTypeReferenceMap[entityType] = sharedMap;
            }

            sharedMap.Update(entry, state, oldState);
        }
        else
        {
            // 拿到这个实体的具体值
            var mapKey = entry.Entity;

            if (oldState.HasValue)
            {
                Remove(mapKey, entityType, oldState.Value);
            }

            if (!oldState.HasValue
                || state != EntityState.Detached)
            {
                switch (state)
                {
                    case EntityState.Detached:
                        _detachedReferenceMap ??= new Dictionary<object, InternalEntityEntry>(ReferenceEqualityComparer.Instance);
                        _detachedReferenceMap[mapKey] = entry;
                        break;
                    case EntityState.Unchanged:
                        _unchangedReferenceMap ??=
                            new Dictionary<object, InternalEntityEntry>(ReferenceEqualityComparer.Instance);
                        _unchangedReferenceMap[mapKey] = entry;
                        break;
                    case EntityState.Deleted:
                        _deletedReferenceMap ??= new Dictionary<object, InternalEntityEntry>(ReferenceEqualityComparer.Instance);
                        _deletedReferenceMap[mapKey] = entry;
                        break;
                    case EntityState.Modified:
                        _modifiedReferenceMap ??= new Dictionary<object, InternalEntityEntry>(ReferenceEqualityComparer.Instance);
                        _modifiedReferenceMap[mapKey] = entry;
                        break;
                    case EntityState.Added:
                        _addedReferenceMap ??= new Dictionary<object, InternalEntityEntry>(ReferenceEqualityComparer.Instance);
                        _addedReferenceMap[mapKey] = entry;
                        break;
                }
            }
        }
    }

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    /// <remarks>
    ///     尝试根据给定实体（及可选的实体类型）获取唯一的 InternalEntityEntry。
    /// </remarks>
    /// <param name="entity">
    ///     要查找的实体对象实例（按引用匹配）
    /// </param>
    /// <param name="entityType">
    ///     可选的期望实体类型；用于限定/加速查找。为 null 时将依据运行时类型与可赋值关系在子映射中搜索。
    /// </param>
    /// <param name="entry">
    ///     输出参数：若找到唯一匹配，则为对应的 InternalEntityEntry；
    ///     标注 [NotNullWhen(true)] 表示当返回值为 true 时该参数不为 null。
    /// </param>
    /// <param name="throwOnNonUniqueness">
    ///     当存在多个候选匹配时的处理方式：true 抛出 InvalidOperationException；
    ///     false 不抛异常，返回 false，且将 entry 设为 null。
    /// </param>
    public virtual bool TryGet(
        object entity,
        IEntityType? entityType,
        [NotNullWhen(true)] out InternalEntityEntry? entry,
        bool throwOnNonUniqueness)
    {
        entry = null;
        var found = _unchangedReferenceMap?.TryGetValue(entity, out entry) == true
            || _modifiedReferenceMap?.TryGetValue(entity, out entry) == true
            || _addedReferenceMap?.TryGetValue(entity, out entry) == true
            || _deletedReferenceMap?.TryGetValue(entity, out entry) == true
            || _detachedReferenceMap?.TryGetValue(entity, out entry) == true;

        if (!found
            && _hasSubMap
            && _sharedTypeReferenceMap != null)
        {
            if (entityType != null)
            {
                if (_sharedTypeReferenceMap.TryGetValue(entityType, out var subMap))
                {
                    return subMap.TryGet(entity, entityType, out entry, throwOnNonUniqueness);
                }
            }
            else
            {
                var type = entity.GetType();
                foreach (var (key, entityReferenceMap) in _sharedTypeReferenceMap)
                {
                    // ReSharper disable once CheckForReferenceEqualityInstead.2
                    if (key.ClrType.IsAssignableFrom(type)
                        && entityReferenceMap.TryGet(entity, entityType, out var foundEntry, throwOnNonUniqueness))
                    {
                        if (found)
                        {
                            if (!throwOnNonUniqueness)
                            {
                                entry = null;
                                return false;
                            }

                            throw new InvalidOperationException(
                                CoreStrings.AmbiguousDependentEntity(
                                    entity.GetType().ShortDisplayName(),
                                    "." + nameof(EntityEntry.Reference) + "()." + nameof(ReferenceEntry.TargetEntry)));
                        }

                        entry = foundEntry;
                        found = true;
                    }
                }
            }
        }

        return found;
    }

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    public virtual int GetCountForState(
        bool added,
        bool modified,
        bool deleted,
        bool unchanged,
        bool countDeletedSharedIdentity)
    {
        var count = 0;

        if (added
            && _addedReferenceMap != null)
        {
            count = _addedReferenceMap.Count;
        }

        if (modified
            && _modifiedReferenceMap != null)
        {
            count += _modifiedReferenceMap.Count;
        }

        if (deleted
            && _deletedReferenceMap != null)
        {
            count += countDeletedSharedIdentity
                ? _deletedReferenceMap.Count
                : _deletedReferenceMap.Count(p => p.Value.SharedIdentityEntry == null);
        }

        if (unchanged
            && _unchangedReferenceMap != null)
        {
            count += _unchangedReferenceMap.Count;
        }

        if (_sharedTypeReferenceMap != null)
        {
            foreach (var map in _sharedTypeReferenceMap)
            {
                count += map.Value.GetCountForState(added, modified, deleted, unchanged, countDeletedSharedIdentity);
            }
        }

        return count;
    }

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    public virtual IEnumerable<InternalEntityEntry> GetEntriesForState(
        bool added,
        bool modified,
        bool deleted,
        bool unchanged,
        bool returnDeletedSharedIdentity)
    {
        // Perf sensitive

        var returnAdded = added && _addedReferenceMap is { Count: > 0 };
        var returnModified = modified && _modifiedReferenceMap is { Count: > 0 };
        var returnDeleted = deleted && _deletedReferenceMap is { Count: > 0 };
        var returnUnchanged = unchanged && _unchangedReferenceMap is { Count: > 0 };
        var hasSharedTypes = _sharedTypeReferenceMap is { Count: > 0 };

        if (!hasSharedTypes)
        {
            var numberOfStates
                = (returnAdded ? 1 : 0)
                + (returnModified ? 1 : 0)
                + (returnDeleted ? 1 : 0)
                + (returnUnchanged ? 1 : 0);

            switch (numberOfStates)
            {
                case 1 when returnUnchanged:
                    return _unchangedReferenceMap!.Values;
                case 1 when returnAdded:
                    return _addedReferenceMap!.Values;
                case 1 when returnModified:
                    return _modifiedReferenceMap!.Values;
                case 1 when returnDeleted:
                    return _deletedReferenceMap!.Values;
                case 0:
                    return Enumerable.Empty<InternalEntityEntry>();
            }
        }

        return GetEntriesForState(
            added, modified, deleted, unchanged,
            hasSharedTypes,
            returnAdded, returnModified, returnDeleted, returnUnchanged,
            returnDeletedSharedIdentity);
    }

    private IEnumerable<InternalEntityEntry> GetEntriesForState(
        bool added,
        bool modified,
        bool deleted,
        bool unchanged,
        bool hasSharedTypes,
        bool returnAdded,
        bool returnModified,
        bool returnDeleted,
        bool returnUnchanged,
        bool returnSharedIdentity)
    {
        if (returnAdded)
        {
            foreach (var entry in _addedReferenceMap!.Values)
            {
                yield return entry;
            }
        }

        if (returnModified)
        {
            foreach (var entry in _modifiedReferenceMap!.Values)
            {
                yield return entry;
            }
        }

        if (returnDeleted)
        {
            foreach (var entry in _deletedReferenceMap!.Values)
            {
                if (entry.SharedIdentityEntry == null
                    || returnSharedIdentity)
                {
                    yield return entry;
                }
            }
        }

        if (returnUnchanged)
        {
            foreach (var entry in _unchangedReferenceMap!.Values)
            {
                yield return entry;
            }
        }

        if (hasSharedTypes)
        {
            foreach (var subMap in _sharedTypeReferenceMap!.Values)
            {
                foreach (var entry in subMap.GetEntriesForState(added, modified, deleted, unchanged, returnSharedIdentity))
                {
                    yield return entry;
                }
            }
        }
    }

    private void Remove(
        object entity,
        IEntityType entityType,
        EntityState oldState)
    {
        if (_sharedTypeReferenceMap != null
            && entityType.HasSharedClrType)
        {
            _sharedTypeReferenceMap[entityType].Remove(entity, entityType, oldState);
        }
        else
        {
            switch (oldState)
            {
                case EntityState.Detached:
                    _detachedReferenceMap?.Remove(entity);
                    break;
                case EntityState.Unchanged:
                    _unchangedReferenceMap?.Remove(entity);
                    break;
                case EntityState.Deleted:
                    _deletedReferenceMap?.Remove(entity);
                    break;
                case EntityState.Modified:
                    _modifiedReferenceMap?.Remove(entity);
                    break;
                case EntityState.Added:
                    _addedReferenceMap?.Remove(entity);
                    break;
            }
        }
    }

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    public virtual void Clear()
    {
        _unchangedReferenceMap = null;
        _detachedReferenceMap = null;
        _deletedReferenceMap = null;
        _addedReferenceMap = null;
        _modifiedReferenceMap = null;
        _sharedTypeReferenceMap?.Clear();
        _sharedTypeReferenceMap = null;
    }

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    public virtual IEnumerable<TEntity> GetNonDeletedEntities<TEntity>()
        where TEntity : class
    {
        // Perf sensitive

        if (_addedReferenceMap is { Count: > 0 })
        {
            foreach (var entry in _addedReferenceMap.Values)
            {
                if (entry.Entity is TEntity entity)
                {
                    yield return entity;
                }
            }
        }

        if (_modifiedReferenceMap is { Count: > 0 })
        {
            foreach (var entry in _modifiedReferenceMap.Values)
            {
                if (entry.Entity is TEntity entity)
                {
                    yield return entity;
                }
            }
        }

        if (_unchangedReferenceMap is { Count: > 0 })
        {
            foreach (var entry in _unchangedReferenceMap.Values)
            {
                if (entry.Entity is TEntity entity)
                {
                    yield return entity;
                }
            }
        }

        if (_sharedTypeReferenceMap is { Count: > 0 })
        {
            foreach (var subMap in _sharedTypeReferenceMap.Values)
            {
                foreach (var entity in subMap.GetNonDeletedEntities<TEntity>())
                {
                    yield return entity;
                }
            }
        }
    }
}
