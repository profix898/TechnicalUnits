using System;
using System.Collections.Generic;
using TechnicalUnits.Internal;

namespace TechnicalUnits.Formatting;

/// <summary>Parses SI quantities using a shared numeric grammar for text and math expressions.</summary>
public static class Parser
{
    /// <summary>Parses an entire quantity without silently discarding malformed or trailing input.</summary>
    /// <remarks>Invalid text is reported in the result. Invalid option objects are programming errors and may throw.</remarks>
    /// <param name="text">Input text; null and empty input produce a failed result.</param>
    /// <param name="unitOptions">Expected unit and permitted alternate units.</param>
    /// <param name="formattingOptions">Culture and display conventions, or the default options.</param>
    /// <returns>The value, consumed length, and an error location with any remaining text.</returns>
    public static ParseResult ParseStrict(string? text, UnitOptions unitOptions, FormattingOptions? formattingOptions = null)
    {
        if (unitOptions == null)
            throw new ArgumentNullException(nameof(unitOptions));
        
        text ??= String.Empty;
        var input = text;
        var scanner = new NumericParser(i => i < input.Length ? input[i] : -1, unitOptions, formattingOptions ?? FormattingOptions.Default);
        var success = scanner.Read(out var value, out var consumed, out var errorPosition, out var error);
        if (success && consumed != input.Length)
        {
            success = false;
            errorPosition = consumed;
            error = "Unexpected trailing input.";
        }
        
        return new ParseResult(success, success ? value : 0, success ? consumed : System.Math.Min(consumed, errorPosition),
                               errorPosition, error, success ? String.Empty : input.Substring(errorPosition));
    }

    /// <summary>Attempts to parse an entire quantity, returning false and zero for invalid text.</summary>
    public static bool TryParse(string? text, UnitOptions unitOptions, out double value, FormattingOptions? formattingOptions = null)
    {
        var result = ParseStrict(text, unitOptions, formattingOptions);
        value = result.Value;
        
        return result.Success;
    }

    /// <summary>Parses a quantity, making a best-effort attempt to recover incomplete or malformed user input.</summary>
    /// <remarks>Use <see cref="ParseStrict" /> or <see cref="TryParse" /> to validate input. Warnings describe recovery.</remarks>
    public static double ParseString(string strValue, UnitOptions unitOptions, FormattingOptions? formattingOptions = null, List<Exception>? warnings = null)
    {
        if (strValue == null)
            throw new ArgumentNullException(nameof(strValue));
        
        var result = ParseStrict(strValue, unitOptions, formattingOptions);
        if (result.Success)
            return result.Value;
        
        warnings?.Add(new FormatException($"{result.ErrorMessage} Position {result.ErrorPosition}."));
        
        return TolerantParser.ParseString(strValue, unitOptions, formattingOptions, warnings);
    }

    internal static double ParseStream(StringReaderLookahead reader, UnitOptions units, FormattingOptions format, List<Exception>? warnings = null)
    {
        var scanner = new NumericParser(reader.Peek, units, format);
        var success = scanner.Read(out var value, out var consumed, out _, out _);

        // Preserve recognized compound units and exponent signs. Only recover within
        // this literal: arithmetic operators, function arguments and groups stay intact.
        var length = consumed;
        while (reader.Peek(length) >= 0 && "+-*/^();[]".IndexOf((char) reader.Peek(length)) < 0)
            length++;
        
        if (success && length == consumed)
        {
            reader.ReadStr(consumed);
            
            return value;
        }
        
        return ParseString(reader.ReadStr(length), units, format, warnings);
    }
}
