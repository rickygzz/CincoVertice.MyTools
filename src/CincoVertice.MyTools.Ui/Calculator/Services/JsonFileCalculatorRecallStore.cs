using CincoVertice.Common.Utils.Helpers;
using CincoVertice.MyTools.Ui.Calculator.Interfaces;
using CincoVertice.MyTools.Ui.Calculator.Models;

namespace CincoVertice.MyTools.Ui.Calculator.Services;

/// <summary>
///     The calculator's lines and history in a JSON file, { "lines": [ ... ], "history": [ { "operation": ...,
///     "result": ... } ] }, the newest last. Each save changes its own part and keeps the other. A missing or broken
///     file gives none, so the calculator starts as at first; one that can't be written is left as it was.
/// </summary>
public sealed class JsonFileCalculatorRecallStore : ICalculatorRecallStore
{
    public JsonFileCalculatorRecallStore(string filePath)
    {
        FilePath = Path.GetFullPath(filePath);
    }

    public string FilePath { get; }

    public IReadOnlyList<string> Load() =>
        [.. (Read()?.Lines ?? []).Where(line => !string.IsNullOrWhiteSpace(line))];

    public void Save(IReadOnlyList<string> lines) => Write((Read() ?? new RecallFile()) with { Lines = [.. lines] });

    public IReadOnlyList<CalculatorHistoryEntryModel> LoadHistory() =>
    [
        .. (Read()?.History ?? [])
            .OfType<HistoryEntry>()
            .Where(entry => !string.IsNullOrWhiteSpace(entry.Operation) && entry.Result is not null)
            .Select(entry => new CalculatorHistoryEntryModel(entry.Operation!, entry.Result!)),
    ];

    public void SaveHistory(IReadOnlyList<CalculatorHistoryEntryModel> history) =>
        Write((Read() ?? new RecallFile()) with
        {
            History = [.. history.Select(entry => new HistoryEntry(entry.Operation, entry.Result))],
        });

    // Null when there's no file, or it can't be read
    private RecallFile? Read() => JsonSettingsFile.Read<RecallFile>(FilePath);

    // Up and the history show this run's all the same when it can't be written
    private void Write(RecallFile file) => JsonSettingsFile.Write(FilePath, file);

    private sealed record RecallFile(List<string>? Lines = null, List<HistoryEntry?>? History = null);

    private sealed record HistoryEntry(string? Operation, string? Result);
}
