using System;
using System.Globalization;
using System.Linq;
using System.Text;
using TechnicalUnits.Formatting;
using TechnicalUnits.UnitDefinition;

namespace TechnicalUnits.Internal;

/// <summary>Shared, non-consuming quantity scanner for strings and expression streams.</summary>
internal sealed class NumericParser
{
    private static readonly string[] Prefixes = SIPrefixes.PrefixesSI.Concat(SIPrefixes.PrefixesSIAz)
                                                          .Concat(SIPrefixes.PrefixesSINames).Distinct().OrderByDescending(p => p.Length).ToArray();

    private readonly Func<int, int> _peek;
    private readonly UnitOptions _units;
    private readonly FormattingOptions _format;
    private int _position;
    private string? _error;
    private int _errorPosition;

    internal NumericParser(Func<int, int> peek, UnitOptions units, FormattingOptions format)
    {
        _peek = peek;
        _units = units;
        _format = format;
    }

    private int Current => _peek(_position);

    private static bool Digit(int ch) => ch >= '0' && ch <= '9';

    private bool Match(string token, int offset = 0)
    {
        if (token.Length == 0)
            return false;
        
        for (var i = 0; i < token.Length; i++)
            if (_peek(_position + offset + i) != token[i])
                return false;
        
        return true;
    }

    private void Space()
    {
        while (Current >= 0 && Char.IsWhiteSpace((char) Current))
            _position++;
    }

    private bool Boundary(int position)
        => _peek(position) < 0 || Char.IsWhiteSpace((char) _peek(position))
                               || Digit(_peek(position)) || "+-*/^();[]".IndexOf((char) _peek(position)) >= 0;

    private bool Fail(string message, int? position = null)
    {
        _error = message;
        _errorPosition = position ?? _position;
        
        return false;
    }

    private bool Take(string text)
    {
        if (!Match(text))
            return false;
        
        _position += text.Length;
        
        return true;
    }

    private int Digits(StringBuilder builder)
    {
        var start = _position;
        while (Digit(Current))
            builder.Append((char) _peek(_position++));
        
        return _position - start;
    }

    internal bool Read(out double value, out int consumed, out int errorPosition, out string? error)
    {
        value = 0;
        var success = ReadValue(out value);
        consumed = _position;
        errorPosition = success ? -1 : _errorPosition;
        error = _error;
        if (!success)
            value = 0;
        
        return success;
    }

    private bool ReadValue(out double value)
    {
        value = 0;
        Space();
        
        var start = _position;
        var number = new StringBuilder();
        if (Take(_format.NumberFormat.NegativeSign) || Take("-"))
            number.Append('-');
        else if (Take(_format.NumberFormat.PositiveSign) || Take("+"))
            number.Append('+');

        Space();
        
        var specialTokens = new[]
        {
            _format.NumberFormat.NaNSymbol, _format.NumberFormat.PositiveInfinitySymbol, _format.NumberFormat.NegativeInfinitySymbol, "Infinity", "NaN", "∞"
        };
        foreach (var token in specialTokens.OrderByDescending(t => t.Length))
        {
            if (!Match(token))
                continue;
            
            var negative = number.ToString() == "-" || token == _format.NumberFormat.NegativeInfinitySymbol;
            value = token == _format.NumberFormat.NaNSymbol || token == "NaN" ? Double.NaN :
                negative ? Double.NegativeInfinity : Double.PositiveInfinity;
            _position += token.Length;
            Space();
            
            var unit = ReadUnit();
            if (_error != null)
                return false;
            
            if (unit != null)
                value = unit.ToBase(value);
            Space();
            
            return true;
        }

        var digits = Digits(number);
        var hasDecimal = Take(_format.NumberFormat.NumberDecimalSeparator) || Take(".") || Take(",");
        if (hasDecimal)
        {
            number.Append('.');
            digits += Digits(number);
        }
        if (digits == 0)
            return Fail("Expected a number.", start);

        Space();
        
        long exponent = 0;
        var hasExponent = false;

        // A standalone E is exa; e/E followed by a sign or digits starts an exponent.
        if (Current is 'e' or 'E' && (Digit(_peek(_position + 1)) || _peek(_position + 1) is '+' or '-'
                                                                  || (Current == 'e' && _peek(_position + 1) != 'x' && !UnitStartsAt(_position))))
        {
            hasExponent = true;
            _position++;
            
            var exp = new StringBuilder();
            if (Current is '+' or '-')
                exp.Append((char) _peek(_position++));
            if (Digits(exp) == 0)
                return Fail("Expected exponent digits.");
            if (!Int64.TryParse(exp.ToString(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out exponent))
                return Fail("Exponent is outside the supported range.");
        }

        Space();
        
        var suffixStart = _position;
        var matchedUnit = ReadUnit();
        if (_error != null)
            return false;
        
        var prefix = false;
        if (matchedUnit == null)
        {
            foreach (var candidate in Prefixes)
            {
                if (!Match(candidate))
                    continue;
                
                var after = _position + candidate.Length;

                // A prefix may be immediately followed by a configured unit.
                if (!Boundary(after) && !UnitStartsAt(after))
                    continue;
                
                SIPrefixes.IsSIPrefix(candidate, out var power);
                if (exponent > Int32.MaxValue || exponent < Int32.MinValue)
                    return Fail("Exponent is outside the supported range.");
                
                exponent += power;
                _position = after;
                prefix = true;
                break;
            }
        }

        if ((prefix || matchedUnit != null) && !hasDecimal && !hasExponent && Digit(Current))
        {
            number.Append('.');
            Digits(number);
        }
        Space();
        if (matchedUnit == null && prefix)
            matchedUnit = ReadUnit();
        if (_error != null)
            return false;
        
        Space();

        if (!Double.TryParse(number + "e" + exponent.ToString(CultureInfo.InvariantCulture), NumberStyles.Float,
                             CultureInfo.InvariantCulture, out value) || Double.IsInfinity(value))
            return Fail("Numeric value is outside the finite double range.", start);
        
        if (matchedUnit != null)
            value = matchedUnit.ToBase(value);
        if (Double.IsInfinity(value) || Double.IsNaN(value))
            return Fail("Unit conversion produced a non-finite value.", suffixStart);
        
        return true;
    }

    private bool UnitStartsAt(int position)
    {
        var old = _position;
        _position = position;
        var found = _units.GetSortedUnits().Any(u => Match(u.Symbol) && Boundary(position + u.Symbol.Length));
        _position = old;
        
        return found;
    }

    private DerivedUnit? ReadUnit()
    {
        foreach (var unit in _units.GetSortedUnits())
        {
            if (!Match(unit.Symbol) || !Boundary(_position + unit.Symbol.Length))
                continue;
            if (!ReferenceEquals(unit.BaseUnit, _units.Unit))
            {
                Fail("The alternate unit does not derive from the selected unit.");
                
                return null;
            }
            
            _position += unit.Symbol.Length;
            
            return unit;
        }
        
        return null;
    }
}
