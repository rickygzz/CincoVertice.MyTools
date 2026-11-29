using CincoVertice.Common.WinApi.Libs.Enums;
using CincoVertice.MyTools.Ui.Keyboard.Interfaces;
using CincoVertice.MyTools.Ui.Keyboard.Models;
using CincoVertice.MyTools.Ui.Win.Shell.Actions;
using CincoVertice.MyTools.Ui.Win.Shell.Models;
using CincoVertice.MyTools.Ui.Win.Shell.Services;
using CincoVertice.MyTools.Ui.Win.Shell.Services.Config;

namespace CincoVertice.MyTools.Ui.Win.Keyboard.Services;

/// <summary>The hotkeys hotkeys.cfg has for the actions and scripts there are now, read each time.</summary>
public sealed class ConfiguredHotkeySource : IKeyboardHotkeySource
{
    private readonly Func<IReadOnlyCollection<IAppAction>> _actions;
    private readonly HotkeyConfigService _config;

    /// <param name="actions">
    ///     Asked for when the hotkeys are read, not before: the actions' catalog holds the keyboard's own action,
    ///     which needs this, so taking the catalog itself would make the container wait for itself.
    /// </param>
    public ConfiguredHotkeySource(Func<IReadOnlyCollection<IAppAction>> actions, HotkeyConfigService config)
    {
        _actions = actions;
        _config = config;
    }

    public IReadOnlyList<KeyboardHotkeyModel> GetHotkeys() =>
        [.. _config.Load(_actions()).Bindings.Select(ToModel)];

    public static KeyboardHotkeyModel ToModel(HotkeyBindingModel binding) => new(
        binding.ActionName,
        binding.Shortcut,
        ModifiersOf(binding.Modifiers),
        (int)binding.Key,
        binding.Argument);

    public static KeyboardModifiers ModifiersOf(FSModifiers modifiers)
    {
        KeyboardModifiers result = KeyboardModifiers.None;

        if (modifiers.HasFlag(FSModifiers.MOD_CONTROL))
        {
            result |= KeyboardModifiers.Ctrl;
        }

        if (modifiers.HasFlag(FSModifiers.MOD_ALT))
        {
            result |= KeyboardModifiers.Alt;
        }

        if (modifiers.HasFlag(FSModifiers.MOD_SHIFT))
        {
            result |= KeyboardModifiers.Shift;
        }

        if (modifiers.HasFlag(FSModifiers.MOD_WIN))
        {
            result |= KeyboardModifiers.Win;
        }

        return result;
    }
}
