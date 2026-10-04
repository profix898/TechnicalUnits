using System;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using TechnicalUnits.Formatting;
using TechnicalUnits.UnitDefinition;
using Xunit;
using UpDown = TechnicalUnits.Avalonia.TechnicalUnitsUpDown;

namespace TechnicalUnits.Avalonia.Tests;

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
