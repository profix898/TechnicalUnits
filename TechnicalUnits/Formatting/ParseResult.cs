namespace TechnicalUnits.Formatting;

/// <summary>Describes a strict parse, including the location and text of any unconsumed input.</summary>
public sealed class ParseResult
{
    internal ParseResult(bool success, double value, int consumed, int errorPosition, string? error, string remainder)
    {
        Success = success;
        Value = value;
        CharactersConsumed = consumed;
        ErrorPosition = errorPosition;
        ErrorMessage = error;
        UnconsumedText = remainder;
    }

    /// <summary>Whether the entire input is a valid numeric quantity.</summary>
    public bool Success { get; }

    /// <summary>The parsed value on success; zero on failure.</summary>
    public double Value { get; }

    /// <summary>The number of accepted characters, including surrounding whitespace.</summary>
    public int CharactersConsumed { get; }

    /// <summary>The zero-based failure position, or -1 on success.</summary>
    public int ErrorPosition { get; }

    /// <summary>A diagnostic message on failure, otherwise null.</summary>
    public string? ErrorMessage { get; }

    /// <summary>The original input beginning at the failure position, or an empty string on success.</summary>
    public string UnconsumedText { get; }
}
