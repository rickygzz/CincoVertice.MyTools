using System.Runtime.CompilerServices;
using System.Windows.Forms;
using CincoVertice.MyTools.Ui.Shell.Services;
using CincoVertice.MyTools.Ui.Win.Behaviors;
using CincoVertice.MyTools.Ui.Win.Shell;
using Xunit;

namespace CincoVertice.MyTools.Ui.Win.Tests.Behaviors;

public sealed class VersionInTitleTests
{
    [Fact]
    public void TheVersion_IsTheApps_AsTheTrayShowsIt()
    {
        // Arrange
        Version version = AppVersion.Of(typeof(TrayApplicationContext).Assembly);

        // Act / Assert
        Assert.Equal($" - v{AppVersion.Format(version)}", VersionInTitle.Suffix);
        Assert.Matches(@"^ - v\d+\.\d+\.\d+$", VersionInTitle.Suffix);
    }

    [Fact]
    public void ATitle_KeepsTheVersionAtItsEnd_WhateverTheFormSetsLater_AndOnlyOnce()
    {
        // Arrange
        using var form = new Form { Text = "Snip editor" };

        // Act
        VersionInTitle.Attach(form);
        string first = form.Text;
        form.Text = "plan.svg* - Diagram editor";
        form.Text += string.Empty;

        // Assert
        Assert.Equal("Snip editor" + VersionInTitle.Suffix, first);
        Assert.Equal("plan.svg* - Diagram editor" + VersionInTitle.Suffix, form.Text);
        Assert.Equal("plan.svg* - Diagram editor", VersionInTitle.Without(form.Text));
    }

    [Fact]
    public void EveryWindowWithATitleBar_ShowsTheVersion()
    {
        // Arrange: the app's forms, but those without a title bar (overlays) or without a title (the calculator,
        // the recording bar), and the script's dialog, whose title is the script's
        string[] without =
        [
            "CalculatorForm", "ColorPickerOverlayForm", "RecordingBarForm", "RecordingFrameForm", "SnipOverlayForm",
            "SpotlightForm", "ZoneOverlayForm", "InputDialog",
        ];
        string source = SourceFolder();

        // Act: each form's code attaches it
        List<string> missing =
        [
            .. typeof(TrayApplicationContext).Assembly.GetTypes()
                .Where(type => type.IsSubclassOf(typeof(Form)) && !without.Contains(type.Name))
                .Select(type => type.Name)
                .Where(name => !Directory.GetFiles(source, name + ".cs", SearchOption.AllDirectories).Any(Attaches)),
        ];

        // Assert
        Assert.Empty(missing);
    }

    private static bool Attaches(string file) =>
        File.ReadAllText(file).Contains("VersionInTitle.Attach(this)", StringComparison.Ordinal);

    // The Ui.Win project's folder, beside the tests' own
    private static string SourceFolder([CallerFilePath] string path = "")
    {
        DirectoryInfo tests = new FileInfo(path).Directory!.Parent!;

        return Path.Combine(tests.Parent!.FullName, "CincoVertice.MyTools.Ui.Win");
    }
}
