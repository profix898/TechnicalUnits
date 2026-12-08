namespace TechnicalUnits;

/// <summary>Determines how one numeric adjustment changes the value.</summary>
public enum StepMode
{
    /// <summary>Add or subtract the configured increment.</summary>
    Fixed,

    /// <summary>Multiply or divide by the configured factor.</summary>
    Multiplicative,

    /// <summary>Step at the current engineering magnitude.</summary>
    SiMagnitude,

    /// <summary>Step at the most significant digit.</summary>
    LeadingDigit
}
