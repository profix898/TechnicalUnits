using static System.Math;

namespace TechnicalUnits.UnitDefinition;

/// <summary>
/// Defines the seven SI base units, the SI derived units with special names, and
/// common secondary (compound) units such as area, volume, speed, and acceleration.
/// </summary>
public static class SIUnits
{
    // SI Base Units
    /// <summary>SI base unit of time (s).</summary>
    public static readonly Unit Second = new Unit("time", Dimension.Second);

    /// <summary>SI base unit of length (m).</summary>
    public static readonly Unit Meter = new Unit("length", Dimension.Meter);

    /// <summary>SI base unit of mass (kg).</summary>
    public static readonly Unit Kilogram = new Unit("mass", Dimension.Kilogram);

    /// <summary>SI base unit of electric current (A).</summary>
    public static readonly Unit Ampere = new Unit("current", Dimension.Ampere);

    /// <summary>SI base unit of thermodynamic temperature (K).</summary>
    public static readonly Unit Kelvin = new Unit("temperature", Dimension.Kelvin);

    /// <summary>SI base unit of amount of substance (mol).</summary>
    public static readonly Unit Mol = new Unit("amountOfSubstance", Dimension.Mol);

    /// <summary>SI base unit of luminous intensity (cd).</summary>
    public static readonly Unit Candela = new Unit("luminousIntensity", Dimension.Candela);

    /// <summary>Dimensionless values, displayed without a unit symbol.</summary>
    public static readonly Unit Dimensionless = new Unit("", "", Dimension.Dimensionless);

    // SI Derived Units
    /// <summary>Radian unit (symbol rad).</summary>
    public static readonly Unit Radian = new Unit("planeAngleRad", "rad", Dimension.Angle);

    /// <summary>Degree unit (symbol deg).</summary>
    public static readonly DerivedUnit Degree = new DerivedUnit("planeAngleDeg", "deg", PI / 180.0, Radian);

    /// <summary>Steradian unit (symbol sr).</summary>
    public static readonly Unit Steradian = new Unit("solidAngle", "sr", Dimension.Angle);

    /// <summary>Hertz unit (symbol Hz).</summary>
    public static readonly Unit Hertz = new Unit("frequency", "Hz", Dimensionless / Second);

    /// <summary>Newton unit (symbol N).</summary>
    public static readonly Unit Newton = new Unit("force", "N", Kilogram * Meter / (Second * Second));

    /// <summary>Pascal unit (symbol Pa).</summary>
    public static readonly Unit Pascal = new Unit("pressure", "Pa", Newton / (Meter * Meter));

    /// <summary>Joule unit (symbol J).</summary>
    public static readonly Unit Joule = new Unit("energy", "J", Newton * Meter);

    /// <summary>Watt unit (symbol W).</summary>
    public static readonly Unit Watt = new Unit("power", "W", Joule / Second);

    /// <summary>Coulomb unit (symbol C).</summary>
    public static readonly Unit Coulomb = new Unit("charge", "C", Second * Ampere);

    /// <summary>Volt unit (symbol V).</summary>
    public static readonly Unit Volt = new Unit("voltage", "V", Watt / Ampere);

    /// <summary>Farad unit (symbol F).</summary>
    public static readonly Unit Farad = new Unit("capacitance", "F", Coulomb / Volt);

    /// <summary>Ohm unit (symbol Ω).</summary>
    public static readonly Unit Ohm = new Unit("resistance", "Ω", Volt / Ampere);

    /// <summary>Siemens unit (symbol S).</summary>
    public static readonly Unit Siemens = new Unit("conductance", "S", Dimensionless / Ohm);

    /// <summary>Weber unit (symbol Wb).</summary>
    public static readonly Unit Weber = new Unit("magneticFlux", "Wb", Volt * Second);

    /// <summary>Tesla unit (symbol T).</summary>
    public static readonly Unit Tesla = new Unit("magneticFluxDensity", "T", Weber / (Meter * Meter));

    /// <summary>Henry unit (symbol H).</summary>
    public static readonly Unit Henry = new Unit("inductance", "H", Weber / Ampere);

    /// <summary>Lumen unit (symbol lm).</summary>
    public static readonly Unit Lumen = new Unit("luminousFlux", "lm", Candela * Steradian);

    /// <summary>Lux unit (symbol lx).</summary>
    public static readonly Unit Lux = new Unit("illuminance", "lx", Lumen / (Meter * Meter));

    /// <summary>Becquerel unit (symbol Bq).</summary>
    public static readonly Unit Becquerel = new Unit("radioactivity", "Bq", Dimensionless / Second);

    /// <summary>Gray unit (symbol Gy).</summary>
    public static readonly Unit Gray = new Unit("absorbedDose", "Gy", Joule / Kilogram);

    /// <summary>Sievert unit (symbol Sv).</summary>
    public static readonly Unit Sievert = new Unit("equivalentDose", "Sv", Joule / Kilogram);

    /// <summary>Catalytic Activity unit (symbol kat).</summary>
    public static readonly Unit CatalyticActivity = new Unit("catalyticActivity", "kat", Mol / Second);

    // (Common) Secondary Units
    /// <summary>Area measured in square meters.</summary>
    public static readonly Unit Area = new Unit("area", Meter * Meter);

    /// <summary>Volume measured in cubic meters.</summary>
    public static readonly Unit Volume = new Unit("volume", Meter * Meter * Meter);

    /// <summary>Speed measured in meters per second.</summary>
    public static readonly Unit Speed = new Unit("speed", Meter / Second);

    /// <summary>Acceleration measured in meters per second squared.</summary>
    public static readonly Unit Acceleration = new Unit("acceleration", Meter / (Second * Second));

    /// <summary>Volumetric flow measured in cubic meters per second.</summary>
    public static readonly Unit VolumetricFlow = new Unit("volumetricFlow", Meter * Meter * Meter / Second);

    /// <summary>Angular velocity measured in radians per second.</summary>
    public static readonly Unit AngularVelocity = new Unit("angularVelocity", Radian / Second);
}
