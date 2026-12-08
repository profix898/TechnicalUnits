using System;
using System.Collections.Generic;
using TechnicalUnits.Formatting;
using TechnicalUnits.Internal;
using static System.Math;

namespace TechnicalUnits;

/// <summary>
/// Provides shared functionality for technical units controls, including value conversion,
/// validation, and keyboard/button handling for increment/decrement operations.
/// </summary>
public class TechnicalUnitsControlMixin
{
    /// <summary>
    /// The epsilon value used for approximate floating-point comparisons.
    /// </summary>
    public const double ApproxEpsilon = 0.01;

    private readonly ITechnicalUnitsControlImpl _control;
    private int? _selectedPower;
    private KeyModifiers _keyModifiers;

    /// <summary>Creates shared editing and increment behavior for the supplied control.</summary>
    public TechnicalUnitsControlMixin(ITechnicalUnitsControlImpl control)
    {
        _control = control;
    }

    /// <summary>Whether arrows currently adjust a selected decimal place.</summary>
    public bool IsAdjusting => _selectedPower.HasValue;

    /// <summary>Formats the editing display and identifies the digit to underline.</summary>
    public string FormatEditor(double value, out int digitIndex) => Formatter.Format(value, _control.UnitOptions, _control.FormattingOptions, _selectedPower, out digitIndex);

    /// <summary>Starts digit adjustment at the engineering units place of the current edit.</summary>
    public void BeginAdjustment()
    {
        if (IsAdjusting || _control.IsReadOnly || _control.Increment == 0)
            return;
        
        var current = _control.Value;
        if (_control.Text != ConvertValueToText(current))
        {
            TryUpdateValue();
            current = _control.Value;
        }
        
        if (Double.IsNaN(current) || Double.IsInfinity(current))
            return;
        
        var order = current == 0 ? 0 : (int) Floor(Log10(Abs(current)));
        _selectedPower = Max(-323, 3 * (int) Floor(order / 3.0));
        _control.UpdateText();
    }

    /// <summary>Restores normal text editing, keeping the live value.</summary>
    public void EndAdjustment()
    {
        if (!IsAdjusting)
            return;
        
        _selectedPower = null;
        _control.UpdateText();
    }

    /// <summary>Leaves adjustment when new editor text has already replaced the display.</summary>
    public void LeaveEditedText() => _selectedPower = null;

    /// <summary>Moves the selected decimal place one digit left or right.</summary>
    public void MovePlace(bool left)
    {
        if (_selectedPower is not int power)
            return;
        
        var value = _control.Value;
        var order = value == 0 ? 0 : (int) Floor(Log10(Abs(value)));
        var next = power + (left ? 1 : -1);
        if (next < -323 || next > 308 || (!left && value != 0 && next < order - 14))
            return;
        
        _selectedPower = next;
        _control.UpdateText();
    }

    /// <summary>Applies a selected-place step or a modifier shortcut during adjustment.</summary>
    public void Adjust(bool up, KeyModifiers modifiers)
    {
        if (_control.IsReadOnly || _control.Increment == 0 || !IsAdjusting)
            return;
        
        if (modifiers == KeyModifiers.None)
        {
            var errors = new List<Exception>();
            var step = Pow(10, _selectedPower!.Value);
            _control.SetValue(ValidateLimits(_control.Value + (up ? step : -step), errors), errors);
        }
        else if (up)
            OnUpButton(GetStepMode(modifiers));
        else
            OnDownButton(GetStepMode(modifiers));
    }

    #region TextValueConversion

    /// <summary>Converts a value to its formatted text representation.</summary>
    public string ConvertValueToText(double value) => _control.ConvertValueToText(value);

    /// <summary>Converts a text representation to its corresponding value.</summary>
    /// <remarks>On failure to convert text to value, the function does not throw exceptions,
    /// but returns a list of errors and potentially a null value. The caller is responsible
    /// for deciding on an appropriate action or UI response.</remarks>
    public double? ConvertTextToValue(string? text, List<Exception>? errors = null) => _control.ConvertTextToValue(text, errors);

    /// <summary>Validates the specified value against the control's minimum and maximum limits.</summary>
    /// <returns>The validated value, possibly clamped to the minimum or maximum if out of bounds.
    /// If <see cref="ITechnicalUnitsControl.ClipValueToMinMax" /> is true, the value is clamped to the range.
    /// Otherwise, if the value is out of bounds, an <see cref="ArgumentOutOfRangeException" /> is added to <paramref name="errors" />,
    /// and the minimum or maximum value is returned as appropriate.</returns>
    public double ValidateLimits(double value, List<Exception>? errors = null) => _control.ValidateLimits(value, errors);

    /// <summary>Attempts to convert the current control text to a value and set it on the control.</summary>
    /// <remarks>Parses the text in the control, converts it to a value using the current formatting and
    /// unit options, and sets the value on the control. Any parsing or validation errors are
    /// collected and passed to the control. If conversion fails, the current value is retained.</remarks>
    public void TryUpdateValue()
    {
        try
        {
            var errors = new List<Exception>();
            var value = ConvertTextToValue(_control.Text, errors) ?? _control.Value;
            _control.SetValue(value, errors);
        }
        catch (Exception)
        {
            _control.SetValue(_control.Value, []);
        }
    }

    #endregion

    #region UpDownButton

    /// <summary>
    /// Handles the up button press, incrementing the value based on current key modifiers.
    /// </summary>
    /// <remarks>
    /// The increment behavior varies based on modifier keys:
    /// <list type="bullet">
    /// <item><description>No modifier: Increments by <see cref="ITechnicalUnitsControl.Increment" />.</description></item>
    /// <item><description>Shift: Multiplies by <see cref="ITechnicalUnitsControl.IncrementMult" />.</description></item>
    /// <item><description>Alt: Increments at the position before the relative decimal separator.</description></item>
    /// <item><description>Shift+Alt: Increments at the highest significant position.</description></item>
    /// </list>
    /// </remarks>
    public void OnUpButton() => OnUpButton(GetStepMode(_keyModifiers));

    /// <summary>Applies one upward step using the specified increment behavior.</summary>
    public void OnUpButton(StepMode mode) => Spin(true, mode);

    /// <summary>
    /// Handles the down button press, decrementing the value based on current key modifiers.
    /// </summary>
    /// <remarks>
    /// The decrement behavior varies based on modifier keys:
    /// <list type="bullet">
    /// <item><description>No modifier: Decrements by <see cref="ITechnicalUnitsControl.Increment" />.</description></item>
    /// <item><description>Shift: Divides by <see cref="ITechnicalUnitsControl.IncrementMult" />.</description></item>
    /// <item><description>Alt: Decrements at the position before the relative decimal separator.</description></item>
    /// <item><description>Shift+Alt: Decrements at the highest significant position.</description></item>
    /// </list>
    /// </remarks>
    public void OnDownButton() => OnDownButton(GetStepMode(_keyModifiers));

    /// <summary>Applies one downward step using the specified increment behavior.</summary>
    public void OnDownButton(StepMode mode) => Spin(false, mode);

    private void Spin(bool up, StepMode mode)
    {
        if (_control.IsReadOnly)
            return;

        var errors = new List<Exception>();
        var value = _control.Value;
        if (!IsAdjusting && !String.IsNullOrEmpty(_control.Text) && _control.Text != ConvertValueToText(value))
            value = ConvertTextToValue(_control.Text, errors) ?? value;

        if (mode == StepMode.Multiplicative)
            value = up ? value * _control.IncrementMult : value / _control.IncrementMult;
        else
        {
            var step = GetAdditiveStep(value, mode, up);
            value += up ? step : -step;
        }

        _control.SetValue(ValidateLimits(value, errors), errors);
    }

    private double GetAdditiveStep(double value, StepMode mode, bool up)
    {
        var towardZero = up ? value < 0 : value > 0;
        var magnitude = Abs(value);

        if (mode == StepMode.LeadingDigit && value != 0)
        {
            var step = Pow(10, Floor(Log10(magnitude)));
            if (towardZero && MathHelper.NearlyEqual(step, magnitude, ApproxEpsilon))
                return Pow(10, Floor(Log10(magnitude / 10)));

            return step;
        }

        if (mode == StepMode.SiMagnitude)
        {
            var exponent = MathHelper.GetExp3Value(value);
            var step = Pow(10, 3 * exponent);
            var integerPart = Floor(value / Pow(1000, exponent));
            if (towardZero && (MathHelper.NearlyEqual(step, magnitude, ApproxEpsilon) ||
                               MathHelper.NearlyEqual(integerPart, Sign(value), ApproxEpsilon)))
                return step / 10;

            return step;
        }

        return _control.Increment;
    }

    #endregion

    #region Keyboard

    private static StepMode GetStepMode(KeyModifiers modifiers)
        => (modifiers & (KeyModifiers.Shift | KeyModifiers.Alt)) switch
        {
            KeyModifiers.Shift | KeyModifiers.Alt => StepMode.LeadingDigit,
            KeyModifiers.Shift => StepMode.Multiplicative,
            KeyModifiers.Alt => StepMode.SiMagnitude,
            _ => StepMode.Fixed
        };

    /// <summary>
    /// Handles key down events for the control.
    /// </summary>
    /// <param name="key">The key that was pressed, or <c>null</c> if only modifiers changed.</param>
    /// <param name="keyModifiers">The current state of modifier keys.</param>
    /// <returns><c>true</c> if the key event was handled; otherwise, <c>false</c>.</returns>
    public bool OnKeyDown(Keys? key, KeyModifiers keyModifiers)
    {
        _keyModifiers |= keyModifiers;

        if (key == null)
            return false;

        if (key == Keys.Enter)
        {
            TryUpdateValue();

            return true;
        }

        if ((_keyModifiers & (KeyModifiers.Shift | KeyModifiers.Alt)) != 0)
        {
            if (key == Keys.Up)
            {
                OnUpButton();

                return true;
            }

            if (key == Keys.Down)
            {
                OnDownButton();

                return true;
            }
        }

        // Ctrl+M: Toggle math mode
        if (_keyModifiers.HasFlag(KeyModifiers.Ctrl) && key == Keys.M)
        {
            _control.EnableMath = !_control.EnableMath;
            TryUpdateValue();

            return true;
        }

        return false;
    }

    /// <summary>
    /// Handles key up events for the control.
    /// </summary>
    /// <param name="keyModifiers">The modifier keys that were released.</param>
    /// <returns><c>true</c> if the key event was handled; otherwise, <c>false</c>.</returns>
    public bool OnKeyUp(KeyModifiers keyModifiers)
    {
        _keyModifiers &= ~keyModifiers;

        return false;
    }

    #endregion
}
