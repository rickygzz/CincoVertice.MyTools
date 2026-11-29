using CincoVertice.MyTools.Ui.Shell.Services;

namespace CincoVertice.MyTools.Ui.Win.Behaviors;

/// <summary>
///     Keeps the app's version at the end of a window's title, "Snip editor - v0.0.14", whatever title the form sets
///     later: a file's name, a * for unsaved changes. Every window with a title bar attaches it from its constructor.
/// </summary>
public static class VersionInTitle
{
    /// <summary>What goes after the title: " - v0.0.14".</summary>
    public static string Suffix { get; } =
        $" - v{AppVersion.Format(AppVersion.Of(typeof(VersionInTitle).Assembly))}";

    public static void Attach(Form form)
    {
        Apply(form);

        // Setting it raises TextChanged again, which then finds the version there
        form.TextChanged += (_, _) => Apply(form);
    }

    /// <summary>The title as the form set it, without the version.</summary>
    public static string Without(string title) =>
        title.EndsWith(Suffix, StringComparison.Ordinal) ? title[..^Suffix.Length] : title;

    private static void Apply(Form form)
    {
        if (!form.Text.EndsWith(Suffix, StringComparison.Ordinal))
        {
            form.Text += Suffix;
        }
    }
}
