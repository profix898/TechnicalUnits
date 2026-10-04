using System;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows.Forms;
using TechnicalUnits.Formatting;
using TechnicalUnits.UnitDefinition;
using Xunit;

namespace TechnicalUnits.WinForms.Tests;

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

    private static TechnicalUnitsUpDown Create()
        => new TechnicalUnitsUpDown
        {
            UnitOptions = new UnitOptions(SIUnits.Volt), FormattingOptions = new FormattingOptions { NumberFormat = CultureInfo.InvariantCulture.NumberFormat }, Value = 1
        };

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

    [Fact]
    public void ReadOnlyReachesInnerTextBox()
        => Run(() =>
        {
            using var control = Create();
            control.IsReadOnly = true;
            
            Assert.True(control.Controls.OfType<TextBox>().Single().ReadOnly);
        });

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
