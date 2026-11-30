using CincoVertice.MyTools.Ui.Calculator.Models;

namespace CincoVertice.MyTools.Ui.Calculator.Interfaces;

/// <summary>
///     What the calculator keeps from one run to the next: the lines entered, which Up and Down go back through, and
///     its history, each operation with its result.
/// </summary>
public interface ICalculatorRecallStore
{
    /// <returns>The lines kept, the newest last; none when there are none or they can't be read.</returns>
    IReadOnlyList<string> Load();

    /// <summary>Keeps these lines, the newest last, instead of those kept before. Never throws.</summary>
    void Save(IReadOnlyList<string> lines);

    /// <returns>The history kept, the newest last; none when there's none or it can't be read.</returns>
    IReadOnlyList<CalculatorHistoryEntryModel> LoadHistory();

    /// <summary>Keeps this history, the newest last, instead of the one kept before. Never throws.</summary>
    void SaveHistory(IReadOnlyList<CalculatorHistoryEntryModel> history);
}
