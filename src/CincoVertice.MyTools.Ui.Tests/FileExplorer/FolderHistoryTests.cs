using CincoVertice.MyTools.Ui.FileExplorer.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.FileExplorer;

public sealed class FolderHistoryTests
{
    [Fact]
    public void BackAndForward_GoingSomewhereNew_ForgetsWhatWasAhead()
    {
        var history = new FolderHistory("a");
        history.Go("b");
        history.Go("c");

        Assert.Equal("b", history.Back());
        Assert.Equal("a", history.Back());
        Assert.Null(history.Back());
        Assert.Equal("b", history.Forward());

        history.Go("d");

        Assert.False(history.CanGoForward);
        Assert.Equal("b", history.Back());
    }

    [Fact]
    public void TheSameFolderAgain_AddsNothing()
    {
        var history = new FolderHistory("a");
        history.Go("A");

        Assert.False(history.CanGoBack);
        Assert.Equal("A", history.Current);
    }

    [Fact]
    public void KeepsTheLastHundred()
    {
        var history = new FolderHistory("0");

        for (int folder = 1; folder < 150; folder++)
        {
            history.Go(folder.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        int backs = 0;

        while (history.Back() is not null)
        {
            backs++;
        }

        Assert.Equal(FolderHistory.MaxLength - 1, backs);
        Assert.Equal("50", history.Current);
    }

    [Fact]
    public void Replace_TakesTheFolderShownsPlace()
    {
        var history = new FolderHistory("a");
        history.Go("gone");

        history.Replace("a");

        Assert.Equal("a", history.Current);
        Assert.False(history.CanGoForward);
    }
}
