using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using TechnicalUnits.Formatting;
using TechnicalUnits.Internal;
using TechnicalUnits.WinForms.Properties;
using static System.Math;
using FormsKeys = System.Windows.Forms.Keys;

namespace TechnicalUnits.WinForms;

/// <summary>
/// Represents a specialized numeric up-down control that supports engineering notation
/// and unit formatting. This control allows users to input and manipulate numeric values
/// with advanced formatting and validation options.
/// </summary>
/// <remarks>
/// The <see cref="TechnicalUnitsUpDown" /> control extends the functionality of the standard
/// <see cref="UpDownBase" /> control by providing support for engineering notation and unit
/// formatting. It also integrates with <see cref="IDataGridViewEditingControl" /> to enable
/// editing within a <see cref="DataGridView" />.
///
/// This control is designed to be used in scenarios where precise numeric input and display
/// are required, such as engineering, scientific, or technical applications. It provides
/// features like customizable formatting options, unit handling, and value constraints.
/// </remarks>
public sealed class TechnicalUnitsUpDown : UpDownBase, ITechnicalUnitsControl, ITechnicalUnitsControlImpl, IDataGridViewEditingControl, ISupportInitialize
{
    private readonly Icon _mathModeIcon = Resources.MathModeIcon;

    private readonly TechnicalUnitsControlMixin _mixin;
    private readonly ToolTip _toolTipInfo = new();

    private readonly TextBox _upDownTextbox;
    private readonly EditorMouseWindow _editorMouseWindow;
    private readonly Panel _underline = new() { Enabled = false, Visible = false, TabStop = false };
    private Point? _dragOrigin;
    private bool _dragging;

    private FormattingOptions _formattingOptions = new();
    private UnitOptions _unitOptions = new();

    private double _value;

    /// <summary>Creates a numeric editor with SI formatting, parsing, and optional math evaluation.</summary>
    public TechnicalUnitsUpDown()
        : this(null)
    {
    }

    /// <summary>Creates an editor and optionally registers it with a component container.</summary>
    public TechnicalUnitsUpDown(IContainer? container)
    {
        _mixin = new TechnicalUnitsControlMixin(this);

        Minimum = Double.MinValue;
        Maximum = Double.MaxValue;
        ClipValueToMinMax = true;
        
        Increment = 1.0;
        IncrementMult = 10.0;
        Value = 1000;

        _upDownTextbox = Controls[1] as TextBox ?? throw new InvalidOperationException("The up-down editor has no text box.");

        _upDownTextbox.Controls.Add(_underline);

        // UpDownBase forwards the inner editor's press and release to the parent.
        MouseDown += EditorMouseDown;
        
        _editorMouseWindow = new EditorMouseWindow(this);
        _editorMouseWindow.AssignHandle(_upDownTextbox.Handle);
        _upDownTextbox.HandleCreated += (_, _) => _editorMouseWindow.AssignHandle(_upDownTextbox.Handle);
        _upDownTextbox.HandleDestroyed += (_, _) => _editorMouseWindow.ReleaseHandle();
        
        MouseUp += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
                EndGesture();
        };
        _upDownTextbox.MouseCaptureChanged += (_, _) =>
        {
            if (!_upDownTextbox.Capture)
                EndGesture();
        };
        _upDownTextbox.Leave += (_, _) =>
        {
            EndGesture();
            _mixin.EndAdjustment();
        };

        container?.Add(this);
    }

    #region Options

    /// <summary>Specifies the formatting options and culture info for parsing and displaying values.</summary>
    [Browsable(true)]
    [Category("EngineeringNotation")]
    [Description("Specifies the formatting options and culture info for parsing and displaying values.")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public FormattingOptions FormattingOptions
    {
        get => _formattingOptions;
        set
        {
            _formattingOptions = value;
            UpdateText();
        }
    }

    /// <summary>Specifies the unit options for parsing and displaying values.</summary>
    [Browsable(true)]
    [Category("EngineeringNotation")]
    [Description("Specifies the unit options for parsing and displaying values.")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public UnitOptions UnitOptions
    {
        get => _unitOptions;
        set
        {
            _unitOptions = value;
            UpdateText();
        }
    }

    /// <summary>Indicates whether math expressions are enabled.</summary>
    [Category("MathEvaluation")]
    [Description("Indicates whether math expressions are enabled.")]
    [DefaultValue(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool EnableMath { get; set; }

    #endregion

    #region MinMax

    /// <summary>Minimum value accepted by the editor.</summary>
    [Category("EngineeringNotation")]
    [Description("Minimum value accepted by the editor.")]
    [DefaultValue(Double.MinValue)]
    public double Minimum { get; set; }

    /// <summary>Maximum value accepted by the editor.</summary>
    [Category("EngineeringNotation")]
    [Description("Maximum value accepted by the editor.")]
    [DefaultValue(Double.MaxValue)]
    public double Maximum { get; set; }

    /// <summary>Indicates whether to clip the value to the min/max bounds.</summary>
    [Category("EngineeringNotation")]
    [Description("Indicates whether to clip the value to the min/max bounds.")]
    [DefaultValue(true)]
    public bool ClipValueToMinMax { get; set; }

    #endregion

    #region UpDown

    /// <summary>Specifies the increment value for up/down operations. Determines the amount by which the value is increased/decreased when the up/down button is pressed.</summary>
    [Category("EngineeringNotation")]
    [Description("Specifies the increment value for up/down operations. Determines the amount by which the value is increased/decreased when the up/down button is pressed.")]
    [DefaultValue(1.0)]
    public double Increment { get; set; }

    /// <summary>Specifies the multiplicative increment for value on up/down. Determines the amount by which the value is multiplied/divided when the up/down button is pressed (while the
    /// Shift key is pressed).</summary>
    [Category("EngineeringNotation")]
    [Description("Specifies the multiplicative increment for value on up/down. Determines the amount by which the value is multiplied/divided when the up/down button is pressed (while the Shift key is pressed).")]
    [DefaultValue(10.0)]
    public double IncrementMult { get; set; }

    /// <summary>Indicates whether the control is read-only. When set to true, the value cannot be edited by the user.</summary>
    [Category("EngineeringNotation")]
    [Description("Indicates whether the control is read-only. When set to true, the value cannot be edited by the user.")]
    [DefaultValue(false)]
    public bool IsReadOnly
    {
        get => ReadOnly;
        set => ReadOnly = value;
    }

    /// <inheritdoc cref="ITechnicalUnitsControl.Value" />
    [Category("EngineeringNotation")]
    [Description("Specifies the (current) numeric value of the control.")]
    [DefaultValue(1000.0)]
    public double Value
    {
        get
        {
            if (UserEdit)
            {
                // The mixin reads Value as its fallback, so clear the flag before calling it.
                UserEdit = false;
                _mixin.TryUpdateValue();
            }

            return _value;
        }

        set
        {
            _value = _mixin.ValidateLimits(value);
            UpdateText();

            if (!_initializing)
                ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Raised when the editor accepts a value.</summary>
    public event EventHandler? ValueChanged;

    /// <inheritdoc />
    [ReadOnly(true)]
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    [AllowNull]
    public override string Text
    {
        get => base.Text;
        set => base.Text = value;
    }

    #endregion

    #region ITechnicalUnitsControlImpl Members

    /// <inheritdoc />
    public void SetValue(double value, List<Exception>? errors = null)
    {
        if (_initializing)
            return;

        // Set the value and update the text representation
        Value = value;

        Invalidate();

        // Show any validation errors in tooltip
        if (errors != null && errors.Count > 0)
        {
            var errorString = errors.FormatExceptionsToString();
            var point = new Point(Width - 20, Height - 2);
            _toolTipInfo.Show(errorString, this, point, 2000);
        }
    }

    /// <inheritdoc />
    public void UpdateText()
    {
        ChangingText = true;
        base.Text = _mixin.FormatEditor(_value, out var digit);
        ChangingText = false;
        UserEdit = false;
        
        _underline.Visible = digit >= 0;
        if (digit >= 0)
        {
            _upDownTextbox.Select(digit, 0);
            _upDownTextbox.ScrollToCaret();
            
            var start = _upDownTextbox.GetPositionFromCharIndex(digit);
            var width = TextRenderer.MeasureText(_upDownTextbox.Text[digit].ToString(), Font,
                                                 Size.Empty, TextFormatFlags.NoPadding).Width;
            _underline.BackColor = ForeColor;
            _underline.SetBounds(start.X, Min(_upDownTextbox.ClientSize.Height - 2, start.Y + Font.Height - 2),
                                 width, Max(1, LogicalToDeviceUnits(1)));
        }
    }

    #endregion

    #region Overrides

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        if (EnableMath)
        {
            using var graphics = _upDownTextbox.CreateGraphics();
            graphics.DrawIcon(_mathModeIcon, _upDownTextbox.Width - _mathModeIcon.Width - 2, (_upDownTextbox.Height - _mathModeIcon.Height) / 2);
            ControlPaint.DrawBorder(e.Graphics, ClientRectangle, Color.SteelBlue, ButtonBorderStyle.Solid);
        }
    }

    /// <inheritdoc />
    protected override void UpdateEditText()
    {
        if (_initializing)
            return;

        // Try to convert pending user edit to numeric value
        _mixin.TryUpdateValue();
        UserEdit = false;

        // Notify DataGridView
        NotifyDataGridViewValueChange();

        // Raise ValueChanged event
        ValueChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        
        if (UserEdit && !ChangingText)
        {
            _mixin.LeaveEditedText();
            _underline.Visible = false;
            NotifyDataGridViewValueChange();
        }
    }

    /// <inheritdoc />
    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);

        if (UserEdit)
            UpdateEditText(); // Try to convert pending user edit to numeric value
    }

    #region UpDownButton

    /// <inheritdoc />
    public override void UpButton()
    {
        _mixin.OnUpButton();
    }

    /// <inheritdoc />
    public override void DownButton()
    {
        _mixin.OnDownButton();
    }

    /// <inheritdoc />
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        // Emulates the up/down button behavior on mouse wheel scroll
        if (e.Delta > 0)
        {
            for (var i = 0; i < e.Delta / SystemInformation.MouseWheelScrollDelta; i++)
                UpButton();
        }
        else if (e.Delta < 0)
        {
            for (var i = 0; i < Abs(e.Delta) / SystemInformation.MouseWheelScrollDelta; i++)
                DownButton();
        }
    }

    #endregion

    #region Keyboard

    private void EditorMouseDown(object? sender, MouseEventArgs e)
    {
        _mixin.EndAdjustment();
        
        if (e.Button == MouseButtons.Left && e.Clicks == 1 && !ReadOnly && Increment != 0 && _upDownTextbox.Bounds.Contains(e.Location))
            _dragOrigin = _upDownTextbox.PointToClient(PointToScreen(e.Location));
    }

    // The native EDIT processes a drag selection before WinForms raises MouseMove.
    // Intercept only undecided or vertical gestures so horizontal selection stays native.
    private sealed class EditorMouseWindow(TechnicalUnitsUpDown owner) : NativeWindow
    {
        private const int WmMouseMove = 0x0200;
        private const int MkLeftButton = 0x0001;

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WmMouseMove)
            {
                var packed = unchecked((int) m.LParam);
                var position = new Point(unchecked((short) packed), packed >> 16);
                if (owner.HandleEditorMouseMove(position, (m.WParam & MkLeftButton) != 0))
                {
                    m.Result = 0;
                    
                    return;
                }
            }
            
            base.WndProc(ref m);
        }
    }

    private bool HandleEditorMouseMove(Point position, bool leftButtonDown)
    {
        if (_dragOrigin is not Point origin)
            return false;
        if (!leftButtonDown || ReadOnly || Increment == 0)
        {
            EndGesture();
            
            return false;
        }
        
        var dx = Abs(position.X - origin.X);
        var dy = origin.Y - position.Y;
        
        if (!_dragging)
        {
            if (Max(dx, Abs(dy)) < LogicalToDeviceUnits(4))
                return true;
            if (dx >= Abs(dy))
            {
                EndGesture();
                
                return false;
            }
            
            _dragging = true;
            _upDownTextbox.Capture = true;
            _mixin.BeginAdjustment();
        }
        
        var distance = LogicalToDeviceUnits(8);
        var steps = dy / distance;
        _dragOrigin = new Point(origin.X, origin.Y - (steps * distance));
        
        for (var i = 0; i < Abs(steps); i++)
            Adjust(steps > 0, MapKeyModifiers(ModifierKeys));
        
        return true;
    }

    private void Adjust(bool up, KeyModifiers modifiers)
    {
        _mixin.Adjust(up, modifiers);
        NotifyDataGridViewValueChange();
    }

    private void EndGesture()
    {
        _dragOrigin = null;
        if (!_dragging)
            return;
        
        _dragging = false;
        _upDownTextbox.Capture = false;
        _mixin.EndAdjustment();
    }

    private bool HandleAdjustmentKey(FormsKeys keyData)
    {
        var key = keyData & FormsKeys.KeyCode;
        var modifiers = keyData & FormsKeys.Modifiers;
        if (key is FormsKeys.ShiftKey or FormsKeys.ControlKey or FormsKeys.Menu)
            return false;
        
        if (!ReadOnly && Increment != 0 && key is FormsKeys.Up or FormsKeys.Down &&
            (modifiers == FormsKeys.None || _mixin.IsAdjusting))
        {
            _mixin.BeginAdjustment();
            Adjust(key == FormsKeys.Up, MapKeyModifiers(modifiers));
            
            return true;
        }
        
        if (!_mixin.IsAdjusting)
            return false;
        
        if (modifiers == FormsKeys.None && key is FormsKeys.Left or FormsKeys.Right)
        {
            _mixin.MovePlace(key == FormsKeys.Left);
            
            return true;
        }
        
        EndGesture();
        _mixin.EndAdjustment();
        
        return key is FormsKeys.Enter or FormsKeys.Escape;
    }

    /// <inheritdoc />
    protected override void OnTextBoxKeyDown(object? source, KeyEventArgs e)
    {
        if (HandleAdjustmentKey(e.KeyData))
            e.SuppressKeyPress = true;
        else
            base.OnTextBoxKeyDown(source, e);
    }

    /// <inheritdoc />
    protected override bool ProcessCmdKey(ref Message msg, FormsKeys keyData) => HandleAdjustmentKey(keyData) || base.ProcessCmdKey(ref msg, keyData);

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (_mixin.OnKeyDown(MapKeys(e.KeyCode), MapKeyModifiers(e.Modifiers)))
            e.Handled = true;

        base.OnKeyDown(e);
    }

    /// <inheritdoc />
    protected override void OnKeyUp(KeyEventArgs e)
    {
        var released = e.KeyCode switch
        {
            FormsKeys.ShiftKey or FormsKeys.LShiftKey or FormsKeys.RShiftKey => KeyModifiers.Shift,
            FormsKeys.ControlKey or FormsKeys.LControlKey or FormsKeys.RControlKey => KeyModifiers.Ctrl,
            FormsKeys.Menu or FormsKeys.LMenu or FormsKeys.RMenu => KeyModifiers.Alt,
            _ => KeyModifiers.None
        };

        if (_mixin.OnKeyUp(released))
            e.Handled = true;

        base.OnKeyUp(e);
    }

    /// <inheritdoc />
    protected override void OnTextBoxKeyPress(object? source, KeyPressEventArgs e)
    {
        base.OnTextBoxKeyPress(source, e);

        var numberFormatInfo = CultureInfo.CurrentCulture.NumberFormat;
        var decimalSeparator = numberFormatInfo.NumberDecimalSeparator;
        var groupSeparator = numberFormatInfo.NumberGroupSeparator;
        var negativeSign = numberFormatInfo.NegativeSign;

        var keyInput = e.KeyChar.ToString(CultureInfo.InvariantCulture);

        if (Char.IsDigit(e.KeyChar))
        {
            // Digits are OK
            NotifyDataGridViewValueChange();
        }
        else if (keyInput.Equals(decimalSeparator) || keyInput.Equals(groupSeparator) || keyInput.Equals(negativeSign))
        {
            // Decimal separator is OK
            NotifyDataGridViewValueChange();
        }
        else if (e.KeyChar == '\b')
        {
            // Backspace key is OK
            NotifyDataGridViewValueChange();
        }
        else if ((ModifierKeys & (FormsKeys.Control | FormsKeys.Alt)) != 0)
        {
            // Let the edit control handle control and alt key combinations
        }
        else if (e.KeyChar == '\r')
            e.Handled = true;
    }

    #endregion

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        try
        {
            if (disposing)
                _toolTipInfo.Dispose();
        }
        finally
        {
            base.Dispose(disposing);
        }
    }

    #endregion

    #region ISupportInitialize Member

    private bool _initializing;

    /// <inheritdoc />
    public void BeginInit()
    {
        _initializing = true;
    }

    /// <inheritdoc />
    public void EndInit()
    {
        _initializing = false;

        UpdateEditText();
    }

    #endregion

    #region IDataGridViewEditingControl Members

    /// <inheritdoc />
    public void ApplyCellStyleToEditingControl(DataGridViewCellStyle dataGridViewCellStyle)
    {
        Font = dataGridViewCellStyle.Font;
        ForeColor = dataGridViewCellStyle.ForeColor;
        if (dataGridViewCellStyle.BackColor.A < 255)
        {
            // NumericUpDown control does not support transparent back colors
            var opaqueBackColor = Color.FromArgb(255, dataGridViewCellStyle.BackColor);
            BackColor = opaqueBackColor;
            if (EditingControlDataGridView != null)
                EditingControlDataGridView.EditingPanel.BackColor = opaqueBackColor;
        }
        else
            BackColor = dataGridViewCellStyle.BackColor;
        
        TextAlign = TranslateAlignment(dataGridViewCellStyle.Alignment);
    }

    /// <inheritdoc />
    public bool EditingControlWantsInputKey(FormsKeys keyData, bool dataGridViewWantsInputKey)
    {
        if (_mixin.IsAdjusting && (keyData & FormsKeys.KeyCode) is FormsKeys.Left or FormsKeys.Right or FormsKeys.Enter or FormsKeys.Escape)
            return true;
        
        switch (keyData & FormsKeys.KeyCode)
        {
            case FormsKeys.Shift:
            case FormsKeys.Alt:
                return true;
            case FormsKeys.Right:
            {
                if (Controls[1] is TextBox textBox)
                {
                    if ((RightToLeft == RightToLeft.No && !(textBox.SelectionLength == 0 && textBox.SelectionStart == textBox.Text.Length))
                        || (RightToLeft == RightToLeft.Yes && !(textBox.SelectionLength == 0 && textBox.SelectionStart == 0)))
                        return true;
                }
                break;
            }
            case FormsKeys.Left:
            {
                if (Controls[1] is TextBox textBox)
                {
                    if ((RightToLeft == RightToLeft.No && !(textBox.SelectionLength == 0 && textBox.SelectionStart == 0))
                        || (RightToLeft == RightToLeft.Yes && !(textBox.SelectionLength == 0 && textBox.SelectionStart == textBox.Text.Length)))
                        return true;
                }
                break;
            }
            case FormsKeys.Down:
                if (Value > Minimum)
                    return true;
                break;
            case FormsKeys.Up:
                if (Value < Maximum)
                    return true;
                break;
            case FormsKeys.Home:
            case FormsKeys.End:
            {
                if (Controls[1] is TextBox textBox)
                {
                    if (textBox.SelectionLength != textBox.Text.Length)
                        return true;
                }
                break;
            }
            case FormsKeys.Delete:
            {
                if (Controls[1] is TextBox textBox)
                {
                    if (textBox.SelectionLength > 0 || textBox.SelectionStart < textBox.Text.Length)
                        return true;
                }
                break;
            }
        }

        return !dataGridViewWantsInputKey;
    }

    /// <inheritdoc />
    public object GetEditingControlFormattedValue(DataGridViewDataErrorContexts context)
    {
        if (_mixin.IsAdjusting)
            return EditingControlFormattedValue;
        
        var userEdit = UserEdit;
        try
        {
            UserEdit = (context & DataGridViewDataErrorContexts.Display) == 0;

            UpdateEditText();

            return EditingControlFormattedValue;
        }
        finally
        {
            UserEdit = userEdit;
        }
    }

    /// <inheritdoc />
    public void PrepareEditingControlForEdit(bool selectAll)
    {
        if (Controls[1] is TextBox textBox)
        {
            if (selectAll)
                textBox.SelectAll();
            else
                textBox.SelectionStart = textBox.Text.Length;
        }
    }

    /// <inheritdoc />
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DataGridView? EditingControlDataGridView { get; set; }

    /// <inheritdoc />
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    [AllowNull]
    public object EditingControlFormattedValue
    {
        get => Text;
        set => Text = value as string ?? String.Empty;
    }

    /// <inheritdoc />
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int EditingControlRowIndex { get; set; }

    /// <inheritdoc />
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool EditingControlValueChanged { get; set; }

    /// <inheritdoc />
    public Cursor EditingPanelCursor => Cursor;

    /// <inheritdoc />
    public bool RepositionEditingControlOnValueChange => false;

    #endregion

    #region Private

    private void NotifyDataGridViewValueChange()
    {
        if (EditingControlDataGridView == null)
            return;

        EditingControlValueChanged = true;
        EditingControlDataGridView.NotifyCurrentCellDirty(true);
    }

    private static Keys? MapKeys(FormsKeys keyCode)
    {
        return keyCode switch
        {
            FormsKeys.Enter => Keys.Enter,
            FormsKeys.Up => Keys.Up,
            FormsKeys.Down => Keys.Down,
            FormsKeys.M => Keys.M,
            _ => null
        };
    }

    private static KeyModifiers MapKeyModifiers(FormsKeys keyModifiers)
    {
        var mappedModifiers = KeyModifiers.None;

        if ((keyModifiers & FormsKeys.Control) == FormsKeys.Control)
            mappedModifiers |= KeyModifiers.Ctrl;
        if ((keyModifiers & FormsKeys.Shift) == FormsKeys.Shift)
            mappedModifiers |= KeyModifiers.Shift;
        if ((keyModifiers & FormsKeys.Alt) == FormsKeys.Alt)
            mappedModifiers |= KeyModifiers.Alt;

        return mappedModifiers;
    }

    private static HorizontalAlignment TranslateAlignment(DataGridViewContentAlignment align)
    {
        if ((align & (DataGridViewContentAlignment.TopRight | DataGridViewContentAlignment.MiddleRight | DataGridViewContentAlignment.BottomRight)) != 0)
            return HorizontalAlignment.Right;

        if ((align & (DataGridViewContentAlignment.TopCenter | DataGridViewContentAlignment.MiddleCenter | DataGridViewContentAlignment.BottomCenter)) != 0)
            return HorizontalAlignment.Center;

        return HorizontalAlignment.Left;
    }

    #endregion
}
