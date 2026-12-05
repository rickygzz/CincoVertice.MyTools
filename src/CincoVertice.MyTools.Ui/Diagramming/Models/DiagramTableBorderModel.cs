namespace CincoVertice.MyTools.Ui.Diagramming.Models;

/// <summary>A border inside a table, between two columns or two rows, which can be dragged.</summary>
/// <param name="IsColumn">True for a border between columns, false for one between rows.</param>
/// <param name="Index">The column or row before it, from 0.</param>
public sealed record DiagramTableBorderModel(bool IsColumn, int Index);
