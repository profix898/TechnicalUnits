using Avalonia;
using Avalonia.Headless;
using Avalonia.Themes.Fluent;

namespace TechnicalUnits.Avalonia.Tests;

/// <summary>Provides the Fluent theme for headless control tests.</summary>
public class TestApp : Application
{
    /// <inheritdoc />
    public override void Initialize() => Styles.Add(new FluentTheme());

    /// <summary>Creates the application builder for a headless test session.</summary>
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<TestApp>().UseHeadless(new AvaloniaHeadlessPlatformOptions());
}
