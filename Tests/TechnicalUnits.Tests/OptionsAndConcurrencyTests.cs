using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using TechnicalUnits.Formatting;
using TechnicalUnits.UnitDefinition;
using Xunit;

namespace TechnicalUnits.Tests;

/// <summary>Checks option isolation, lookup invalidation, and concurrent evaluation.</summary>
public class OptionsAndConcurrencyTests
{
    /// <summary>Checks alternate-unit lookup after each supported collection mutation.</summary>
    [Fact]
    public void EveryCollectionMutationRefreshesLookup()
    {
        var options = new UnitOptions(SIUnits.Meter);

        Assert.False(Parser.TryParse("1in", options, out _));

        options.AlternateUnits.Add(Units.Inch);

        Assert.True(Parser.TryParse("1in", options, out var inch));
        Assert.Equal(.0254, inch);

        options.AlternateUnits[0] = Units.Centimeter;

        Assert.False(Parser.TryParse("1in", options, out _));
        Assert.True(Parser.TryParse("1cm", options, out var cm));
        Assert.Equal(.01, cm);

        options.AlternateUnits.Insert(0, Units.Inch);
        options.AlternateUnits.Remove(Units.Centimeter);

        Assert.True(Parser.TryParse("1in", options, out _));

        options.AlternateUnits.Clear();

        Assert.False(Parser.TryParse("1in", options, out _));

        options.Unit = SIUnits.Second;

        Assert.True(Parser.TryParse("1s", options, out _));
        Assert.False(Parser.TryParse("1V", options, out _));
    }

    /// <summary>Checks argument validation for missing units.</summary>
    [Fact]
    public void NullUnitsAreRejected()
    {
        Assert.Throws<ArgumentNullException>(() => new UnitOptions(null!));
        Assert.Throws<ArgumentNullException>(() => new UnitOptions().AlternateUnits.Add(null!));
    }

    /// <summary>Evaluates independent editors concurrently.</summary>
    [Fact]
    public void ParallelControlEvaluationDoesNotShareMutableEvaluatorState()
    {
        var sharedControl = new TestControl();

        Parallel.For(0, 500, i =>
        {
            var control = i % 2 == 0 ? sharedControl : new TestControl();

            var value = control.ConvertTextToValue($"sqrt({i * i}) + 1kV");

            Assert.Equal(i + 1000d, value);
        });
    }

    /// <summary>Checks best-effort evaluation of malformed editor input.</summary>
    [Theory]
    [InlineData(false, "junk5", 5)]
    [InlineData(false, "1.2.3V", 1.2)]
    [InlineData(true, "1.2.3V + 2V", 3.2)]
    [InlineData(true, "1e+ + 2V", 3)]
    public void ControlsRecoverMalformedQuantities(bool math, string text, double expected)
    {
        var control = new TestControl { EnableMath = math };
        var warnings = new List<Exception>();

        Assert.Equal(expected, control.ConvertTextToValue(text, warnings));
        Assert.NotEmpty(warnings);
    }

    private sealed class TestControl : ITechnicalUnitsControl
    {
        public FormattingOptions FormattingOptions { get; set; } = new() { NumberFormat = CultureInfo.InvariantCulture.NumberFormat };

        public UnitOptions UnitOptions { get; set; } = new(SIUnits.Volt);

        public bool EnableMath { get; set; } = true;

        public double Minimum { get; set; } = Double.MinValue;

        public double Maximum { get; set; } = Double.MaxValue;

        public bool ClipValueToMinMax { get; set; } = true;

        public double Increment { get; set; } = 1;

        public double IncrementMult { get; set; } = 10;

        public bool IsReadOnly => false;

        public double Value { get; set; }

        public string Text => "";
    }
}
