using System.Drawing;
using System.Windows.Forms;
using CincoVertice.MyTools.Ui.Win.Behaviors;
using CincoVertice.MyTools.Ui.Win.Tests.JsonEditor;
using Xunit;

namespace CincoVertice.MyTools.Ui.Win.Tests.Behaviors;

/// <summary>Moves forms that are shown, which take the foreground; halves of the main screen stand for two screens.</summary>
[Collection(KeyboardFocusCollection.Name)]
[Trait("Category", "Desktop")]
public class MoveToScreenTests
{
    [Theory]
    [InlineData(FormWindowState.Normal)]
    [InlineData(FormWindowState.Maximized)]
    public void MoveInto_AnOpenForm_MovesAndKeepsItsState(FormWindowState state)
    {
        StaThread.Run(() =>
        {
            Rectangle screen = Screen.PrimaryScreen!.WorkingArea;
            var half = new Rectangle(screen.Left + screen.Width / 2, screen.Top, screen.Width / 2, screen.Height);
            using var form = new Form
            {
                StartPosition = FormStartPosition.Manual,
                Location = screen.Location,
                Size = new Size(400, 300),
            };
            form.Show();
            form.WindowState = state;

            form.MoveInto(half, new Point(half.Left + half.Width / 2, half.Top + half.Height / 2));

            Assert.Equal(state, form.WindowState);
            Rectangle bounds = state == FormWindowState.Normal ? form.Bounds : form.RestoreBounds;
            Assert.Equal(new Size(400, 300), bounds.Size);
            Assert.True(half.Contains(bounds), $"{bounds} isn't in {half}");
        });
    }

    [Fact]
    public void MoveToCursorScreen_AFormAlreadyThere_StaysWhereItIs()
    {
        StaThread.Run(() =>
        {
            Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
            using var form = new Form
            {
                StartPosition = FormStartPosition.Manual,
                Bounds = new Rectangle(area.Left + 13, area.Top + 17, 400, 300),
            };
            form.Show();
            Rectangle before = form.Bounds;

            form.MoveToCursorScreen();

            Assert.Equal(before, form.Bounds);
        });
    }
}
