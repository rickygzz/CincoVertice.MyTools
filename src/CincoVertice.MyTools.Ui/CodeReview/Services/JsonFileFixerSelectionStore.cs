using CincoVertice.Common.Application.CodeStandard.Models;
using CincoVertice.Common.Utils.Helpers;
using CincoVertice.MyTools.Ui.CodeReview.Interfaces;
using CincoVertice.MyTools.Ui.CodeReview.Models;

namespace CincoVertice.MyTools.Ui.CodeReview.Services;

/// <summary>
///     The choices for Fix folder in a JSON file, written on every change. A missing or broken file gives the
///     defaults: every fixer on, line endings and encodings kept.
/// </summary>
public sealed class JsonFileFixerSelectionStore : IFixerSelectionStore
{
    public JsonFileFixerSelectionStore(string filePath)
    {
        FilePath = Path.GetFullPath(filePath);
    }

    public string FilePath { get; }

    public FixerSettingsModel Load() =>
        JsonSettingsFile.Read<SettingsFile>(FilePath) is SettingsFile file
            ? new FixerSettingsModel([.. file.Off ?? []], file.LineEnding, file.Encoding)
            : FixerSettingsModel.Default;

    // When it can't be written, the choice still holds until the app ends; it's just not kept for the next time
    public void Save(FixerSettingsModel settings) =>
        JsonSettingsFile.Write(
            FilePath,
            new SettingsFile([.. settings.Off.Order(StringComparer.Ordinal)], settings.LineEnding, settings.Encoding));

    private sealed record SettingsFile(
        string[]? Off,
        LineEndingEnum LineEnding = LineEndingEnum.None,
        FileEncodingEnum Encoding = FileEncodingEnum.Keep);
}
