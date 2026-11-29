namespace CincoVertice.MyTools.Ui.Keyboard.Models;

/// <summary>A key as the window draws it: where, in key widths, its texts and its state.</summary>
public sealed record KeyCapModel(
    int ScanCode,
    double X,
    double Y,
    double Width,
    double Height,
    IReadOnlyList<KeyCapTextModel> Texts,
    KeyCapState State = KeyCapState.None)
{
    /// <summary>The text at a place; null when there's none.</summary>
    public string? TextAt(KeyCapPlace place) => Texts.FirstOrDefault(text => text.Place == place)?.Text;
}
