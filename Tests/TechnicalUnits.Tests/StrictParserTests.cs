using System;
using System.Collections.Generic;
using System.Globalization;
using TechnicalUnits.Formatting;
using TechnicalUnits.Math;
using TechnicalUnits.UnitDefinition;
using Xunit;

namespace TechnicalUnits.Tests;

/// <summary>Checks strict numeric grammar and diagnostics.</summary>
public class StrictParserTests
{
    private static FormattingOptions Options => new() { NumberFormat = CultureInfo.InvariantCulture.NumberFormat };

    /// <summary>Checks failure diagnostics for invalid strict input.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("garbage")]
    [InlineData("1V junk")]
    [InlineData("1.2.3V")]
    [InlineData("1e")]
    [InlineData("1e+")]
    [InlineData("--1")]
    [InlineData("1 2")]
    [InlineData("1kkV")]
    [InlineData("1e9999")]
    [InlineData("1e99999999999999999999999")]
    [InlineData("1V2V")]
    [InlineData("1k2.3V")]
    public void RejectsMalformedInput(string? input)
    {
        Assert.False(Parser.TryParse(input, SIUnits.Volt, out var value, Options));
        Assert.Equal(0, value);

        var result = Parser.ParseStrict(input, SIUnits.Volt, Options);

        Assert.NotNull(result.ErrorMessage);
        Assert.InRange(result.ErrorPosition, 0, input?.Length ?? 0);
    }

    /// <summary>Checks that diagnostics identify the original trailing characters.</summary>
    [Fact]
    public void ReportsOriginalTrailingInput()
    {
        var result = Parser.ParseStrict(" 1 V junk", SIUnits.Volt, Options);

        Assert.False(result.Success);
        Assert.Equal(5, result.ErrorPosition);
        Assert.Equal(5, result.CharactersConsumed);
        Assert.Equal("junk", result.UnconsumedText);
    }

    /// <summary>Compares standalone and expression parsing of numeric literals.</summary>
    [Theory]
    [InlineData("1k5 V", 1500)]
    [InlineData("1.25e3 V", 1250)]
    [InlineData(".5V", .5)]
    [InlineData("1V5", 1.5)]
    [InlineData("1exa25V", 1.25e18)]
    [InlineData("1,25 V", 1.25)]
    [InlineData("1E V", 1e18)]
    [InlineData("5e-324V", Double.Epsilon)]
    public void TextAndExpressionLiteralsUseTheSameGrammar(string text, double expected)
    {
        var result = Parser.ParseStrict(text, SIUnits.Volt, Options);

        Assert.True(result.Success, result.ErrorMessage);

        RegressionTests.Close(expected, result.Value);
        RegressionTests.Close(expected, new MathEvaluator().Evaluate(text, SIUnits.Volt, Options, null));
    }

    /// <summary>Parses compound unit symbols inside arithmetic expressions.</summary>
    [Fact]
    public void CompoundUnitsAreRecognizedInsideExpressions()
    {
        var options = new UnitOptions(Units.ElectricField);

        Assert.Equal(3, new MathEvaluator().Evaluate("1 V/m + 2 V/m", options, Options, null));
    }

    /// <summary>Checks recovery and warnings from the tolerant parser.</summary>
    [Fact]
    public void TolerantApiStillRecoversAndReportsWarnings()
    {
        var warnings = new List<Exception>();

        Assert.Equal(5, Parser.ParseString("junk5", SIUnits.Volt, Options, warnings));
        Assert.NotEmpty(warnings);
        
        Assert.Equal(0, Parser.ParseString("", SIUnits.Volt, Options));
    }

    /// <summary>Checks explicit infinity and NaN input.</summary>
    [Theory]
    [InlineData("NaN", Double.NaN)]
    [InlineData("Infinity", Double.PositiveInfinity)]
    [InlineData("-Infinity", Double.NegativeInfinity)]
    public void ExplicitNonFiniteLiteralsAreSupported(string text, double expected)
    {
        Assert.True(Parser.TryParse(text + " V", SIUnits.Volt, out var value, Options));
        Assert.Equal(expected, value);
    }
}
