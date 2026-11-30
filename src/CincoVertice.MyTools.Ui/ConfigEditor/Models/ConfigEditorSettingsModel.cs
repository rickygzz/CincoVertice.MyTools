namespace CincoVertice.MyTools.Ui.ConfigEditor.Models;

/// <summary>What the config editor keeps between runs.</summary>
/// <param name="IsDark">Dark or light, as chosen with its button; null to follow Windows' mode.</param>
public sealed record ConfigEditorSettingsModel(bool? IsDark);
