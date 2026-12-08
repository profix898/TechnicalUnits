using System;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using TechnicalUnits.Formatting;
using TechnicalUnits.UnitDefinition;
using Xunit;

namespace TechnicalUnits.WinForms.Tests;

/// <summary>Exercises editing, input gestures, and value propagation in the quantity control.</summary>
public class ControlTests
{
    private static void Run(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                failure = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();

        Assert.True(thread.Join(TimeSpan.FromSeconds(15)), "UI test did not complete.");

        if (failure != null)
            ExceptionDispatchInfo.Capture(failure).Throw();
    }

    /// <summary>Checks the accepted value after recovery from malformed input.</summary>
    [Theory]
    [InlineData(false, "junk5", 5)]
    [InlineData(true, "1.2.3V + 2V", 3.2)]
    public void CommitsBestEffortInput(bool math, string text, double expected)
        => Run(() =>
        {
            using var control = Create();
            control.EnableMath = math;
            
            control.Text = text;

            Assert.Equal(expected, control.Value);
        });

    /// <summary>Checks the event delivered on key release.</summary>
    [Fact]
    public void KeyReleaseRaisesKeyUpRatherThanKeyDown()
        => Run(() =>
        {
            using var control = Create();
            var downs = 0;
            var ups = 0;
            control.KeyDown += (_, _) => downs++;
            control.KeyUp += (_, _) => ups++;
            
            typeof(TechnicalUnitsUpDown).GetMethod("OnKeyUp", BindingFlags.Instance | BindingFlags.NonPublic)!
                                        .Invoke(control, new object[] { new KeyEventArgs(System.Windows.Forms.Keys.A) });

            Assert.Equal(0, downs);
            Assert.Equal(1, ups);
        });

    /// <summary>Checks that releasing Shift restores the configured additive spinner step.</summary>
    [Fact]
    public void ReleasingShiftRestoresFixedIncrement()
        => Run(() =>
        {
            using var control = Create();
            var down = typeof(TechnicalUnitsUpDown).GetMethod("OnKeyDown", BindingFlags.Instance | BindingFlags.NonPublic)!;
            var up = typeof(TechnicalUnitsUpDown).GetMethod("OnKeyUp", BindingFlags.Instance | BindingFlags.NonPublic)!;
            
            down.Invoke(control, [new KeyEventArgs(System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.ShiftKey)]);
            control.UpButton();
            
            Assert.Equal(10, control.Value);
            
            up.Invoke(control, [new KeyEventArgs(System.Windows.Forms.Keys.ShiftKey)]);
            control.UpButton();
            
            Assert.Equal(11, control.Value);
        });

    /// <summary>Checks that the grid cell's horizontal alignment reaches its editing control.</summary>
    [Theory]
    [InlineData(DataGridViewContentAlignment.BottomLeft, HorizontalAlignment.Left)]
    [InlineData(DataGridViewContentAlignment.MiddleCenter, HorizontalAlignment.Center)]
    [InlineData(DataGridViewContentAlignment.TopRight, HorizontalAlignment.Right)]
    public void EditorUsesGridCellAlignment(DataGridViewContentAlignment alignment, HorizontalAlignment expected)
        => Run(() =>
        {
            using var control = Create();
            var style = new DataGridViewCellStyle { Alignment = alignment, Font = control.Font };
            
            control.ApplyCellStyleToEditingControl(style);
            
            Assert.Equal(expected, control.TextAlign);
        });

    private static TechnicalUnitsUpDown Create()
        => new() { UnitOptions = new UnitOptions(SIUnits.Volt), FormattingOptions = new FormattingOptions { NumberFormat = CultureInfo.InvariantCulture.NumberFormat }, Value = 1 };

    /// <summary>Reads the accepted value from valid and empty pending text.</summary>
    [Fact]
    public void PendingTextCommitsWithoutRecursion()
        => Run(() =>
        {
            using var control = Create();
            
            control.Text = "2kV";

            Assert.Equal(2000, control.Value);

            control.Text = "";

            Assert.Equal(2000, control.Value);
        });

    /// <summary>Checks read-only state and limits for spinner changes.</summary>
    [Fact]
    public void ReadOnlyAndBoundsApplyToSpinning()
        => Run(() =>
        {
            using var control = Create();
            control.Minimum = 0;
            control.Maximum = 2;
            
            control.UpButton();
            control.UpButton();

            Assert.Equal(2, control.Value);

            control.IsReadOnly = true;
            control.DownButton();

            Assert.Equal(2, control.Value);

            control.IsReadOnly = false;
            control.Value = -10;

            Assert.Equal(0, control.Value);
        });

    /// <summary>Checks that a selected step survives an SI prefix change.</summary>
    [Fact]
    public void EditorArrowsTrackDigitAcrossPrefixes()
        => Run(() =>
        {
            using var control = Create();
            var editor = control.Controls.OfType<TextBox>().Single();

            void Press(System.Windows.Forms.Keys key)
            {
                var e = new KeyEventArgs(key);
                typeof(TechnicalUnitsUpDown).GetMethod("OnTextBoxKeyDown", BindingFlags.Instance | BindingFlags.NonPublic)!
                                            .Invoke(control, [editor, e]);
                
                Assert.True(e.Handled);
            }

            control.Text = "999 mV";
            
            Press(System.Windows.Forms.Keys.Up);
            
            Assert.Equal(1, control.Value, 12);
            Assert.StartsWith("1.000", editor.Text);
            
            Press(System.Windows.Forms.Keys.Up);
            
            Assert.Equal(1.001, control.Value, 12);
            
            Press(System.Windows.Forms.Keys.Right);
            
            Assert.StartsWith("1.0010", editor.Text);
            
            Press(System.Windows.Forms.Keys.Down);
            
            Assert.Equal(1.0009, control.Value, 12);
            
            Press(System.Windows.Forms.Keys.Left);
            Press(System.Windows.Forms.Keys.Enter);
            
            Assert.Equal(control.ConvertValueToText(control.Value), editor.Text);
        });

    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern nint SendMessage(nint handle, int message, nint buttons, nint position);

    private const int MouseMove = 0x0200;
    private const int LeftButtonDown = 0x0201;
    private const int LeftButtonUp = 0x0202;

    private static void SendMouse(TextBox editor, int message, int x, int y)
        => SendMessage(editor.Handle, message, message == LeftButtonUp ? 0 : 1,
                       unchecked((ushort) x | (y << 16)));

    private static void PressMouse(TextBox editor, int x, int y)
    {
        SendMouse(editor, LeftButtonDown, x, y);

        // Synthetic messages do not press the physical button. Supply the managed
        // press that WinForms gates on the system mouse-button state.
        typeof(Control).GetMethod("OnMouseDown", BindingFlags.Instance | BindingFlags.NonPublic)!
                       .Invoke(editor, [new MouseEventArgs(MouseButtons.Left, 1, x, y, 0)]);
    }

    /// <summary>Checks stepping, selection, and marker lifetime during a native mouse gesture.</summary>
    [Fact]
    public void MouseDragStepsAtSelectedPlaceAndReleasesUnderline()
        => Run(() =>
        {
            using var form = new Form();
            using var control = Create();
            form.Controls.Add(control);
            form.Show();
            
            var editor = control.Controls.OfType<TextBox>().Single();
            var marker = editor.Controls.OfType<Panel>().Single();
            control.Text = "350 mV";
            var distance = control.LogicalToDeviceUnits(8);
            
            PressMouse(editor, 12, 10);
            SendMouse(editor, MouseMove, 12, 10 - distance);
            
            Assert.Equal(0.351, control.Value, 12);
            Assert.True(marker.Visible);
            Assert.True(marker.Width > 0);

            // Drift sideways between steps while the value and underline stay still.
            SendMouse(editor, MouseMove, editor.Width - 2, 10 - distance - 1);
            
            Assert.Equal(0, editor.SelectionLength);
            
            typeof(TechnicalUnitsUpDown).GetMethod("OnTextBoxKeyDown", BindingFlags.Instance | BindingFlags.NonPublic)!
                                        .Invoke(control, [editor, new KeyEventArgs(System.Windows.Forms.Keys.Left)]);
            SendMouse(editor, MouseMove, 12, 10 - (distance * 2));
            
            Assert.Equal(0.361, control.Value, 12);
            
            SendMouse(editor, LeftButtonUp, 12, 10 - (distance * 2));
            
            Assert.False(marker.Visible);
            Assert.Equal(0, editor.SelectionLength);
        });

    /// <summary>Preserves native text selection on a horizontal drag.</summary>
    [Fact]
    public void HorizontalMouseDragKeepsNativeTextSelection()
        => Run(() =>
        {
            using var form = new Form();
            using var control = Create();
            form.Controls.Add(control);
            form.Show();
            
            var editor = control.Controls.OfType<TextBox>().Single();
            control.Value = 0.351;
            
            PressMouse(editor, 1, 5);
            SendMouse(editor, MouseMove, editor.Width - 2, 5);
            
            Assert.True(editor.SelectionLength > 0);
            
            SendMouse(editor, MouseMove, editor.Width - 2, -15);
            SendMouse(editor, LeftButtonUp, editor.Width - 2, -15);
            
            Assert.Equal(0.351, control.Value);
        });

    /// <summary>Checks propagation of the read-only flag to the native editor.</summary>
    [Fact]
    public void ReadOnlyReachesInnerTextBox()
        => Run(() =>
        {
            using var control = Create();
            control.IsReadOnly = true;

            Assert.True(control.Controls.OfType<TextBox>().Single().ReadOnly);
        });

    /// <summary>Commits a grid cell edit in the column's base unit.</summary>
    [Fact]
    public void GridEditingCommitsNumericValue()
        => Run(() =>
        {
            using var grid = new DataGridView { AllowUserToAddRows = false };
            grid.Columns.Add(new TechnicalUnitsUpDownColumn { UnitOptions = new UnitOptions(SIUnits.Volt) });
            grid.Rows.Add(1d);
            _ = grid.Handle;
            grid.CurrentCell = grid[0, 0];

            Assert.True(grid.BeginEdit(false));

            var editor = Assert.IsType<TechnicalUnitsUpDown>(grid.EditingControl);
            editor.Text = "2kV";

            Assert.True(grid.EndEdit());
            Assert.Equal(2000d, grid[0, 0].Value);
        });
}
