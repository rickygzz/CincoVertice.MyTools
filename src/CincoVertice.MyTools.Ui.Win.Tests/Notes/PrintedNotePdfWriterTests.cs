using System.Text;
using System.Text.RegularExpressions;
using CincoVertice.MyTools.Ui.Help.Services;
using CincoVertice.MyTools.Ui.Win.Notes.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Win.Tests.Notes;

/// <summary>Prints to Windows' own PDF printer, when it's installed.</summary>
public sealed class PrintedNotePdfWriterTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"notes-pdf-{Guid.NewGuid():N}");

    public PrintedNotePdfWriterTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void Write_MakesAPdf_OfEveryPage_ReplacingTheFileThere()
    {
        Assert.SkipUnless(PrintedNotePdfWriter.IsAvailable, "Microsoft Print to PDF isn't installed.");

        // Arrange
        string path = Path.Combine(_folder, "Weekend trip.pdf");
        File.WriteAllText(path, "old");
        string markdown = "# Weekend trip\n\n**Pack** a map, [the plan](plan.md) and:\n\n"
            + string.Concat(Enumerable.Range(1, 120).Select(day => $"- [ ] thing {day}\n"))
            + "\n```json\n{\"days\": 2}\n```\n\n| Day | Cost |\n|---|---:|\n| Sat | 20 |\n";

        // Act
        new PrintedNotePdfWriter().Write(MarkdownParser.ParseKeepingBlankLines(markdown), "Weekend trip", path);

        // Assert
        byte[] bytes = File.ReadAllBytes(path);
        Assert.StartsWith("%PDF", Encoding.ASCII.GetString(bytes, 0, 4), StringComparison.Ordinal);
        Assert.True(PagesOf(Encoding.Latin1.GetString(bytes)) >= 2, "120 tasks take more than a page.");
    }

    // Each page is an object "/Type /Page"; the list of them is "/Type /Pages"
    private static int PagesOf(string pdf) => Regex.Count(pdf, @"/Type\s*/Page(?!s)");
}
