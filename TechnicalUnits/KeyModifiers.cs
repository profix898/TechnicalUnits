using System;

namespace TechnicalUnits;

/// <summary>Modifier keys that alter editing and increment behavior.</summary>
[Flags]
public enum KeyModifiers
{
    /// <summary>No modifier keys.</summary>
    None = 0x00,

    /// <summary>The Control key.</summary>
    Ctrl = 0x01,

    /// <summary>The Shift key.</summary>
    Shift = 0x02,

    /// <summary>The Alt key.</summary>
    Alt = 0x04
}
