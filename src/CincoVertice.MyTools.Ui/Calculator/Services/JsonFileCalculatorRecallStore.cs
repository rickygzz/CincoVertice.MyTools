using System.Text.Json;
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
    private static readonly JsonSerializerOptions _options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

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
    private RecallFile? Read()
    {
        try
        {
            return File.Exists(FilePath)
                ? JsonSerializer.Deserialize<RecallFile>(File.ReadAllText(FilePath), _options)
                : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    private void Write(RecallFile file)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            AtomicFile.WriteAllText(FilePath, JsonSerializer.Serialize(file, _options));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Up and the history show this run's all the same
        }
    }

    private sealed record RecallFile(List<string>? Lines = null, List<HistoryEntry?>? History = null);

    private sealed record HistoryEntry(string? Operation, string? Result);
}
