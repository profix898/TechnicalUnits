using System;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using TechnicalUnits.Formatting;
using TechnicalUnits.UnitDefinition;
using Xunit;
using UpDown = TechnicalUnits.Avalonia.TechnicalUnitsUpDown;

namespace TechnicalUnits.Avalonia.Tests;

/// <summary>Exercises editing, input gestures, and value propagation in the quantity control.</summary>
public class ControlTests
{
    private static async Task Run(Action action)
    {
        await using var session = HeadlessUnitTestSession.StartNew(typeof(TestApp));
        Exception? failure = null;
        await session.Dispatch(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                failure = ex;
            }
        }, CancellationToken.None).ConfigureAwait(false);
        
        if (failure != null)
            ExceptionDispatchInfo.Capture(failure).Throw();
    }

    private static (Window Window, UpDown Control, TextBox Input) Open()
    {
        var control = new UpDown { UnitOptions = new UnitOptions(SIUnits.Volt), Value = 1 };
        var window = new Window { Content = control, Width = 300, Height = 150 };
        window.Show();
        window.UpdateLayout();

        var input = control.GetVisualDescendants().OfType<TextBox>().Single(t => t.Name == "PART_TextBox");

        return (window, control, input);
    }

    /// <summary>Commits recoverable editor text when Enter is pressed.</summary>
    [Theory]
    [InlineData(false, "junk5", 5)]
    [InlineData(true, "1.2.3V + 2V", 3.2)]
    public Task EnterCommitsBestEffortInput(bool math, string text, double expected)
        => Run(() =>
        {
            var (window, control, input) = Open();
            control.EnableMath = math;
            input.Text = text;
            
            control.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter });

            Assert.Equal(expected, control.Value);

            window.Close();
        });

    /// <summary>Checks that editors own independent options and visuals.</summary>
    [Fact]
    public Task InstancesDoNotShareOptionsOrIcons()
        => Run(() =>
        {
            var first = new UpDown();
            var second = new UpDown();
            
            first.FormattingOptions.FractionalPrecision = 8;
            first.UnitOptions.Unit = SIUnits.Volt;

            Assert.Equal(3, second.FormattingOptions.FractionalPrecision);
            Assert.NotSame(first.UnitOptions, second.UnitOptions);
            Assert.NotSame(first.MathModeIcon, second.MathModeIcon);

            var window = new Window { Content = new StackPanel { Children = { first, second } } };
            window.Show();
            first.EnableMath = second.EnableMath = true;
            window.UpdateLayout();
            
            window.Close();
        });

    /// <summary>Commits prefixed text and enforces the configured upper bound.</summary>
    [Fact]
    public Task EnterCommitsAndClipsInput()
        => Run(() =>
        {
            var (window, control, input) = Open();
            control.Maximum = 2000;
            input.Text = "3kV";
            
            control.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter });

            Assert.Equal(2000, control.Value);
            Assert.Equal(2000, Parser.ParseString(control.Text, SIUnits.Volt));

            window.Close();
        });

    /// <summary>Checks that focus transfer accepts the pending quantity.</summary>
    [Fact]
    public Task FocusLossCommitsPendingEdit()
        => Run(() =>
        {
            var (window, control, input) = Open();
            var other = new TextBox();
            
            window.Content = null;
            window.Content = new StackPanel { Children = { control, other } };
            window.UpdateLayout();
            input = control.GetVisualDescendants().OfType<TextBox>().Single(t => t.Name == "PART_TextBox");
            input.Focus();
            input.Text = "2kV";
            
            other.Focus();

            Assert.Equal(2000, control.Value);

            window.Close();
        });

    /// <summary>Checks that read-only editors ignore spin requests.</summary>
    [Fact]
    public Task ReadOnlyControlDoesNotSpin()
        => Run(() =>
        {
            var (window, control, _) = Open();
            control.IsReadOnly = true;

            Assert.True(control.GetVisualDescendants().OfType<TextBox>().Single(t => t.Name == "PART_TextBox").IsReadOnly);

            var mixin = new TechnicalUnitsControlMixin(control);

            mixin.OnUpButton();
            mixin.OnDownButton();

            Assert.Equal(1, control.Value);

            window.Close();
        });

    /// <summary>Applies live modifier changes to a drag starting from an uncommitted quantity.</summary>
    [Fact]
    public Task VerticalDragUsesPendingTextAndLiveModifiers()
        => Run(() =>
        {
            var (window, control, input) = Open();
            control.Increment = 0.0001;
            control.IncrementMult = 2;
            input.Text = "250 mV";
            var start = input.TranslatePoint(new Point(18, input.Bounds.Height / 2), window)!.Value;
            var held = RawInputModifiers.LeftMouseButton;
            
            window.MouseDown(start, MouseButton.Left);
            window.MouseMove(start.WithY(start.Y - 8), held);
            
            Assert.Equal(0.251, control.Value, 8);
            
            window.MouseMove(start.WithY(start.Y - 16), held | RawInputModifiers.Control);
            
            Assert.Equal(0.2511, control.Value, 8);
            
            window.MouseMove(start.WithY(start.Y - 24), held | RawInputModifiers.Shift);
            
            Assert.Equal(0.5022, control.Value, 8);
            
            window.MouseMove(start.WithY(start.Y - 32), held | RawInputModifiers.Shift | RawInputModifiers.Alt);
            
            Assert.Equal(0.6022, control.Value, 8);
            
            window.MouseMove(start.WithY(start.Y - 16), held | RawInputModifiers.Alt);
            
            Assert.Equal(0.6002, control.Value, 8);
            
            window.MouseUp(start.WithY(start.Y - 16), MouseButton.Left);
            window.MouseMove(start);
            
            Assert.Equal(0.6002, control.Value, 8);
            
            window.Close();
        });

    /// <summary>Tracks a place through a prefix change and restores ordinary caret movement.</summary>
    [Fact]
    public Task KeyboardAdjustsSelectedPlaceAcrossPrefixAndReturnsToEditing()
        => Run(() =>
        {
            var (window, control, input) = Open();
            input.Focus();
            input.Text = "999 mV";

            void Press(Key key) => window.KeyPress(key, RawInputModifiers.None, PhysicalKey.None, null);

            Press(Key.Up);
            
            Assert.Equal(1, control.Value, 12);
            var marker = Assert.Single(window.GetVisualDescendants(), v => v.GetType().Name == "DigitUnderline");
            Assert.True(marker.IsVisible);
            Assert.StartsWith("1" + control.FormattingOptions.NumberFormat.NumberDecimalSeparator + "000", input.Text);
            
            Press(Key.Up);
            
            Assert.Equal(1.001, control.Value, 12);
            
            Press(Key.Left);
            Press(Key.Down);
            
            Assert.Equal(0.991, control.Value, 12);
            
            Press(Key.Right);
            Press(Key.Right);
            
            Assert.StartsWith("991" + control.FormattingOptions.NumberFormat.NumberDecimalSeparator + "0", input.Text);
            
            Press(Key.Down);
            
            Assert.Equal(0.9909, control.Value, 12);
            
            Press(Key.Escape);
            
            Assert.Null(marker.GetVisualParent());
            
            input.CaretIndex = 0;
            Press(Key.Right);
            
            Assert.Equal(1, input.CaretIndex);
            
            window.Close();
        });

    /// <summary>Changes the active place with the keyboard while the mouse is captured.</summary>
    [Fact]
    public Task ArrowsSelectPlaceDuringDrag()
        => Run(() =>
        {
            var (window, control, input) = Open();
            input.Text = "350 mV";
            var start = input.TranslatePoint(new Point(18, input.Bounds.Height / 2), window)!.Value;
            
            window.MouseDown(start, MouseButton.Left);
            window.MouseMove(start.WithY(start.Y - 8), RawInputModifiers.LeftMouseButton);
            window.KeyPress(Key.Left, RawInputModifiers.None, PhysicalKey.None, null);
            window.MouseMove(start.WithY(start.Y - 16), RawInputModifiers.LeftMouseButton);
            
            Assert.Equal(0.361, control.Value, 12);
            
            window.MouseUp(start.WithY(start.Y - 16), MouseButton.Left);
            window.Close();
        });

    /// <summary>Keeps a horizontal text selection active when the mouse drifts vertically.</summary>
    [Fact]
    public Task HorizontalDragKeepsTextSelectionThroughVerticalDrift()
        => Run(() =>
        {
            var (window, control, input) = Open();
            input.Text = "123456789 mV";
            var start = input.TranslatePoint(new Point(12, input.Bounds.Height / 2), window)!.Value;
            var end = start.WithX(start.X + 45);
            
            window.MouseDown(start, MouseButton.Left);
            window.MouseMove(end, RawInputModifiers.LeftMouseButton);
            
            Assert.NotEqual(input.SelectionStart, input.SelectionEnd);
            
            window.MouseMove(end.WithY(end.Y + 24), RawInputModifiers.LeftMouseButton);
            window.MouseUp(end.WithY(end.Y + 24), MouseButton.Left);
            
            Assert.Equal(1, control.Value);
            Assert.Equal("123456789 mV", input.Text);
            
            window.Close();
        });

    /// <summary>Checks that a replaced template part stops updating the control.</summary>
    [Fact]
    public Task ReapplyingTemplateDetachesOldEditor()
        => Run(() =>
        {
            var (window, control, oldInput) = Open();
            var template = control.Template;
            
            control.Template = null;
            control.ApplyTemplate();
            control.Template = template;
            control.ApplyTemplate();
            window.UpdateLayout();

            var input = control.GetVisualDescendants().OfType<TextBox>().Single(t => t.Name == "PART_TextBox");

            Assert.NotSame(oldInput, input);

            oldInput.Text = "9kV";

            Assert.NotEqual("9kV", control.Text);

            input.Text = "2kV";
            
            control.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter });

            Assert.Equal(2000, control.Value);

            window.Close();
        });
}
