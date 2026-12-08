using System;
using System.Collections.Generic;
using System.Globalization;
using TechnicalUnits.Extensions;
using TechnicalUnits.Formatting;
using TechnicalUnits.Math;
using TechnicalUnits.Math.Expressions;
using TechnicalUnits.UnitDefinition;
using Xunit;

namespace TechnicalUnits.Tests;

/// <summary>Covers quantity conversions, formatting boundaries, and expression evaluation.</summary>
public class RegressionTests
{
    private static FormattingOptions Options => new() { NumberFormat = CultureInfo.InvariantCulture.NumberFormat, FractionalPrecision = 9, SignificantDigits = 12 };

    /// <summary>Supplies format styles, cultures, and quantities for round-trip tests.</summary>
    public static IEnumerable<object[]> RoundTrips()
    {
        foreach (var style in Enum.GetValues<SIStyles>())
        {
            foreach (var culture in new[] { "", "de-DE", "fr-FR" })
            {
                foreach (var shorthand in new[] { false, true })
                {
                    for (var exponent = -30; exponent <= 30; exponent += 3)
                    {
                        foreach (var mantissa in new[] { -999.125, -1.25, 0, 1.25, 999.125 })
                            yield return new object[] { style, culture, shorthand, mantissa * System.Math.Pow(10, exponent) };
                    }
                }
            }
        }
    }

    /// <summary>Checks engineering notation across styles, cultures, and magnitudes.</summary>
    [Theory]
    [MemberData(nameof(RoundTrips))]
    public void RoundTripAcrossScales(SIStyles style, string culture, bool shorthand, double value)
    {
        var options = Options;
        options.SIStyle = style;
        options.NumberFormat = CultureInfo.GetCultureInfo(culture).NumberFormat;
        options.PrefixOrUnitAsDecimalSeparator = shorthand;
        
        var text = Formatter.Format(value, SIUnits.Volt, options);

        Assert.True(Parser.ParseStrict(text, SIUnits.Volt, options).Success, text);

        Close(value, Parser.ParseString(text, SIUnits.Volt, options), text);
    }

    /// <summary>Checks the numeric value of a supported literal.</summary>
    [Theory]
    [InlineData("2147483648 V", 2147483648d)]
    [InlineData("0.123456789012345 V", 0.123456789012345)]
    [InlineData(".5 V", .5)]
    [InlineData("-.5 V", -.5)]
    [InlineData("1E3 V", 1000)]
    [InlineData("1e-3 V", .001)]
    [InlineData("1E V", 1e18)]
    [InlineData("1daV", 10)]
    [InlineData("3u3", 3.3e-6)]
    [InlineData("1k5 V", 1500)]
    [InlineData("1V5", 1.5)]
    public void ParsesNumbers(string text, double expected) => Close(expected, Parser.ParseString(text, SIUnits.Volt, Options), text);

    /// <summary>Checks parsing and formatting at the extremes of the numeric range.</summary>
    [Theory]
    [InlineData(Double.Epsilon)]
    [InlineData(-Double.Epsilon)]
    [InlineData(Double.MaxValue)]
    [InlineData(Double.MinValue)]
    [InlineData(1e-300)]
    [InlineData(1e300)]
    public void ExtremeValuesRoundTrip(double value)
    {
        var text = Formatter.Format(value, SIUnits.Volt, Options);
        
        Close(value, Parser.ParseString(text, SIUnits.Volt, Options), text);
    }

    /// <summary>Converts alternate length units to the configured unit.</summary>
    [Theory]
    [InlineData("10in", .254)]
    [InlineData("10mil", .000254)]
    [InlineData("10cm", .1)]
    public void AlternateLengthUnits(string text, double expected)
        => Close(expected, SIUnits.Meter.Parse(text, new[] { Units.Inch, Units.Mil, Units.Centimeter }, CultureInfo.InvariantCulture), text);

    /// <summary>Converts temperature inputs including scale offsets.</summary>
    [Theory]
    [InlineData("0°C", 273.15)]
    [InlineData("-40°F", 233.15)]
    [InlineData("100°C", 373.15)]
    public void AlternateTemperatureUnits(string text, double expected)
        => Close(expected, SIUnits.Kelvin.Parse(text, new[] { Units.Celsius, Units.Fahrenheit }, CultureInfo.InvariantCulture), text);

    /// <summary>Checks both directions of the registered conversion functions.</summary>
    [Fact]
    public void ConversionDirectionsAgreeWithDefinitions()
    {
        Close(.0254, Units.Inch.ToBase(1));
        Close(1, Units.Inch.FromBase(.0254));
        Close(1, new ConvertExpression("[in>cm]").Evaluate(new[] { 1d / 2.54 }));
    }

    /// <summary>Checks lookup after replacing an alternate-unit definition.</summary>
    [Fact]
    public void ReplacingAlternateUnitInvalidatesLookup()
    {
        var units = new UnitOptions(SIUnits.Meter, new[] { Units.Inch });

        Parser.ParseString("1in", units, Options);
        
        units.AlternateUnits[0] = Units.Centimeter;
        
        Close(.01, Parser.ParseString("1cm", units, Options));
    }

    /// <summary>Evaluates an arithmetic expression with the configured unit.</summary>
    [Theory]
    [InlineData("2 + 3 * 4", 14)]
    [InlineData("2^3^2", 512)]
    [InlineData("1e3 + 2", 1002)]
    [InlineData("1e-3 + 2", 2.001)]
    [InlineData("2147483648 + 2", 2147483650)]
    [InlineData("sqrt(4)", 2)]
    [InlineData(".5 + .25", .75)]
    [InlineData("1k5 + 2k", 3500)]
    public void MathExpressions(string text, double expected) => Close(expected, new MathEvaluator().Evaluate(text, SIUnits.Volt, Options, null), text);

    /// <summary>Checks standard numeric format specifiers on unit-aware values.</summary>
    [Fact]
    public void StandardFormatSpecifiersArePreserved()
    {
        var provider = new TechnicalUnitsFormatProvider { FormattingOptions = Options };

        Assert.Equal("1.25", String.Format(provider, "{0:F2}", 1.25));
        Assert.Equal("0012", String.Format(provider, "{0:D4}", 12));
    }

    /// <summary>Checks prefix promotion when the rounded mantissa reaches one thousand.</summary>
    [Fact]
    public void FractionalRoundingPromotesPrefix()
    {
        var options = Options;
        options.FractionalPrecision = 2;

        Assert.Equal("1 kV", Formatter.Format(999.999, SIUnits.Volt, options));
    }

    /// <summary>Exercises the parser on an empty input.</summary>
    [Fact]
    public void EmptyInputDoesNotCrash()
    {
        Assert.Equal(0, Parser.ParseString("   ", SIUnits.Volt, Options));
    }

    /// <summary>Supplies registered units and values for round-trip tests.</summary>
    public static IEnumerable<object[]> UnitRoundTrips()
    {
        foreach (var unit in UnitsLocator.AllUnits)
        {
            foreach (var value in new[] { -1.25e-12, 0, 1.25, 1250, 1.25e18 })
                yield return new object[] { unit, value };
        }
    }

    /// <summary>Formats and parses a quantity with the specified registered unit.</summary>
    [Theory]
    [MemberData(nameof(UnitRoundTrips))]
    public void AllRegisteredUnitsRoundTrip(Unit unit, double value)
    {
        var text = Formatter.Format(value, unit, Options);

        Assert.True(Parser.ParseStrict(text, unit, Options).Success, text);

        Close(value, Parser.ParseString(text, unit, Options), unit.Name + ": " + text);
    }

    /// <summary>Evaluates unit-bearing literals with exponents.</summary>
    [Theory]
    [InlineData("1kV + 2V", 1002)]
    [InlineData("1.25kV + 2V", 1252)]
    [InlineData("1exaV + 2exaV", 3e18)]
    [InlineData("1E3 + 2", 1002)]
    [InlineData("1E-3 + 2", 2.001)]
    public void MathUnitsAndExponents(string text, double expected) => Close(expected, new MathEvaluator().Evaluate(text, SIUnits.Volt, Options, null), text);

    /// <summary>Evaluates a temperature expression in kelvins.</summary>
    [Fact]
    public void MathTemperatureConversion() => Close(373.15, new MathEvaluator().Evaluate("100°C", new UnitOptions(SIUnits.Kelvin, new[] { Units.Celsius }), Options, null));

    /// <summary>Checks that cloned formatting settings can change independently.</summary>
    [Fact]
    public void OptionsCloneIsIndependent()
    {
        var original = Options;
        var clone = original.Clone();
        
        clone.NumberFormat.NumberDecimalSeparator = ":";

        Assert.Equal(".", original.NumberFormat.NumberDecimalSeparator);
    }

    /// <summary>Checks validation of unsupported fractional precision.</summary>
    [Theory]
    [InlineData(-1)]
    [InlineData(16)]
    public void InvalidFractionalPrecisionIsRejected(int precision)
    {
        var options = Options;
        options.FractionalPrecision = precision;

        Assert.Throws<ArgumentOutOfRangeException>(() => Formatter.Format(1.5, SIUnits.Volt, options));
    }

    /// <summary>Checks the simple formatting and parsing helpers together.</summary>
    [Theory]
    [InlineData(1e-24)]
    [InlineData(1e-12)]
    [InlineData(-.00125)]
    [InlineData(1250)]
    [InlineData(1e24)]
    public void SimpleFormatRoundTrips(double value) => Close(value, SIUnits.Volt.Parse(SIUnits.Volt.FormatSimple(value), CultureInfo.InvariantCulture));

    /// <summary>Checks registered functions and unit conversions in expressions.</summary>
    [Theory]
    [InlineData("100 [°C>K]", 373.15)]
    [InlineData("1 [in>cm]", 2.54)]
    [InlineData("max(1;2)", 2)]
    [InlineData("max(1+2;4)", 4)]
    [InlineData("min(1;-2)", -2)]
    [InlineData("(1)+max(2;3)", 4)]
    public void MathFunctionsAndConversions(string text, double expected) => Close(expected, new MathEvaluator().Evaluate(text, SIUnits.Volt, Options, null), text);

    /// <summary>Checks powers of ten and neighboring floating-point values.</summary>
    [Fact]
    public void PowersAndNeighboursRoundTripOverDoubleRange()
    {
        for (var exponent = -300; exponent <= 300; exponent++)
        {
            foreach (var sign in new[] { -1, 1 })
            {
                var value = sign * System.Math.Pow(10, exponent);

                foreach (var nearby in new[] { value, Double.BitDecrement(value), Double.BitIncrement(value) })
                {
                    var text = Formatter.Format(nearby, SIUnits.Volt, Options);
                    
                    Close(nearby, Parser.ParseString(text, SIUnits.Volt, Options), text);
                }
            }
        }
    }

    /// <summary>Checks literal evaluation near numeric limits.</summary>
    [Theory]
    [InlineData("100000000000000000000e3", 1e23)]
    [InlineData("5e-324", Double.Epsilon)]
    public void MathLargeAndSubnormalLiterals(string text, double expected) => Close(expected, new MathEvaluator().Evaluate(text, SIUnits.Volt, Options, null), text);

    /// <summary>Parses quantities formatted with explicit signs and padding.</summary>
    [Fact]
    public void PaddingAndForcedSignsRoundTrip()
    {
        var options = Options;
        options.ForceSign = true;
        options.ForceDecimalSeparator = true;
        options.ZeroPrepad = 4;
        options.ZeroPostpad = 4;
        options.WhitePrepad = 6;
        options.WhitePostpad = 6;
        
        foreach (var value in new[] { -1250d, 0, 1250d })
        {
            var text = Formatter.Format(value, SIUnits.Volt, options);

            Assert.True(Parser.ParseStrict(text, SIUnits.Volt, options).Success, text);

            Close(value, Parser.ParseString(text, SIUnits.Volt, options), text);
        }
    }

    /// <summary>Verifies conversion functions for registered alternate units.</summary>
    [Fact]
    public void AllAlternateUnitsConvertThroughTheirFunctions()
    {
        foreach (var unit in UnitsLocator.AllUnits)
        {
            if (unit is not DerivedUnit derived)
                continue;

            var options = new UnitOptions(derived.BaseUnit, new[] { derived });

            foreach (var value in new[] { -10d, 0, 10d })
            {
                var text = value.ToString(CultureInfo.InvariantCulture) + " " + unit.Symbol;

                Close(derived.ToBase(value), Parser.ParseString(text, options, Options), text);

                // Offset conversions incur cancellation near zero; use an absolute temperature tolerance.
                if (derived.BaseUnit == SIUnits.Kelvin)
                    Assert.InRange(System.Math.Abs(value - derived.FromBase(derived.ToBase(value))), 0, 1e-12);
                else
                    Close(value, derived.FromBase(derived.ToBase(value)), text);
            }
        }
    }

    /// <summary>Checks shorthand fallback at the upper prefix boundary.</summary>
    [Fact]
    public void ShorthandRoundingBeyondLargestPrefixRoundTrips()
    {
        var options = Options;
        options.FractionalPrecision = 2;
        options.PrefixOrUnitAsDecimalSeparator = true;
        
        var text = Formatter.Format(999.999e24, SIUnits.Volt, options);
        
        Close(1e27, Parser.ParseString(text, SIUnits.Volt, options), text);
    }

    /// <summary>Checks duplicate detection across case variants of a function name.</summary>
    [Fact]
    public void DuplicateFunctionRegistrationIsCaseInsensitive()
    {
        var evaluator = new MathEvaluator();

        Assert.Throws<ArgumentException>(() => evaluator.RegisterFunction("SQRT", new FunctionExpression("sqrt")));

        Close(2, evaluator.Evaluate("SQRT(4)", SIUnits.Volt, Options, null));
    }

    internal static void Close(double expected, double actual, string? context = null)
    {
        Assert.True(Double.IsFinite(actual), $"{context}: expected {expected:R}, got {actual:R}");

        var tolerance = System.Math.Max(Double.Epsilon, System.Math.Abs(expected) * 2e-11);

        Assert.True(System.Math.Abs(expected - actual) <= tolerance, $"{context}: expected {expected:R}, got {actual:R}");

        if (expected != 0)
            Assert.NotEqual(0, actual);
    }
}
