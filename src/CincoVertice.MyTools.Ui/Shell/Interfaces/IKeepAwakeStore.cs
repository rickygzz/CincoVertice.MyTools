namespace CincoVertice.MyTools.Ui.Shell.Interfaces;

/// <summary>Keeps whether the computer is kept awake, so the app turns it on again when it starts.</summary>
public interface IKeepAwakeStore
{
    /// <summary>What was saved last; false when nothing was, or it can't be read.</summary>
    bool Load();

    /// <summary>Saves it. A failure only loses it: it never stops the app.</summary>
    void Save(bool isOn);
}
