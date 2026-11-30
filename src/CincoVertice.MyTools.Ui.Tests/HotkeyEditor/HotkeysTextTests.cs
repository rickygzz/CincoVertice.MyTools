using CincoVertice.MyTools.Ui.HotkeyEditor.Models;
using CincoVertice.MyTools.Ui.HotkeyEditor.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.HotkeyEditor;

public class HotkeysTextTests
{
    // As a new hotkeys.cfg starts, with a comment of the user's and a script with two values
    private const string File =
        "# MyTools hotkeys: one line per hotkey, Action = Shortcut.\n"
        + "#   PrTemplate = Ctrl+Alt+1, app1\n"
        + "\n"
        + "# EditZones = Ctrl+Alt+\n"
        + "SnipAndEdit = Ctrl+Alt+S # my favorite\n"
        + "PrTemplate = Ctrl+Alt+1, app1\n"
        + "PrTemplate = Ctrl+Alt+2, app2\n";

    private static readonly string[] _actions = ["SnipAndEdit", "EditZones", "PrTemplate", "ShowCalculator"];

    [Fact]
    public void TheLinesOfActions_OnOrOff_ButNotTheExampleInTheHeader()
    {
        // Act
        IReadOnlyList<HotkeyLineModel> lines = HotkeysText.LinesOf(File, _actions);

        // Assert
        Assert.Equal(
            [
                new HotkeyLineModel(3, true, "", "EditZones", "Ctrl+Alt+", null, ""),
                new HotkeyLineModel(4, false, "", "SnipAndEdit", "Ctrl+Alt+S", null, " # my favorite"),
                new HotkeyLineModel(5, false, "", "PrTemplate", "Ctrl+Alt+1", "app1", ""),
                new HotkeyLineModel(6, false, "", "PrTemplate", "Ctrl+Alt+2", "app2", ""),
            ],
            lines);
    }

    [Fact]
    public void Assign_ChangesTheLineThatsOn_KeepingItsComment()
    {
        // Act
        string text = HotkeysText.Assign(File, "SnipAndEdit", null, "Ctrl+Shift+S");

        // Assert
        Assert.Equal(File.Replace("SnipAndEdit = Ctrl+Alt+S #", "SnipAndEdit = Ctrl+Shift+S #"), text);
    }

    [Fact]
    public void Assign_TurnsALineThatsOffOn()
    {
        // Act
        string text = HotkeysText.Assign(File, "EditZones", null, "Ctrl+Alt+Z");

        // Assert
        Assert.Equal(File.Replace("# EditZones = Ctrl+Alt+\n", "EditZones = Ctrl+Alt+Z\n"), text);
    }

    [Fact]
    public void Assign_ToAnActionWithoutALine_AddsOne_AtTheEnd()
    {
        // Act
        string text = HotkeysText.Assign(File, "ShowCalculator", null, "Ctrl+Alt+C");

        // Assert
        Assert.Equal(File + "ShowCalculator = Ctrl+Alt+C\n", text);
    }

    [Fact]
    public void AScriptsValue_IsKept_AndOnlyItsLineChanges()
    {
        // Act
        string text = HotkeysText.Assign(File, "PrTemplate", "app2", "Ctrl+Alt+3");

        // Assert
        Assert.Equal(File.Replace("Ctrl+Alt+2, app2", "Ctrl+Alt+3, app2"), text);
    }

    [Fact]
    public void Unassign_PutsAHashBeforeTheLine_AndAssign_TakesItAway()
    {
        // Act
        string off = HotkeysText.Unassign(File, "SnipAndEdit", null);
        string onAgain = HotkeysText.Assign(off, "SnipAndEdit", null, "Ctrl+Alt+S");

        // Assert
        Assert.Equal(File.Replace("SnipAndEdit = Ctrl+Alt+S", "# SnipAndEdit = Ctrl+Alt+S"), off);
        Assert.Equal(File, onAgain);
    }

    [Fact]
    public void WindowsLineBreaks_AndAFileWithoutABreakAtItsEnd_AreKept()
    {
        // Arrange
        const string Crlf = "  SnipAndEdit = Ctrl+Alt+S\r\n# EditZones = Ctrl+Alt+";

        // Act
        string off = HotkeysText.Unassign(Crlf, "SnipAndEdit", null);
        string on = HotkeysText.Assign(Crlf, "EditZones", null, "Ctrl+Alt+Z");

        // Assert: the indent too
        Assert.Equal("  # SnipAndEdit = Ctrl+Alt+S\r\n# EditZones = Ctrl+Alt+", off);
        Assert.Equal("  SnipAndEdit = Ctrl+Alt+S\r\nEditZones = Ctrl+Alt+Z", on);
    }

    [Fact]
    public void AShortcutOfACommaOrAHash_IsTheKey_NotAValueOrAComment()
    {
        // Act
        IReadOnlyList<HotkeyLineModel> lines = HotkeysText.LinesOf(
            "SnipAndEdit = Ctrl+, # comma\nEditZones = Ctrl+#, work",
            _actions);

        // Assert
        Assert.Equal(("Ctrl+,", null, " # comma"), (lines[0].Shortcut, lines[0].Argument, lines[0].Comment));
        Assert.Equal(("Ctrl+#", "work"), (lines[1].Shortcut, lines[1].Argument));
    }
}
