using System.Drawing;
using System.Windows.Forms;
using CincoVertice.MyTools.Ui.Win.Diagramming;
using CincoVertice.MyTools.Ui.Win.Snipping;
using CincoVertice.MyTools.Ui.Win.Zones;
using Xunit;

namespace CincoVertice.MyTools.Ui.Win.Tests.Behaviors;

/// <summary>
///     A list in a toolbar is drawn by Windows alone (FlatStyle.System). The toolbar's own default, Popup, has WinForms
///     paint a flat border over what Windows drew, so the list was drawn twice whenever the mouse went over it or
///     left it, and blinked.
/// </summary>
public sealed class ToolbarComboBoxTests
{
    public static TheoryData<string> Forms => ["Diagram editor", "Snip editor", "Zone editor"];

    private static Form Create(string name) => name switch
    {
        "Diagram editor" => new DiagramEditorForm(),
        "Snip editor" => new SnipEditorForm(new Bitmap(40, 30)),
        _ => new ZoneEditorForm(),
    };

    private static IEnumerable<ToolStripComboBox> ComboBoxesIn(Control control) =>
        control.Controls.Cast<Control>().SelectMany(child => child is ToolStrip strip
            ? strip.Items.OfType<ToolStripComboBox>().Concat(ComboBoxesIn(child))
            : ComboBoxesIn(child));

    [Theory]
    [MemberData(nameof(Forms))]
    public void EveryToolbarList_IsDrawnByWindowsAlone(string name)
    {
        // Arrange
        using Form form = Create(name);

        // Act
        List<ToolStripComboBox> lists = [.. ComboBoxesIn(form)];

        // Assert
        Assert.NotEmpty(lists);
        Assert.All(lists, list => Assert.True(list.FlatStyle == FlatStyle.System, $"{list.Name} is {list.FlatStyle}"));
    }
}
.