using System;
using System.Globalization;
using System.Text;
using TechnicalUnits.Internal;
using static System.Math;
using static TechnicalUnits.Internal.MathHelper;

namespace TechnicalUnits.Formatting;

/// <summary>
/// Formats numeric values with SI prefixes, unit symbols, and configurable padding/separators.
/// </summary>
/// <remarks>
/// The formatter outputs values using multiples-of-three exponents (k, M, G, …, m, µ, n, …).
/// Non-standard SI prefixes such as centi or hecto are <b>not</b> emitted.
/// The <see cref="Parser" /> can, however, <em>accept</em> any SI prefix on input.
/// </remarks>
public static class Formatter
{
    #region Format

    /// <summary>
    /// Formats <paramref name="value" /> with the specified unit and formatting options.
    /// </summary>
    /// <param name="value">The numeric value to format.</param>
    /// <param name="unitOptions">Unit and alternate-unit configuration.</param>
    /// <param name="formattingOptions">Display/formatting options (default: <see cref="FormattingOptions.Default" />).</param>
    /// <returns>A formatted string containing the value, SI prefix, and unit symbol.</returns>
    public static string Format(double value, UnitOptions unitOptions, FormattingOptions? formattingOptions = null) => Format(value, unitOptions, formattingOptions, null, out _);

    /// <summary>Formats the quantity and maps the selected base-ten exponent to a character in the displayed mantissa.</summary>
    internal static string Format(double value, UnitOptions unitOptions, FormattingOptions? formattingOptions,
                                  int? selectedPower, out int digitIndex)
    {
        digitIndex = -1;
        formattingOptions ??= FormattingOptions.Default;

        if (Double.IsNaN(value) || Double.IsInfinity(value))
            return value.ToString(formattingOptions.NumberFormat) + formattingOptions.SISeparator + unitOptions.Unit;

        if (formattingOptions.FractionalPrecision < 0 || formattingOptions.FractionalPrecision > 15)
            throw new ArgumentOutOfRangeException(nameof(formattingOptions.FractionalPrecision));

        // Shorthand requires an actual SI prefix. Outside that range use scientific notation.
        if (formattingOptions.PrefixOrUnitAsDecimalSeparator && value != 0 && (Abs(value) < 1e-24 || Abs(value) >= 1e27))
        {
            formattingOptions = formattingOptions.Clone();
            formattingOptions.SIStyle = SIStyles.SIStyleFloat;
        }

        if (selectedPower is int power)
        {
            formattingOptions = formattingOptions.Clone();
            var order = value == 0 ? power : (int) Floor(Log10(Abs(value)));
            formattingOptions.SignificantDigits = Max(formattingOptions.SignificantDigits, Min(15, order - power + 1));
            
            var scale = value == 0 ? 0 : 3 * (int) Floor(order / 3.0);
            formattingOptions.FractionalPrecision = Max(formattingOptions.FractionalPrecision, Min(15, scale - power));
        }

        int sign;

        if (value < 0)
        {
            value *= -1;
            sign = -1;
        }
        else
            sign = 1;

        // Round to significant digits
        // Decimal-place rounding destroys small quantities (e.g. picofarads).
        // General-format rounding retains significant digits across the double range.
        var digits = Max(1, Min(15, formattingOptions.SignificantDigits));
        var rounded = Double.Parse(value.ToString("G" + digits, CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
        if (!Double.IsInfinity(rounded))
            value = rounded;

        // Case: SIStyleFloat (simple number formatting)
        if (formattingOptions.SIStyle == SIStyles.SIStyleFloat || (value != 0 && (value < 1e-306 || value >= 1e306)))
        {
            var numeric = (sign * value).ToString($"g{digits:D}", formattingOptions.NumberFormat);

            // Rounding MaxValue to fewer digits may produce an unrepresentable number.
            if (Double.IsInfinity(Double.Parse(numeric, formattingOptions.NumberFormat)))
                numeric = (sign * value).ToString("R", formattingOptions.NumberFormat);
            if (sign > 0 && formattingOptions.ForceSign)
                numeric = formattingOptions.NumberFormat.PositiveSign + numeric;
            
            if (selectedPower is int decimalPower)
            {
                var exponentIndex = numeric.IndexOfAny(['E', 'e']);
                var exponent = exponentIndex < 0 ? 0 : Int32.Parse(numeric.Substring(exponentIndex + 1), formattingOptions.NumberFormat);
                var suffix = exponentIndex < 0 ? String.Empty : numeric.Substring(exponentIndex);
                var mantissa = exponentIndex < 0 ? numeric : numeric.Substring(0, exponentIndex);
                
                var separator = formattingOptions.NumberFormat.NumberDecimalSeparator;
                var point = mantissa.IndexOf(separator, StringComparison.Ordinal);
                if (point < 0)
                    point = mantissa.Length;
                
                var offset = decimalPower - exponent;
                if (offset >= 0)
                {
                    var first = 0;
                    while (first < point && !Char.IsDigit(mantissa[first]))
                        first++;
                    
                    var padding = Max(0, offset + 1 - (point - first));
                    mantissa = mantissa.Insert(first, new string('0', padding));
                    digitIndex = point + padding - 1 - offset;
                }
                else
                {
                    if (point == mantissa.Length)
                        mantissa += separator;
                    digitIndex = point + separator.Length - offset - 1;
                    mantissa = mantissa.PadRight(Max(mantissa.Length, digitIndex + 1), '0');
                }
                
                numeric = mantissa + suffix;
            }
            
            var resultString = new StringBuilder(numeric);
            resultString.Append(formattingOptions.UnitSeparator);
            resultString.Append(unitOptions.Unit);

            return resultString.ToString();
        }

        // Determine the exponent multiples of 3 that matches the value
        var exp3 = GetExp3Value(value);

        // Remove the exponent from the number
        value /= Pow(1000.0, exp3);

        // There should be a maximum of 3 places before the double
        if (Abs(value) > 1000.000000001)
            throw new InvalidOperationException("Internal Error: More than three orders of magnitude before the decimal separator.");

        // Correct logarithm boundary error before rounding the scaled mantissa.
        if (value >= 1000)
        {
            value /= 1000;
            exp3++;
        }
        else if (value > 0 && value < 1)
        {
            value *= 1000;
            exp3--;
        }
        
        value = Round(value, formattingOptions.FractionalPrecision);
        if (value >= 1000)
        {
            value /= 1000;
            exp3++;
        }

        // Rounding can cross the largest prefix even if the original value was inside it.
        if (formattingOptions.PrefixOrUnitAsDecimalSeparator && (exp3 < -8 || exp3 > 8))
        {
            var fallback = formattingOptions.Clone();
            fallback.SIStyle = SIStyles.SIStyleFloat;

            return Format(sign * value * Pow(1000, exp3), unitOptions, fallback, selectedPower, out digitIndex);
        }

        if (selectedPower is int selected)
        {
            var relative = selected - (3 * exp3);
            formattingOptions.ZeroPrepad = Max(formattingOptions.ZeroPrepad, relative + 1);
            formattingOptions.ZeroPostpad = Max(formattingOptions.ZeroPostpad, -relative);
        }

        var preDec = Truncate(value);
        var postDec = value - Truncate(value);
        var fractionalScale = Pow(10, formattingOptions.FractionalPrecision);
        postDec = Round(postDec * fractionalScale);

        if (postDec >= fractionalScale)
        {
            // Fix late roundoff error due to float precision
            var postDecFix = Floor(postDec) / fractionalScale;
            preDec += postDecFix;
            postDec -= Floor(postDecFix) * fractionalScale;
        }

        var preDecStr = preDec.ToString(CultureInfo.InvariantCulture);

        var isPostDecEmpty = postDec == 0;

        string postDecStr;
        if (!isPostDecEmpty)
        {
            var postDecStrBuilder = new StringBuilder(postDec.ToString(CultureInfo.InvariantCulture));
            while (postDecStrBuilder.Length < formattingOptions.FractionalPrecision)
                postDecStrBuilder.Insert(0, "0");

            postDecStr = postDecStrBuilder.ToString().TrimEnd('0');
        }
        else
            postDecStr = String.Empty;

        var resultStrBuilder = new StringBuilder(postDecStr, postDecStr.Length + Max(formattingOptions.WhitePostpad, formattingOptions.ZeroPostpad));
        var padLength = formattingOptions.ZeroPostpad - resultStrBuilder.Length;
        if (padLength > 0)
        {
            resultStrBuilder.Append(new string('0', padLength));
            isPostDecEmpty = false;
        }

        padLength = formattingOptions.WhitePostpad - resultStrBuilder.Length;
        if (padLength > 0)
            resultStrBuilder.Append(new string(' ', padLength));

        postDecStr = resultStrBuilder.ToString();

        resultStrBuilder = new StringBuilder(preDecStr, Max(formattingOptions.WhitePrepad, formattingOptions.ZeroPrepad));
        padLength = formattingOptions.ZeroPrepad - resultStrBuilder.Length;
        if (padLength > 0)
            resultStrBuilder.Insert(0, new string('0', padLength));

        padLength = formattingOptions.WhitePrepad - resultStrBuilder.Length;
        if (padLength > 0)
            resultStrBuilder.Insert(0, new string(' ', padLength));

        if (sign < 0)
            resultStrBuilder.Insert(0, '-');
        else if (formattingOptions.ForceSign)
            resultStrBuilder.Insert(0, '+');

        string decSepStr;
        var unitPlaced = false;
        if (formattingOptions.PrefixOrUnitAsDecimalSeparator)
        {
            try
            {
                decSepStr = SIPrefixes.GetSIPrefix(exp3 * 3, unitOptions, formattingOptions, out unitPlaced);

                // E followed by digits is scientific notation; spell out exa in shorthand.
                if (decSepStr == "E")
                    decSepStr = "exa";
            }
            catch (ArgumentOutOfRangeException)
            {
                decSepStr = $"(e{3 * exp3})";
            }
        }
        else
            decSepStr = formattingOptions.NumberFormat.NumberDecimalSeparator;

        if (selectedPower is int place)
        {
            var relative = place - (3 * exp3);
            digitIndex = resultStrBuilder.Length - 1 - relative + (relative < 0 ? decSepStr.Length : 0);
        }

        if (!isPostDecEmpty || formattingOptions.ForceDecimalSeparator || formattingOptions.PrefixOrUnitAsDecimalSeparator)
        {
            resultStrBuilder.Append(decSepStr);
            resultStrBuilder.Append(postDecStr);
        }

        var siBeforeUnit = false;

        if (!formattingOptions.PrefixOrUnitAsDecimalSeparator)
        {
            resultStrBuilder.Append(formattingOptions.SISeparator);
            try
            {
                resultStrBuilder.Append(SIPrefixes.GetSIPrefix(exp3 * 3, unitOptions, formattingOptions, out _));
                siBeforeUnit = exp3 != 0;
            }
            catch (ArgumentOutOfRangeException)
            {
                resultStrBuilder.Append($"e{3 * exp3}");
                siBeforeUnit = true;
            }
        }

        if (!unitPlaced)
        {
            resultStrBuilder.Append(formattingOptions.UnitSeparator);
            if (!formattingOptions.PrefixOrUnitAsDecimalSeparator && formattingOptions.AdaptCompositeUnitCase && unitOptions.Unit.Symbol.Length > 1)
            {
                resultStrBuilder.Append(siBeforeUnit ? Char.ToLowerInvariant(unitOptions.Unit.Symbol[0]) : Char.ToUpperInvariant(unitOptions.Unit.Symbol[0]));
                resultStrBuilder.Append(unitOptions.Unit.Symbol.Substring(1));
            }
            else
                resultStrBuilder.Append(unitOptions.Unit);
        }

        return resultStrBuilder.ToString();
    }

    #endregion
}
