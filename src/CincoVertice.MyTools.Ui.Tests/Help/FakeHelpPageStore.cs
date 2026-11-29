using CincoVertice.MyTools.Ui.Help.Interfaces;

namespace CincoVertice.MyTools.Ui.Tests.Help;

/// <summary>Pages in memory, by file name, and images by their link.</summary>
public sealed class FakeHelpPageStore(Dictionary<string, string> pages) : IHelpPageStore
{
    public Dictionary<string, byte[]> Images { get; } = [];

    /// <summary>The images asked for, in order.</summary>
    public List<string> ImagesRead { get; } = [];

    public IReadOnlyList<string> GetPageNames() => [.. pages.Keys];

    public string? Read(string name) => pages.GetValueOrDefault(name);

    public byte[]? ReadImage(string link)
    {
        ImagesRead.Add(link);

        return Images.GetValueOrDefault(link);
    }
}
