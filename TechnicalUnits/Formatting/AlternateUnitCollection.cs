using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using TechnicalUnits.UnitDefinition;

namespace TechnicalUnits.Formatting;

/// <summary>A mutable alternate-unit collection that invalidates lookup snapshots on every change.</summary>
/// <remarks>Like <see cref="UnitOptions" />, this collection is not safe for concurrent mutation.</remarks>
public sealed class AlternateUnitCollection : Collection<DerivedUnit>
{
    internal long Version { get; private set; }

    /// <summary>Adds each unit in an enumerable, rejecting null units.</summary>
    public void AddRange(IEnumerable<DerivedUnit> units)
    {
        if (units == null)
            throw new ArgumentNullException(nameof(units));
        
        foreach (var unit in units)
            Add(unit);
    }

    /// <inheritdoc />
    protected override void InsertItem(int index, DerivedUnit item)
    {
        if (item == null)
            throw new ArgumentNullException(nameof(item));
        
        base.InsertItem(index, item);
        Version++;
    }

    /// <inheritdoc />
    protected override void SetItem(int index, DerivedUnit item)
    {
        if (item == null)
            throw new ArgumentNullException(nameof(item));
        
        base.SetItem(index, item);
        Version++;
    }

    /// <inheritdoc />
    protected override void RemoveItem(int index)
    {
        base.RemoveItem(index);
        Version++;
    }

    /// <inheritdoc />
    protected override void ClearItems()
    {
        base.ClearItems();
        Version++;
    }
}
