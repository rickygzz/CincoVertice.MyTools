namespace CincoVertice.MyTools.Ui.HotkeyEditor.Models;

/// <summary>What the hotkeys window keeps between runs.</summary>
/// <param name="IsDark">Dark or light, as chosen with its button; null to follow Windows' mode.</param>
public sealed record HotkeyEditorSettingsModel(bool? IsDark);
