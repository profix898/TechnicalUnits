using System;
using System.ComponentModel;
using System.Globalization;

namespace TechnicalUnits.Formatting;

/// <summary>
/// Specifies formatting options for parsing and displaying numeric values with units.
/// </summary>
[TypeConverter(typeof(ExpandableObjectConverter))]
public sealed class FormattingOptions
{
    /// <summary>Forces unit to lowercase if an SI prefix is preceding it.</summary>
    [Category("Units")]
    [Description("Forces unit to lowercase if an SI prefix is preceding it.")]
    public bool AdaptCompositeUnitCase { get; set; }

    #region Default

    /// <summary>
    /// Gets the default formatting options instance.
    /// </summary>
    /// <remarks>
    /// This is a shared instance. Use <see cref="Clone" /> to create a modifiable copy
    /// if you need to customize options without affecting other code.
    /// </remarks>
    public static FormattingOptions Default { get; } = new FormattingOptions();

    #endregion

    /// <summary>Forces decimal separator even if no non-zero values follow.</summary>
    [Category("Display Format")]
    [Description("Forces decimal separator even if no non-zero values follow.")]
    public bool ForceDecimalSeparator { get; set; }

    /// <summary>Forces sign display even for positive values.</summary>
    [Category("Display Format")]
    [Description("Forces sign display even for positive values.")]
    public bool ForceSign { get; set; }

    /// <summary>Maximum fractional digits after SI scaling (0–15); use ZeroPostpad to retain trailing zeros.</summary>
    [Category("Display Format")]
    [Description("Maximum fractional digits after SI scaling (0–15); use ZeroPostpad to retain trailing zeros.")]
    public int FractionalPrecision { get; set; } = 3;

    /// <summary>Specifies the (culture-specific) number format (default: current UI culture).</summary>
    [Category("Number Format")]
    [Description("Specifies the (culture-specific) number format (default: current UI culture).")]
    public NumberFormatInfo NumberFormat { get; set; } = CultureInfo.CurrentUICulture.NumberFormat;

    /// <summary>Enables the SI prefix/unit to be used as decimal separator, e.g. &apos;1k5&apos;.</summary>
    [Category("Display Format")]
    [Description("Enables the SI prefix/unit to be used as decimal separator, e.g. '1k5'.")]
    public bool PrefixOrUnitAsDecimalSeparator { get; set; }

    /// <summary>Maximum significant digits for display, clamped to 1–15.</summary>
    [Category("Display Format")]
    [Description("Maximum significant digits for display, clamped to 1–15.")]
    public int SignificantDigits { get; set; } = 6;

    /// <summary>(Optional) Characters before the SI prefix (default: &apos; &apos;).</summary>
    [Category("Display Format")]
    [Description("(Optional) Characters before the SI prefix (default: ' ').")]
    public string SISeparator { get; set; } = " ";

    /// <summary>Formatting style used for number output.</summary>
    [Category("Display Format")]
    [Description("Formatting style used for number output.")]
    public SIStyles SIStyle { get; set; } = SIStyles.SIStyleSI;

    /// <summary>Requires a trailing unit in best-effort recovery; strict parsing always validates the complete quantity.</summary>
    [Category("Units")]
    [Description("Requires a trailing unit in best-effort recovery; strict parsing always validates the complete quantity.")]
    public bool UnitMustBeAtEnd { get; set; } = true;

    /// <summary>(Optional) Characters before the unit.</summary>
    [Category("Display Format")]
    [Description("(Optional) Characters before the unit.")]
    public string UnitSeparator { get; set; } = String.Empty;

    /// <summary>Number of characters after the decimal separator (filled with whitespace if necessary).</summary>
    [Category("Display Format")]
    [Description("Number of characters after the decimal separator (filled with whitespace if necessary).")]
    public int WhitePostpad { get; set; }

    /// <summary>Number of characters before the decimal separator (filled with whitespace if necessary).</summary>
    [Category("Display Format")]
    [Description("Number of characters before the decimal separator (filled with whitespace if necessary).")]
    public int WhitePrepad { get; set; }

    /// <summary>Number of characters after the decimal separator (filled with zeros before applying whitespace padding).</summary>
    [Category("Display Format")]
    [Description("Number of characters after the decimal separator (filled with zeros before applying whitespace padding).")]
    public int ZeroPostpad { get; set; }

    /// <summary>Number of characters before the decimal separator (filled with zeros before applying whitespace padding).</summary>
    [Category("Display Format")]
    [Description("Number of characters before the decimal separator (filled with zeros before applying whitespace padding).")]
    public int ZeroPrepad { get; set; }

    /// <summary>
    /// Creates an independent copy, including the number format, of this <see cref="FormattingOptions" /> instance.
    /// </summary>
    /// <returns>A new <see cref="FormattingOptions" /> with the same property values.</returns>
    public FormattingOptions Clone()
        => new FormattingOptions
        {
            NumberFormat = (NumberFormatInfo) NumberFormat.Clone(), SIStyle = SIStyle, PrefixOrUnitAsDecimalSeparator = PrefixOrUnitAsDecimalSeparator,
            SISeparator = SISeparator, UnitSeparator = UnitSeparator, SignificantDigits = SignificantDigits, FractionalPrecision = FractionalPrecision,
            ForceDecimalSeparator = ForceDecimalSeparator, ForceSign = ForceSign, WhitePrepad = WhitePrepad, WhitePostpad = WhitePostpad, ZeroPrepad = ZeroPrepad,
            ZeroPostpad = ZeroPostpad, AdaptCompositeUnitCase = AdaptCompositeUnitCase, UnitMustBeAtEnd = UnitMustBeAtEnd
        };
}
