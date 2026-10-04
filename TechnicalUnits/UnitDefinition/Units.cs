using static System.Math;
using static TechnicalUnits.UnitDefinition.SIUnits;

namespace TechnicalUnits.UnitDefinition;

/// <summary>
/// Defines commonly used derived and non-SI units organised by physical category
/// (length, mass, temperature, etc.).
/// </summary>
public static class Units
{
    // ──────────────────────────────────────────────
    //  Chemical Units
    // ──────────────────────────────────────────────

    /// <summary>Mass Density unit (symbol kg/m³).</summary>
    public static readonly Unit MassDensity = new Unit("massDensity", "kg/m³", Kilogram / Volume);

    /// <summary>Mass Concentration unit (symbol kg/m³ (= g/L)).</summary>
    public static readonly Unit MassConcentration = new Unit("massConc", "kg/m³ (= g/L)", Kilogram / Volume);

    /// <summary>Molar Concentration unit (symbol mol/m³).</summary>
    public static readonly Unit MolarConcentration = new Unit("molarConc", "mol/m³", Mol / Volume);

    // ──────────────────────────────────────────────
    //  Electrical Units
    // ──────────────────────────────────────────────

    /// <summary>Electric Field unit (symbol V/m).</summary>
    public static readonly Unit ElectricField = new Unit("electricField", "V/m", Volt / Meter);

    /// <summary>Current Density unit (symbol A/m²).</summary>
    public static readonly Unit CurrentDensity = new Unit("currentDensity", "A/m²", Ampere / Area);

    // ──────────────────────────────────────────────
    //  Length Units
    // ──────────────────────────────────────────────

    /// <summary>Millimeter unit (symbol mm).</summary>
    public static readonly DerivedUnit Millimeter = new DerivedUnit("millimeter", "mm", 0.001, Meter);

    /// <summary>Centimeter unit (symbol cm).</summary>
    public static readonly DerivedUnit Centimeter = new DerivedUnit("centimeter", "cm", 0.01, Meter);

    /// <summary>Kilometer unit (symbol km).</summary>
    public static readonly DerivedUnit Kilometer = new DerivedUnit("kilometer", "km", 1000.0, Meter);

    /// <summary>Micrometer unit (symbol µm).</summary>
    public static readonly DerivedUnit Micrometer = new DerivedUnit("micrometer", "µm", 1e-6, Meter);

    /// <summary>Nanometer unit (symbol nm).</summary>
    public static readonly DerivedUnit Nanometer = new DerivedUnit("nanometer", "nm", 1e-9, Meter);

    /// <summary>Inch unit (symbol in).</summary>
    public static readonly DerivedUnit Inch = new DerivedUnit("inch", "in", 0.0254, Meter);

    /// <summary>Feet unit (symbol ft).</summary>
    public static readonly DerivedUnit Feet = new DerivedUnit("feet", "ft", 0.3048, Meter);

    /// <summary>Yard unit (symbol yd).</summary>
    public static readonly DerivedUnit Yard = new DerivedUnit("yard", "yd", 0.9144, Meter);

    /// <summary>Mile unit (symbol mile).</summary>
    public static readonly DerivedUnit Mile = new DerivedUnit("mile", "mile", 1609.344, Meter);

    /// <summary>Nautical Mile unit (symbol nmi).</summary>
    public static readonly DerivedUnit NauticalMile = new DerivedUnit("nauticalMile", "nmi", 1852.0, Meter);

    /// <summary>Mil unit (symbol mil).</summary>
    public static readonly DerivedUnit Mil = new DerivedUnit("mil", "mil", 25.4e-6, Meter);

    // ──────────────────────────────────────────────
    //  Magnetical Units
    // ──────────────────────────────────────────────

    /// <summary>Magnetic Field unit (symbol A/m).</summary>
    public static readonly Unit MagneticField = new Unit("magneticField", "A/m", Ampere / Meter);

    /// <summary>Magnetic Moment unit (symbol Am²).</summary>
    public static readonly Unit MagneticMoment = new Unit("magneticMoment", "Am²", Ampere * Meter * Meter);

    /// <summary>Magnetic Gradient unit (symbol T/m).</summary>
    public static readonly Unit MagneticGradient = new Unit("magneticGradient", "T/m", Tesla / Meter);

    // ──────────────────────────────────────────────
    //  Mass Units
    // ──────────────────────────────────────────────

    /// <summary>Milligram unit (symbol mg).</summary>
    public static readonly DerivedUnit Milligram = new DerivedUnit("milligram", "mg", 1e-6, Kilogram);

    /// <summary>Gram unit (symbol g).</summary>
    public static readonly DerivedUnit Gram = new DerivedUnit("gram", "g", 0.001, Kilogram);

    /// <summary>Ounce unit (symbol oz).</summary>
    public static readonly DerivedUnit Ounce = new DerivedUnit("ounce", "oz", 0.028349523125, Kilogram);

    /// <summary>Pound unit (symbol lb).</summary>
    public static readonly DerivedUnit Pound = new DerivedUnit("pound", "lb", 0.45359237, Kilogram);

    /// <summary>Metric Ton unit (symbol t).</summary>
    public static readonly DerivedUnit MetricTon = new DerivedUnit("metricTon", "t", 1000.0, Kilogram);

    /// <summary>Short Ton unit (symbol tn).</summary>
    public static readonly DerivedUnit ShortTon = new DerivedUnit("shortTon", "tn", 907.18474, Kilogram);

    /// <summary>Long Ton unit (symbol LT).</summary>
    public static readonly DerivedUnit LongTon = new DerivedUnit("longTon", "LT", 1016.0469, Kilogram);

    // ──────────────────────────────────────────────
    //  Physical Units
    // ──────────────────────────────────────────────

    /// <summary>Dynamic Viscosity unit (symbol Pa s).</summary>
    public static readonly Unit DynamicViscosity = new Unit("dynamicViscosity", "Pa s", Pascal * Second);

    /// <summary>Moment Of Force unit (symbol N m).</summary>
    public static readonly Unit MomentOfForce = new Unit("momentOfForce", "N m", Newton * Meter);

    /// <summary>Surface Tension unit (symbol N/m).</summary>
    public static readonly Unit SurfaceTension = new Unit("surfaceTension", "N/m", Newton / Meter);

    /// <summary>Gyromagnetic Ratio unit (symbol rad/(s*T)).</summary>
    public static readonly Unit GyromagneticRatio = new Unit("gyromagneticRatio", "rad/(s*T)", Radian / (Second * Tesla));

    /// <summary>Energy Density unit (symbol J/m³).</summary>
    public static readonly Unit EnergyDensity = new Unit("energyDensity", "J/m³", Joule / Volume);

    // ──────────────────────────────────────────────
    //  Force Units
    // ──────────────────────────────────────────────

    /// <summary>Kilo Newton unit (symbol kN).</summary>
    public static readonly DerivedUnit KiloNewton = new DerivedUnit("kilonewton", "kN", 1000.0, Newton);

    /// <summary>Dyne unit (symbol dyn).</summary>
    public static readonly DerivedUnit Dyne = new DerivedUnit("dyne", "dyn", 1e-5, Newton);

    // ──────────────────────────────────────────────
    //  Pressure Units
    // ──────────────────────────────────────────────

    /// <summary>Kilo Pascal unit (symbol kPa).</summary>
    public static readonly DerivedUnit KiloPascal = new DerivedUnit("kilopascal", "kPa", 1000.0, Pascal);

    /// <summary>Bar unit (symbol bar).</summary>
    public static readonly DerivedUnit Bar = new DerivedUnit("bar", "bar", 1e5, Pascal);

    /// <summary>Millibar unit (symbol mbar).</summary>
    public static readonly DerivedUnit Millibar = new DerivedUnit("millibar", "mbar", 100.0, Pascal);

    /// <summary>Atmosphere unit (symbol atm).</summary>
    public static readonly DerivedUnit Atmosphere = new DerivedUnit("atmosphere", "atm", 101325.0, Pascal);

    /// <summary>Torr unit (symbol Torr).</summary>
    public static readonly DerivedUnit Torr = new DerivedUnit("torr", "Torr", 133.322, Pascal);

    /// <summary>PSI unit (symbol psi).</summary>
    public static readonly DerivedUnit PSI = new DerivedUnit("psi", "psi", 6894.757, Pascal);

    // ──────────────────────────────────────────────
    //  Energy Units
    // ──────────────────────────────────────────────

    /// <summary>Calorie unit (symbol cal).</summary>
    public static readonly DerivedUnit Calorie = new DerivedUnit("calorie", "cal", 4.184, Joule);

    /// <summary>Kilocalorie unit (symbol kcal).</summary>
    public static readonly DerivedUnit Kilocalorie = new DerivedUnit("kilocalorie", "kcal", 4184.0, Joule);

    /// <summary>Kilowatt Hour unit (symbol kWh).</summary>
    public static readonly DerivedUnit KilowattHour = new DerivedUnit("kilowattHour", "kWh", 3.6e6, Joule);

    /// <summary>Electronvolt unit (symbol eV).</summary>
    public static readonly DerivedUnit Electronvolt = new DerivedUnit("electronvolt", "eV", 1.602176634e-19, Joule);

    /// <summary>BTU unit (symbol BTU).</summary>
    public static readonly DerivedUnit BTU = new DerivedUnit("btu", "BTU", 1055.06, Joule);

    // ──────────────────────────────────────────────
    //  Speed Units
    // ──────────────────────────────────────────────

    /// <summary>Knot unit (symbol kn).</summary>
    public static readonly DerivedUnit Knot = new DerivedUnit("knot", "kn", 1852.0 / 3600.0, Speed);

    /// <summary>Mach unit (symbol Ma).</summary>
    public static readonly DerivedUnit Mach = new DerivedUnit("mach", "Ma", 340.3, Speed);

    // ──────────────────────────────────────────────
    //  Temperature Units
    // ──────────────────────────────────────────────

    /// <summary>Celsius unit (symbol °C).</summary>
    public static readonly DerivedUnit Celsius = new DerivedUnit("celsius", "°C", d => d - 273.15, d => d + 273.15, Kelvin);

    /// <summary>Fahrenheit unit (symbol °F).</summary>
    public static readonly DerivedUnit Fahrenheit = new DerivedUnit("fahrenheit", "°F", d => ((d - 273.15) * 9.0 / 5.0) + 32, d => ((d - 32) * 5.0 / 9.0) + 273.15, Kelvin);

    // ──────────────────────────────────────────────
    //  Time Units
    // ──────────────────────────────────────────────

    /// <summary>Minute unit (symbol min).</summary>
    public static readonly DerivedUnit Minute = new DerivedUnit("minute", "min", 60.0, Second);

    /// <summary>Hour unit (symbol hr).</summary>
    public static readonly DerivedUnit Hour = new DerivedUnit("hour", "hr", 3600.0, Second);

    /// <summary>Day unit (symbol d).</summary>
    public static readonly DerivedUnit Day = new DerivedUnit("day", "d", 86400.0, Second);

    /// <summary>Week unit (symbol wk).</summary>
    public static readonly DerivedUnit Week = new DerivedUnit("week", "wk", 604800.0, Second);

    // ──────────────────────────────────────────────
    //  Volumetric Units
    // ──────────────────────────────────────────────

    /// <summary>Liter unit (symbol L).</summary>
    public static readonly DerivedUnit Liter = new DerivedUnit("liter", "L", 1e-3, Volume);

    /// <summary>Pint unit (symbol pt).</summary>
    public static readonly DerivedUnit Pint = new DerivedUnit("pint", "pt", 0.000473176, Volume);

    /// <summary>Quart unit (symbol qt).</summary>
    public static readonly DerivedUnit Quart = new DerivedUnit("quart", "qt", 0.000946353, Volume);

    /// <summary>Gallon unit (symbol gal).</summary>
    public static readonly DerivedUnit Gallon = new DerivedUnit("gallon", "gal", 0.00378541, Volume);

    // ──────────────────────────────────────────────
    //  Flow Units
    // ──────────────────────────────────────────────

    /// <summary>Liter Per Minute unit (symbol L/min).</summary>
    public static readonly DerivedUnit LiterPerMinute = new DerivedUnit("literPerMinute", "L/min", 1e-3 / 60.0, VolumetricFlow);

    // ──────────────────────────────────────────────
    //  Angular Velocity Units
    // ──────────────────────────────────────────────

    /// <summary>Revolutions Per Minute unit (symbol rpm).</summary>
    public static readonly DerivedUnit RevolutionsPerMinute = new DerivedUnit("rpm", "rpm", 2.0 * PI / 60.0, AngularVelocity);
}
