namespace CincoVertice.MyTools.Ui.Diagramming.Services;

/// <summary>A Mermaid text that can't be read, saying where and why, as "Line 3: ( isn't closed with )".</summary>
public sealed class MermaidException(string message) : Exception(message);
