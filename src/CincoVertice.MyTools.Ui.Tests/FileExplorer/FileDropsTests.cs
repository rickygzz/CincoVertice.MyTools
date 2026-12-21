using CincoVertice.MyTools.Ui.FileExplorer.Models;
using CincoVertice.MyTools.Ui.FileExplorer.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.FileExplorer;

public sealed class FileDropsTests
{
    private static readonly string Root = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "Trips"));
    private static readonly string Lake = Path.Combine(Root, "Lake");
    private static readonly string Packing = Path.Combine(Root, "packing.txt");

    [Fact]
    public void EffectOf_CtrlCopies_ShiftMoves_TheSameDriveMoves()
    {
        Assert.Equal(FileDropEffect.Move, FileDrops.EffectOf([Packing], Lake, false, false));
        Assert.Equal(FileDropEffect.Copy, FileDrops.EffectOf([Packing], Lake, true, false));
        Assert.Equal(FileDropEffect.Move, FileDrops.EffectOf([Packing], Lake, false, true));
    }

    [Fact]
    public void EffectOf_AnotherDrive_Copies()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        Assert.Equal(FileDropEffect.Copy, FileDrops.EffectOf([@"Q:\packing.txt"], Lake, false, false));
        Assert.Equal(FileDropEffect.Move, FileDrops.EffectOf([@"Q:\packing.txt"], Lake, false, true));
    }

    [Fact]
    public void CanDrop_NotIntoItself_NorMovedWhereItIs()
    {
        Assert.True(FileDrops.CanDrop([Packing], Lake, FileDropEffect.Move));
        Assert.True(FileDrops.CanDrop([Packing], Root, FileDropEffect.Copy));
        Assert.False(FileDrops.CanDrop([Packing], Root, FileDropEffect.Move));
        Assert.False(FileDrops.CanDrop([Lake], Lake, FileDropEffect.Copy));
        Assert.False(FileDrops.CanDrop([Root], Path.Combine(Lake, "Day 1"), FileDropEffect.Move));
        Assert.False(FileDrops.CanDrop([], Lake, FileDropEffect.Copy));
    }
}
