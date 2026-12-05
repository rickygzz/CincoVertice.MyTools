namespace CincoVertice.MyTools.Ui.Diagramming.Models;

/// <summary>A ready-made flowchart of the Mermaid window's Templates menu (<see cref="Services.MermaidTemplates"/>).</summary>
/// <param name="Title">Its line in the menu.</param>
/// <param name="Description">What it shows, as its tooltip.</param>
/// <param name="Text">The flowchart, with \n for each new line.</param>
public sealed record MermaidTemplateModel(string Title, string Description, string Text);
