using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TechnicalUnits.Internal;
using TechnicalUnits.UnitDefinition;
using static TechnicalUnits.Internal.CharMatchHelper;

namespace TechnicalUnits.Formatting;

/// <summary>Best-effort recovery for incomplete or malformed user-entered quantities.</summary>
/// <remarks>The shared scanner handles valid quantities; this parser recovers usable values and reports warnings.</remarks>
internal static class TolerantParser
{
    #region Nested Type: ParserState

    #region Nested type: ParserState

    private class ParserState
    {
        public readonly StringBuilder chrStr = new StringBuilder();
        public readonly StringBuilder decStr = new StringBuilder();
        public readonly List<Exception> warnings = [];

        public DerivedUnit? alternateUnit;

        public ParserPartEnum currentPart = ParserPartEnum.PreDecPart;
        public double preDecVal;
        public double postDecVal;

        public int sign = 1;
        public bool siPrefixFound;

        public int exp;
        public int expSign = 1;
    }

    #endregion

    #endregion

    #region Parse

    /// <summary>
    /// Parses a string representation of a value with optional unit and SI prefix.
    /// </summary>
    /// <param name="strValue">The string to parse.</param>
    /// <param name="unitOptions">The unit options for parsing.</param>
    /// <param name="formattingOptions">The formatting options (default: <see cref="FormattingOptions.Default" />).</param>
    /// <param name="warnings">An optional list to collect parsing warnings.</param>
    /// <returns>The parsed numeric value, converted to the base unit.</returns>
    public static double ParseString(string strValue, UnitOptions unitOptions, FormattingOptions? formattingOptions = null, List<Exception>? warnings = null)
    {
        formattingOptions ??= FormattingOptions.Default;

        var special = strValue.Trim();
        var symbol = unitOptions.Unit.Symbol;
        if (symbol.Length > 0 && special.EndsWith(symbol, StringComparison.Ordinal))
            special = special.Substring(0, special.Length - symbol.Length).TrimEnd();
        if (special == "∞" || special == "+∞" || special.Equals("Infinity", StringComparison.OrdinalIgnoreCase)
            || special.Equals("+Infinity", StringComparison.OrdinalIgnoreCase) || special == formattingOptions.NumberFormat.PositiveInfinitySymbol)
            return Double.PositiveInfinity;
        if (special == "-∞" || special.Equals("-Infinity", StringComparison.OrdinalIgnoreCase) || special == formattingOptions.NumberFormat.NegativeInfinitySymbol)
            return Double.NegativeInfinity;
        if (special.Equals("NaN", StringComparison.OrdinalIgnoreCase) || special == formattingOptions.NumberFormat.NaNSymbol)
            return Double.NaN;

        // Append a trailing space as a sentinel to force the state machine to finalize
        // pending accumulation states (e.g., PreDecNum) when the input ends with digits.
        var state = ParseStringInternal(strValue.Trim() + " ", unitOptions, formattingOptions ?? FormattingOptions.Default);

        double value;
        if (state.postDecVal != 0)
            value = state.preDecVal + state.postDecVal;
        else
            value = state.preDecVal;

        warnings?.AddRange(state.warnings);

        // Parse mantissa and exponent together so subnormal powers do not underflow first.
        var scaled = Scale(state.sign * value, state.expSign * state.exp);
        
        return state.alternateUnit?.ToBase(scaled) ?? scaled;
    }

    private static double Scale(double value, int exponent)
    {
        if (exponent == 0 || Double.IsInfinity(value) || Double.IsNaN(value))
            return value;
        
        var mantissa = value.ToString("R", CultureInfo.InvariantCulture);
        var index = mantissa.IndexOf('E');
        if (index >= 0)
        {
            exponent = checked(exponent + Int32.Parse(mantissa.Substring(index + 1), CultureInfo.InvariantCulture));
            mantissa = mantissa.Substring(0, index);
        }
        
        return Double.Parse(mantissa + "e" + exponent.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
    }

    private static ParserState ParseStringInternal(string strValue, UnitOptions unitOptions, FormattingOptions formattingOptions)
    {
        var state = new ParserState();

        if (strValue.Length <= 0)
            return state;

        var i = 0;
        var oldState = ParserPartEnum.EndOfStrPart;
        var oldi = i;

        DiscoverUnitAtEndOfString(ref strValue, unitOptions, formattingOptions, state);
        if (Double.TryParse(strValue, NumberStyles.Float, formattingOptions.NumberFormat, out var numeric))
        {
            state.preDecVal = numeric;
            
            return state;
        }

        while (state.currentPart != ParserPartEnum.EndOfStrPart && i < strValue.Length)
        {
            var ch = strValue[i];

            if (oldState == state.currentPart && oldi == i)
                throw new Exception("Internal Error: Neither state nor i have changed during a loop run.");

            oldState = state.currentPart;
            oldi = i;

            string str;
            int exp;
            switch (state.currentPart)
            {
                case ParserPartEnum.PreDecPart:
                    if (IsDecSep(ch.ToString(), formattingOptions))
                    {
                        state.currentPart = ParserPartEnum.DecSepPart;
                        break;
                    }
                    if (IsSign(ch))
                    {
                        state.currentPart = ParserPartEnum.PreDecSign;
                        break;
                    }

                    if (IsNumeric(ch))
                    {
                        state.currentPart = ParserPartEnum.PreDecNum;
                        break;
                    }

                    i++; // Ignore unknown character
                    state.warnings.Add(new UnknownCharacterException($"Unknown character '{ch}' ignored in PreDecPart.", ch));
                    break;

                case ParserPartEnum.PreDecSign:
                    if (IsDecSep(ch.ToString(), formattingOptions))
                    {
                        state.currentPart = ParserPartEnum.DecSepPart;
                        break;
                    }
                    if (IsSign(ch))
                    {
                        if (IsNegativeSign(ch))
                            state.sign *= -1;
                        i++;
                        break;
                    }

                    if (IsNumeric(ch))
                    {
                        state.currentPart = ParserPartEnum.PreDecNum;
                        break;
                    }

                    i++;
                    state.warnings.Add(new UnknownCharacterException($"Unknown character '{ch}' ignored in PreDecSign.", ch));
                    break;

                case ParserPartEnum.PreDecNum:
                    if (IsNumeric(ch))
                    {
                        state.decStr.Append(ch); // Append the number to the decStr
                        i++;
                        break;
                    }

                    if (!Double.TryParse(state.decStr.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var preDecVal))
                    {
                        state.warnings.Add(new FormatException($"Failed to parse pre-decimal value: '{state.decStr}'."));
                        preDecVal = 0;
                    }
                    state.preDecVal = preDecVal;
                    state.decStr.Clear();
                    state.currentPart = ParserPartEnum.DecSepPart;
                    break;

                case ParserPartEnum.DecSepPart:
                    str = state.chrStr.ToString();
                    if (SIPrefixes.IsSIPrefix(str, out exp) && !(SIPrefixes.IsExpPrefix(str) && (IsNumeric(ch) || IsSign(ch))))
                    {
                        // Check a more 'greedy' variety to avoid mistaking prefix words for single chars
                        FindGreedySIMatch(strValue, state, ref i, ref exp);

                        state.exp += exp;
                        state.chrStr.Clear(); // Reset the appending
                        state.currentPart = ParserPartEnum.PostDecPart;
                        state.siPrefixFound = true;
                        break;
                    }

                    if (SIPrefixes.IsExpPrefix(str) && (IsNumeric(ch) || IsSign(ch)))
                    {
                        state.chrStr.Clear(); // Reset the appending
                        state.currentPart = ParserPartEnum.ExpPart;
                        break;
                    }

                    if (IsDecSep(str, formattingOptions))
                    {
                        state.chrStr.Clear(); // Reset the appending
                        state.currentPart = ParserPartEnum.PostDecPart;
                        break;
                    }

                    if (MatchUnit(str, unitOptions, state) > 0)
                    {
                        state.chrStr.Clear(); // Reset the appending
                        state.currentPart = ParserPartEnum.PostDecPart;
                        break;
                    }

                    if (IsNumeric(ch)) // This has to happen after the string is checked, since str is one character behind ch
                    {
                        // Should not happen on first iteration. Should also not happen on later iterations, since DecSep or ParseStreamHandleUnit should have advanced the state before the postDec part begins.
                        state.warnings.Add(new UnexpectedSyntaxException($"Discarding '{state.chrStr
                        }' as it could not be identified as either SI symbol or unit (or a combination of both), followed by a number.", state.currentPart,
                                                                         state.chrStr.ToString()));
                        state.chrStr.Clear(); // Discard unidentifiable decSep
                        state.currentPart = ParserPartEnum.PostDecPart;
                        break;
                    }

                    if (!IsBlank(ch))
                        state.chrStr.Append(ch); // Append for next run
                    i++;
                    break;

                case ParserPartEnum.PostDecPart:
                    str = state.chrStr.ToString();
                    if (!state.siPrefixFound && SIPrefixes.IsSIPrefix(str, out exp) && !(SIPrefixes.IsExpPrefix(str) && (IsNumeric(ch) || IsSign(ch))))
                    {
                        // Check a more 'greedy' variety to avoid mistaking prefix words for single chars
                        FindGreedySIMatch(strValue, state, ref i, ref exp);

                        state.exp += exp;
                        state.expSign = 1;
                        state.chrStr.Clear(); // Reset the appending
                        state.currentPart = ParserPartEnum.SuffixPart;
                        state.siPrefixFound = true;
                        break;
                    }

                    if (SIPrefixes.IsExpPrefix(str) && (IsNumeric(ch) || IsSign(ch)))
                    {
                        state.chrStr.Clear(); // Reset the appending
                        state.currentPart = ParserPartEnum.ExpPart;
                        break;
                    }

                    if (MatchUnit(str, unitOptions, state) > 0)
                    {
                        state.chrStr.Clear(); // Reset the appending
                        state.currentPart = ParserPartEnum.SuffixPart;
                        break;
                    }

                    if (IsNumeric(ch))
                    {
                        state.currentPart = ParserPartEnum.PostDecNum;
                        break;
                    }

                    if (!IsBlank(ch))
                        state.chrStr.Append(ch); // Append for next run

                    i++;
                    break;

                case ParserPartEnum.PostDecNum:
                    if (IsNumeric(ch))
                    {
                        state.decStr.Append(ch); // Append for next run
                        i++;
                        break;
                    }

                    if (!Double.TryParse("0." + state.decStr, NumberStyles.Float, CultureInfo.InvariantCulture, out var postDecVal))
                    {
                        state.warnings.Add(new FormatException($"Failed to parse post-decimal value: '{state.decStr}'."));
                        postDecVal = 0;
                    }
                    state.postDecVal = postDecVal;
                    state.decStr.Clear();
                    state.currentPart = ParserPartEnum.PostPostDecPart;
                    break;

                case ParserPartEnum.PostPostDecPart:
                    str = state.chrStr.ToString();
                    if (!state.siPrefixFound && SIPrefixes.IsSIPrefix(str, out exp) && !(SIPrefixes.IsExpPrefix(str) && (IsNumeric(ch) || IsSign(ch))))
                    {
                        // Check a more 'greedy' variety to avoid mistaking prefix words for single chars
                        FindGreedySIMatch(strValue, state, ref i, ref exp);

                        state.exp += exp;
                        state.expSign = 1;
                        state.chrStr.Clear(); // Reset the appending
                        state.currentPart = ParserPartEnum.SuffixPart;
                        state.siPrefixFound = true;
                        break;
                    }

                    if (SIPrefixes.IsExpPrefix(str) && (IsNumeric(ch) || IsSign(ch)))
                    {
                        state.chrStr.Clear(); // Reset the appending
                        state.currentPart = ParserPartEnum.ExpPart;
                        break;
                    }

                    if (MatchUnit(str, unitOptions, state) > 0)
                    {
                        state.chrStr.Clear(); // Reset the appending
                        state.currentPart = ParserPartEnum.EndOfStrPart;
                        break;
                    }

                    if (IsNumeric(ch))
                    {
                        state.warnings.Add(new UnexpectedSyntaxException($"Unexpected numeric '{ch}' in PostPostDecPart (unsupported syntax).", state.currentPart, str + ch));
                        state.currentPart = ParserPartEnum.EndOfStrPart;
                        break;
                    }

                    if (!IsBlank(ch))
                        state.chrStr.Append(ch); // Append for next run
                    i++;
                    break;

                case ParserPartEnum.ExpPart:
                    if (IsSign(ch))
                    {
                        state.currentPart = ParserPartEnum.ExpSign;
                        break;
                    }

                    if (IsNumeric(ch))
                    {
                        state.currentPart = ParserPartEnum.ExpNum;
                        break;
                    }

                    i++;
                    state.warnings.Add(new UnknownCharacterException($"Unknown character '{ch}' ignored in ExpPart.", ch));
                    break;

                case ParserPartEnum.ExpSign:
                    if (IsSign(ch))
                    {
                        if (IsNegativeSign(ch))
                            state.expSign *= -1;
                        i++;
                        break;
                    }

                    state.currentPart = ParserPartEnum.ExpNum;
                    break;

                case ParserPartEnum.ExpNum:
                    if (IsNumeric(ch))
                    {
                        state.decStr.Append(ch); // Append for next run
                        i++;
                        break;
                    }

                    if (!Int32.TryParse(state.decStr.ToString(), out var expVal))
                    {
                        state.warnings.Add(new FormatException($"Failed to parse exponent value: '{state.decStr}'."));
                        expVal = 0;
                    }
                    state.exp += state.expSign * expVal;
                    state.expSign = 1;
                    state.decStr.Clear();
                    state.currentPart = ParserPartEnum.SuffixPart;
                    break;

                case ParserPartEnum.SuffixPart:
                    str = state.chrStr.ToString();
                    if (!state.siPrefixFound && SIPrefixes.IsSIPrefix(str, out exp) && !(SIPrefixes.IsExpPrefix(str) && (IsNumeric(ch) || IsSign(ch))))
                    {
                        // Check a more 'greedy' variety to avoid mistaking prefix words for single chars
                        FindGreedySIMatch(strValue, state, ref i, ref exp);

                        state.exp += exp;
                        state.expSign = 1;
                        state.chrStr.Clear(); // Reset the appending
                        state.currentPart = ParserPartEnum.UnitPart;
                        state.siPrefixFound = true;
                        break;
                    }

                    if (MatchUnit(str, unitOptions, state) > 0)
                    {
                        state.chrStr.Clear(); // Reset the appending
                        state.currentPart = ParserPartEnum.EndOfStrPart;
                        break;
                    }

                    if (IsNumeric(ch))
                    {
                        state.warnings.Add(new UnexpectedSyntaxException($"Unexpected numeric '{ch}' in Suffix (unsupported syntax).", state.currentPart, str + ch));
                        state.currentPart = ParserPartEnum.EndOfStrPart;
                        break;
                    }

                    if (!IsBlank(ch))
                        state.chrStr.Append(ch); // Append for next run
                    i++;
                    break;

                case ParserPartEnum.UnitPart:
                    str = state.chrStr.ToString();
                    if (MatchUnit(str, unitOptions, state) > 0)
                    {
                        state.chrStr.Clear(); // Reset the appending
                        state.currentPart = ParserPartEnum.EndOfStrPart;
                        break;
                    }

                    if (IsNumeric(ch))
                    {
                        state.warnings.Add(new UnexpectedSyntaxException($"Unexpected numeric '{ch}' in UnitPart (unsupported syntax).", state.currentPart, str + ch));
                        state.currentPart = ParserPartEnum.EndOfStrPart;
                    }

                    if (!IsBlank(ch))
                        state.chrStr.Append(ch); // Append for next run
                    i++;
                    break;

                case ParserPartEnum.EndOfStrPart:
                    // Just wait for the string to finish
                    i++;
                    break;

                default:
                    throw new InvalidOperationException("Internal Error: ParsePart is in an invalid state.");
            }
        }

        return state;
    }

    #endregion

    #region SIUnitMatch

    private static int MatchUnit(string text, UnitOptions options, ParserState state)
    {
        foreach (var unit in options.GetSortedUnits())
        {
            if (!StrEndsWithPattern(text, unit.Symbol))
                continue;
            if (!ReferenceEquals(unit.BaseUnit, options.Unit))
                throw new AmbiguousUnitException("No conversion to the selected base unit available.", unit);
            
            state.alternateUnit = unit;
            
            return unit.Symbol.Length;
        }
        
        return 0;
    }

    private static int DiscoverUnitAtEndOfString(ref string strValue, UnitOptions unitOptions, FormattingOptions formattingOptions, ParserState state)
    {
        var trimmed = strValue.TrimEnd();
        if (trimmed.Length == 0)
            return 0;
        
        foreach (var unit in unitOptions.GetSortedUnits())
        {
            if (unit.Symbol.Length == 0)
                continue;
            
            var index = trimmed.LastIndexOf(unit.Symbol, StringComparison.Ordinal);
            if (index < 0 || (formattingOptions.UnitMustBeAtEnd && index + unit.Symbol.Length != trimmed.Length))
                continue;
            
            MatchUnit(unit.Symbol, unitOptions, state);
            strValue = trimmed.Remove(index, unit.Symbol.Length) + " ";
            
            return 1;
        }
        
        return 0;
    }

    private static void FindGreedySIMatch(string strValue, ParserState state, ref int i, ref int exp)
    {
        var k = i;
        var expAlt = 0;
        var lenAlt = 0;

        // Use a local builder to avoid mutating state.chrStr during lookahead
        var greedyStr = new StringBuilder(state.chrStr.ToString());

        while (k < strValue.Length && !IsNumeric(strValue[k]))
        {
            greedyStr.Append(strValue[k]);

            if (SIPrefixes.IsSIPrefix(greedyStr.ToString(), out var expAltTmp))
            {
                lenAlt = k;
                expAlt = expAltTmp;
            }
            k++;
        }

        if (expAlt != 0)
        {
            exp = expAlt;
            i = lenAlt + 1; // Continue after the greedy match
        }
    }

    #endregion
}
