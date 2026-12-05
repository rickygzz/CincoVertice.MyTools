using System.Drawing;
using CincoVertice.MyTools.Ui.Diagramming.Models;
using CincoVertice.MyTools.Ui.Diagramming.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.Diagramming;

public sealed class MermaidTemplatesTests
{
    private static readonly DiagramStyleModel _style = new(
        Color.White, Color.FromArgb(64, 64, 64), 2, false, Color.Black, 14);

    public static TheoryData<string> Titles => [.. MermaidTemplates.All.Select(template => template.Title)];

    [Theory]
    [MemberData(nameof(Titles))]
    public void EveryTemplate_CanBeDrawn(string title)
    {
        // Arrange
        MermaidTemplateModel template = MermaidTemplates.All.Single(template => template.Title == title);

        // Act & Assert: read, and laid out
        Assert.Null(DiagramMermaid.ProblemOf(template.Text));
        Assert.NotNull(DiagramMermaid.LayoutOf(template.Text, _style));
        Assert.DoesNotContain('\r', template.Text);
        Assert.NotEmpty(template.Description);
    }

    [Fact]
    public void TheTitles_AreEachOnce()
    {
        Assert.Equal(
            MermaidTemplates.All.Count,
            MermaidTemplates.All.Select(template => template.Title).Distinct().Count());
    }
}
