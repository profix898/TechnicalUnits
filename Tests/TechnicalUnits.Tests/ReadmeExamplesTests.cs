using System.Globalization;
using TechnicalUnits.Extensions;
using TechnicalUnits.Formatting;
using TechnicalUnits.UnitDefinition;
using Xunit;
using static TechnicalUnits.Formatting.FormattableStringExtensions;

namespace TechnicalUnits.Tests;

/// <summary>Checks the published formatting and parsing examples.</summary>
public class ReadmeExamplesTests
{
    /// <summary>Checks the formatted strings shown in the README.</summary>
    [Fact]
    public void FormattingExamplesMatchTheDocumentedOutput()
    {
        Assert.Equal("3.3 mV", SIUnits.Volt.Format(.0033, cultureInfo: CultureInfo.InvariantCulture));
        Assert.Equal("1.5 MHz", SIUnits.Hertz.Format(1500000, cultureInfo: CultureInfo.InvariantCulture));
        Assert.Equal("1.23 km", SIUnits.Meter.Format(1.23e3, 2, CultureInfo.InvariantCulture));
        Assert.Equal("10.0 mT", SIUnits.Tesla.FormatSimple(.010));
        Assert.Equal("10.0 mT", SIUnits.Tesla.FormatSimple(.010, 1));

        var provider = new TechnicalUnitsFormatProvider
        {
            UnitOptions = SIUnits.Meter, FormattingOptions = new FormattingOptions { NumberFormat = CultureInfo.InvariantCulture.NumberFormat }
        };

        Assert.Equal("Value = 25 nm", SI($"Value = {25e-9:SI3}", provider));

        provider.UnitOptions = SIUnits.Volt;
        provider.FormattingOptions.FractionalPrecision = 2;

        Assert.Equal("Voltage = 3.3 mV", SI($"Voltage = {0.0033:SI}", provider));

        provider.FormattingOptions.ZeroPostpad = 2;

        Assert.Equal("Voltage = 3.30 mV", SI($"Voltage = {0.0033:SI}", provider));
    }

    /// <summary>Checks the diagnostic for the README's trailing-input example.</summary>
    [Fact]
    public void StrictParsingExampleReportsTheSuffix()
    {
        Assert.True(Parser.TryParse("1.5 kHz", SIUnits.Hertz, out var frequency));
        Assert.Equal(1500, frequency);

        var result = Parser.ParseStrict("1.5 kHz extra", SIUnits.Hertz);

        Assert.False(result.Success);
        Assert.Equal("extra", result.UnconsumedText);
    }
}
