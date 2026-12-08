using System;
using System.Globalization;
using TechnicalUnits.Formatting;
using TechnicalUnits.UnitDefinition;
using Xunit;

namespace TechnicalUnits.Tests;

/// <summary>Checks the representation of small, extreme, and nonfinite quantities.</summary>
public class FormatterTests
{
    /// <summary>Checks significant-digit rounding for small quantities.</summary>
    [Theory]
    [InlineData(50e-12, "50 pF")]
    [InlineData(1e-12, "1 pF")]
    [InlineData(1e-24, "1 yF")]
    [InlineData(-50e-12, "-50 pF")]
    [InlineData(0, "0 F")]
    [InlineData(1.234567e-12, "1.23457 pF")]
    public void SignificantDigitsPreserveSmallQuantities(double value, string expected)
    {
        var options = new FormattingOptions { NumberFormat = CultureInfo.InvariantCulture.NumberFormat, FractionalPrecision = 6 };
        var units = new UnitOptions(SIUnits.Farad);

        var text = Formatter.Format(value, units, options);

        Assert.Equal(expected, text);
        Assert.InRange(System.Math.Abs(Parser.ParseString(text, units, options) - value), 0, System.Math.Max(Double.Epsilon, System.Math.Abs(value) * 4e-6));
    }

    /// <summary>Parses formatted infinities and NaN.</summary>
    [Theory]
    [InlineData(Double.PositiveInfinity)]
    [InlineData(Double.NegativeInfinity)]
    [InlineData(Double.NaN)]
    public void NonFiniteValuesRoundTrip(double value)
    {
        foreach (var culture in new[] { CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("de-DE") })
        {
            var options = new FormattingOptions { NumberFormat = culture.NumberFormat };
            var units = new UnitOptions(SIUnits.Ohm);

            Assert.Equal(value, Parser.ParseString(Formatter.Format(value, units, options), units, options));
        }
    }

    /// <summary>Checks that formatting retains finite, nonzero extreme values.</summary>
    [Theory]
    [InlineData(Double.Epsilon)]
    [InlineData(Double.MaxValue)]
    public void ExtremeFiniteValuesRemainFiniteAndNonzero(double value)
    {
        var text = Formatter.Format(value, new UnitOptions(SIUnits.Farad), new FormattingOptions { NumberFormat = CultureInfo.InvariantCulture.NumberFormat });

        Assert.DoesNotContain("NaN", text);
        Assert.DoesNotContain("Infinity", text);
        Assert.DoesNotContain("∞", text);
        Assert.NotEqual("0 F", text);
    }
}
