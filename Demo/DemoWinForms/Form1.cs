using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using TechnicalUnits.WinForms;

namespace DemoWinForms;

/// <summary>Displays the WinForms quantity editors and accepted-value log.</summary>
public partial class Form1 : Form
{
    private readonly List<string> _logEntries = new();
    private readonly Dictionary<TechnicalUnitsUpDown, double> _lastValues = new();
    private readonly TextBox _valueLog;

    /// <summary>Creates the demo form and connects the value log.</summary>
    public Form1()
    {
        InitializeComponent();

        ClientSize = new Size(840, 440);
        MinimumSize = new Size(640, 330);
        
        technicalUnits2.Value = 0.350;
        technicalUnits2.Increment = 0.0001;
        
        Controls.Add(new Label
        {
            Location = new Point(275, 12), Size = new Size(345, 96),
            Text =
                "Press Up or Down, or drag vertically, to adjust. Left and Right select the underlined digit. Enter or Esc returns to editing. Ctrl uses the fixed step, Alt uses SI, Shift scales by 10, and Shift+Alt steps the leading digit."
        });
        
        var logLabel = new Label { Text = "Accepted values — standard / scientific (base units, newest first)", AutoSize = true, Location = new Point(12, 116) };
        _valueLog = new TextBox
        {
            Name = "valueLog", AccessibleName = "Accepted values log", ReadOnly = true, Multiline = true, WordWrap = false, ScrollBars = ScrollBars.Both,
            Location = new Point(12, 140), Size = new Size(ClientSize.Width - 24, ClientSize.Height - 152),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right, TabIndex = 3
        };
        Controls.Add(logLabel);
        Controls.Add(_valueLog);

        // Remember initial values and suppress repeated notifications for the same value.
        foreach (var control in new[] { technicalUnits1, technicalUnits2, technicalUnits3 })
        {
            _lastValues[control] = control.Value;
            control.ValueChanged += OnValueChanged;
        }
    }

    private void OnValueChanged(object? sender, EventArgs e)
    {
        if (sender is not TechnicalUnitsUpDown control)
            return;

        var value = control.Value;
        if (_lastValues[control].Equals(value))
            return;

        _lastValues[control] = value;
        
        var label = control == technicalUnits2 ? "Current" :
            control == technicalUnits3 ? "Energy" : "Unitless";
        var symbol = control.UnitOptions.Unit.Symbol;
        var suffix = String.IsNullOrEmpty(symbol) ? String.Empty : " " + symbol;
        
        var standard = value.ToString("G17", CultureInfo.CurrentCulture);
        var scientific = value.ToString("E16", CultureInfo.CurrentCulture);
        
        _logEntries.Insert(0, $"{DateTime.Now:HH:mm:ss.fff}  {label}: {standard}{suffix} / {scientific}{suffix}");
        if (_logEntries.Count > 200)
            _logEntries.RemoveAt(_logEntries.Count - 1);

        _valueLog.Text = String.Join(Environment.NewLine, _logEntries);
        _valueLog.SelectionStart = 0;
        _valueLog.SelectionLength = 0;
        _valueLog.ScrollToCaret();
    }
}
