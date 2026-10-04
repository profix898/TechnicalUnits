using Avalonia.Interactivity;

namespace TechnicalUnits.Avalonia;

/// <summary>
///     Provides data for the value changed event of a TechnicalUpDown control.
/// </summary>
public class UpDownValueChangedEventArgs : RoutedEventArgs
{
    /// <summary>The value before the change.</summary>
    public UpDownValueChangedEventArgs(RoutedEvent routedEvent, double? oldValue, double? newValue)
        : base(routedEvent)
    {
        OldValue = oldValue;
        NewValue = newValue;
    }

    /// <summary>The value after the change.</summary>
    public double? NewValue { get; }

    /// <summary>The value before the change.</summary>
    public double? OldValue { get; }
}
