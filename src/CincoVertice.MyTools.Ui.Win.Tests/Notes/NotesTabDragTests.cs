using System.Drawing;
using System.Windows.Forms;
using CincoVertice.Common.Application.Scripting.Models;
using CincoVertice.MyTools.Ui.Notes.Interfaces;
using CincoVertice.MyTools.Ui.Notes.Models;
using CincoVertice.MyTools.Ui.Notes.Presenters;
using CincoVertice.MyTools.Ui.Notes.Services;
using CincoVertice.MyTools.Ui.Win.Notes;
using CincoVertice.MyTools.Ui.Win.Scripting.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Win.Tests.Notes;

/// <summary>A tab dragged with the real mouse, which only the window in front gets.</summary>
[Trait("Category", "Desktop")]
[Collection(KeyboardFocusCollection.Name)]
public sealed class NotesTabDragTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"notes-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Fact]
    public void DraggingATabWithTheMouse_MovesIt()
    {
        // Arrange: three notes, on the screen and in front
        Directory.CreateDirectory(_folder);

        foreach (string name in new[] { "Alpha", "Bravo", "Charlie" })
        {
            File.WriteAllText(Path.Combine(_folder, name + ".md"), name);
        }

        var settings = new MemorySettings(new NotesSettingsModel(
            [.. new[] { "Alpha", "Bravo", "Charlie" }.Select(name => new NoteTabSettingsModel(Path.Combine(_folder, name + ".md"), 0))],
            0));
        using var form = new NotesForm(isDark: false)
        {
            StartPosition = FormStartPosition.Manual,
            Location = new Point(200, 200),
            Size = new Size(700, 400),
            TopMost = true,
        };
        new NotesPresenter(form, new DiskNoteFiles(), settings, _folder).Start();
        form.Show();
        form.Activate();
        Pump(200);
        Point before = Cursor.Position;

        try
        {
            // Act: Alpha pressed, dragged past Charlie's middle, let go
            Rectangle from = form.TabOnScreen(0);
            Rectangle to = form.TabOnScreen(2);
            Point start = new(from.Left + (from.Width / 2), from.Top + (from.Height / 2));
            ScriptMouse.MoveTo(start);
            Pump(50);
            ScriptMouse.Press(ScriptMouseButton.Left, isDown: true);
            Pump(50);

            for (int x = start.X; x <= to.Right - 4; x += 6)
            {
                ScriptMouse.MoveTo(new Point(x, start.Y));
                Pump(15);
            }

            ScriptMouse.Press(ScriptMouseButton.Left, isDown: false);
            Pump(100);
        }
        finally
        {
            ScriptMouse.MoveTo(before);
        }

        // Assert: Alpha is last, shown, and kept so
        Assert.Equal(["Bravo", "Charlie", "Alpha"], form.TabTitles);
        Assert.Equal(2, form.ShownTab);
        form.Close();
        Assert.Equal(
            ["Bravo", "Charlie", "Alpha"],
            settings.Saved!.Tabs.Select(tab => Path.GetFileNameWithoutExtension(tab.Path)));
    }

    private static void Pump(int milliseconds)
    {
        DateTime end = DateTime.UtcNow.AddMilliseconds(milliseconds);

        do
        {
            Application.DoEvents();
            Thread.Sleep(5);
        }
        while (DateTime.UtcNow < end);
    }

    private sealed class MemorySettings(NotesSettingsModel saved) : INotesSettingsStore
    {
        public NotesSettingsModel? Saved { get; private set; } = saved;

        public NotesSettingsModel? Load() => Saved;

        public void Save(NotesSettingsModel settings) => Saved = settings;
    }
}
