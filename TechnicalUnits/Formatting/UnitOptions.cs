using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using TechnicalUnits.UnitDefinition;

namespace TechnicalUnits.Formatting;

/// <summary>Configures the primary unit and accepted alternate units.</summary>
/// <remarks>Configure before use; concurrent mutation and parsing are not supported.</remarks>
[TypeConverter(typeof(ExpandableObjectConverter))]
public sealed class UnitOptions
{
    private Unit _unit;
    private DerivedUnit[]? _sortedUnits;
    private long _cachedVersion = -1;

    /// <summary>Creates options for dimensionless values.</summary>
    public UnitOptions()
        : this(SIUnits.Dimensionless)
    {
    }

    /// <summary>Creates options for a primary unit.</summary>
    public UnitOptions(Unit unit) => _unit = unit ?? throw new ArgumentNullException(nameof(unit));

    /// <summary>Creates options for a primary unit and its accepted alternatives.</summary>
    public UnitOptions(Unit unit, IEnumerable<DerivedUnit> alternateUnits)
        : this(unit)
        => AlternateUnits.AddRange(alternateUnits);

    /// <summary>Accepted alternative units; edits invalidate the sorted lookup snapshot.</summary>
    [Category("Units")]
    [Description("Collection of alternate units (must derive from base unit)")]
    public AlternateUnitCollection AlternateUnits { get; } = new AlternateUnitCollection();

    /// <summary>The unit in which parsed values are returned.</summary>
    [Category("Units")]
    [Description("(Base) Unit")]
    public Unit Unit
    {
        get => _unit;
        set
        {
            _unit = value ?? throw new ArgumentNullException(nameof(value));
            _sortedUnits = null;
        }
    }

    /// <summary>Gets a cached snapshot ordered by descending symbol length.</summary>
    internal DerivedUnit[] GetSortedUnits()
    {
        if (_sortedUnits != null && _cachedVersion == AlternateUnits.Version)
            return _sortedUnits;

        // Stable sorting gives the primary unit precedence for equal symbols.
        _sortedUnits = new[] { new DerivedUnit(Unit.Name, Unit.Symbol, 1.0, Unit) }
                       .Concat(AlternateUnits).OrderByDescending(u => u.Symbol.Length).ToArray();
        _cachedVersion = AlternateUnits.Version;
        
        return _sortedUnits;
    }

    /// <summary>Creates options accepting the supplied unit.</summary>
    public static implicit operator UnitOptions(Unit unit) => new UnitOptions(unit);
}
