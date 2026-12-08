using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia.Controls;
using TechnicalUnits.Avalonia;

namespace DemoAvalonia;

/// <summary>Displays the Avalonia quantity editors and accepted-value log.</summary>
public partial class MainWindow : Window
{
    private readonly List<string> _logEntries = new();

    /// <summary>Creates the demo window and connects the value log.</summary>
    public MainWindow()
    {
        InitializeComponent();

        // Subscribe after initialization so the log only shows subsequent changes.
        UnitlessInput.ValueChanged += OnValueChanged;
        CurrentInput.ValueChanged += OnValueChanged;
        EnergyInput.ValueChanged += OnValueChanged;
    }

    private void OnValueChanged(object? sender, UpDownValueChangedEventArgs e)
    {
        if (sender is not TechnicalUnitsUpDown control || e.NewValue is not double value ||
            Nullable.Equals(e.OldValue, e.NewValue))
            return;

        var label = control == CurrentInput ? "Current" :
            control == EnergyInput ? "Energy" : "Unitless";
        var symbol = control.UnitOptions.Unit.Symbol;
        var suffix = String.IsNullOrEmpty(symbol) ? String.Empty : " " + symbol;
        
        var standard = value.ToString("G17", CultureInfo.CurrentCulture);
        var scientific = value.ToString("E16", CultureInfo.CurrentCulture);
        
        _logEntries.Insert(0, $"{DateTime.Now:HH:mm:ss.fff}  {label}: {standard}{suffix} / {scientific}{suffix}");
        if (_logEntries.Count > 200)
            _logEntries.RemoveAt(_logEntries.Count - 1);

        ValueLog.Text = String.Join(Environment.NewLine, _logEntries);
        ValueLog.CaretIndex = 0;
    }
}
