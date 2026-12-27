using System.Drawing;
using System.Windows.Forms;
using CincoVertice.MyTools.Ui.FileExplorer.Presenters;
using CincoVertice.MyTools.Ui.FileExplorer.Services;
using CincoVertice.MyTools.Ui.Win.FileExplorer;
using CincoVertice.MyTools.Ui.Win.Tests.JsonEditor;
using Xunit;

namespace CincoVertice.MyTools.Ui.Win.Tests.FileExplorer;

public sealed class FolderSizeFormTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"sizes-{Guid.NewGuid():N}");

    public FolderSizeFormTests()
    {
        Directory.CreateDirectory(Path.Combine(_folder, "Photos"));
        File.WriteAllBytes(Path.Combine(_folder, "Photos", "lake.png"), new byte[300]);
        File.WriteAllBytes(Path.Combine(_folder, "plan.txt"), new byte[100]);
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheWindow_ListsWhatTakesTheSpace_AndGoesIntoAFolder(bool isDark)
    {
        StaThread.Run(() =>
        {
            // Arrange
            var context = new WindowsFormsSynchronizationContext();
            SynchronizationContext.SetSynchronizationContext(context);
            using var form = new FolderSizeForm(isDark)
            {
                ShowInTaskbar = false,
                Location = new Point(-5000, 100),
            };
            using var presenter = new FolderSizePresenter(form, new DiskFolderSizeReader(), _folder);
            form.Show();

            // Act
            presenter.Start();
            DateTime end = DateTime.UtcNow.AddSeconds(5);

            while (form.RowTexts.Count == 0 && DateTime.UtcNow < end)
            {
                Application.DoEvents();
                SynchronizationContext.SetSynchronizationContext(context);
                Thread.Sleep(10);
            }

            IReadOnlyList<string> rows = form.RowTexts;
            string status = form.StatusText;
            form.OpenRow(0);

            // Assert
            Assert.Equal(
                [$"Photos | 300 bytes | {0.75:P1} | 1", $"plan.txt | 100 bytes | {0.25:P1} | "], rows);
            Assert.Equal("400 bytes in 2 files and 1 folder", status);
            Assert.StartsWith("Photos - Folder sizes", form.Text);
            Assert.StartsWith("lake.png | 300 bytes", Assert.Single(form.RowTexts));
        });
    }
}
