using CincoVertice.Common.Utils.Helpers;
using CincoVertice.MyTools.Ui.RegexTester.Interfaces;
using CincoVertice.MyTools.Ui.RegexTester.Models;

namespace CincoVertice.MyTools.Ui.RegexTester.Services;

/// <summary>
///     What the regex tester had last in a JSON file: the pattern, its options, the text and the replacement. A missing
///     or broken file gives nothing, so the window starts empty.
/// </summary>
public sealed class JsonFileRegexTesterSettingsStore : IRegexTesterSettingsStore
{
    public JsonFileRegexTesterSettingsStore(string filePath)
    {
        FilePath = Path.GetFullPath(filePath);
    }

    public string FilePath { get; }

    public RegexInputModel? Load() =>
        JsonSettingsFile.Read<SettingsFile>(FilePath) is SettingsFile file
            ? new RegexInputModel(
                file.Pattern ?? string.Empty,
                file.Text ?? string.Empty,
                file.Replacement ?? string.Empty,
                file.IgnoreCase,
                file.Multiline,
                file.DotAll)
            : null;

    // Kept in the window only when it can't be written
    public void Save(RegexInputModel input) =>
        JsonSettingsFile.Write(
            FilePath,
            new SettingsFile(
                input.Pattern,
                input.Text,
                input.Replacement,
                input.IgnoreCase,
                input.Multiline,
                input.DotAll));

    private sealed record SettingsFile(
        string? Pattern,
        string? Text,
        string? Replacement,
        bool IgnoreCase = false,
        bool Multiline = false,
        bool DotAll = false);
}
