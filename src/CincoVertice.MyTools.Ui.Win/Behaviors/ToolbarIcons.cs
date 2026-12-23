using System.Collections;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using CincoVertice.Common.WinApi.Libs.Enums;

namespace CincoVertice.MyTools.Ui.Win.Behaviors;

/// <summary>
///     Toolbar buttons shown as icons from Windows' icon font (<see cref="ToolbarGlyphs" />), their text as their
///     tooltip (WinForms' own, from the text without its <c>&amp;</c>, so a text changed later is the tooltip too).
///     The icons are drawn in their toolbar's text color, at the window's monitor's scaling, and again when either
///     changes: dark windows set their toolbars' colors through <see cref="DarkToolStrips" />, which this follows.
///     WinForms takes Alt and a letter only for a button that shows its text, so this takes them for the buttons
///     shown as icons, while a window of the owner's form has the focus.
///     Menu items keep their text, the icon in the menu's image margin, as Windows' own menus show them.
///     A window makes one, lists its buttons, then attaches it:
///     <code>_icons = new ToolbarIcons { { SaveButton, ToolbarGlyphs.Save } }; _icons.Attach(this);</code>
/// </summary>
public sealed class ToolbarIcons : IEnumerable<ToolStripItem>, IMessageFilter
{
    // At 100% scaling, as Windows Explorer's toolbars
    private const int Size = 16;

    private static readonly Lazy<string> _fontName = new(FontName);

    private readonly Dictionary<ToolStripItem, IconSpec> _icons = [];
    private readonly HashSet<ToolStrip> _followed = [];
    private Control? _owner;
    private int _dpi = 96;

    /// <summary>The font the icons are drawn with: Segoe Fluent Icons, else Windows 10's Segoe MDL2 Assets.</summary>
    public static string GlyphFont => _fontName.Value;

    /// <param name="keepsText">The text shown after the icon too: for a button whose text is a value.</param>
    public void Add(ToolStripItem item, char glyph, bool keepsText = false) =>
        Add(item, new IconSpec(glyph, keepsText, null));

    /// <summary>A button with an icon of its own, drawn in the color, in a square of the size.</summary>
    public void Add(ToolStripItem item, Action<Graphics, Rectangle, Color> draw) =>
        Add(item, new IconSpec(default, false, draw));

    /// <summary>No icon for the item any more, as for a menu item about to be removed.</summary>
    public void Remove(ToolStripItem item)
    {
        if (_icons.Remove(item))
        {
            Image? image = item.Image;
            item.Image = null;
            image?.Dispose();
        }
    }

    /// <summary>Another glyph for a button listed, as Play becoming Pause; drawn at once when attached.</summary>
    public void Set(ToolStripItem item, char glyph)
    {
        if (_icons.TryGetValue(item, out IconSpec? icon) && icon.Glyph != glyph)
        {
            _icons[item] = icon with { Glyph = glyph };

            if (_owner is not null)
            {
                Draw(item);
            }
        }
    }

    /// <summary>Draws the icons now, and again when the owner's scaling or a toolbar's text color changes.</summary>
    /// <param name="owner">The form, or the control holding the toolbars.</param>
    public void Attach(Control owner)
    {
        _owner = owner;

        foreach (ToolStripItem item in _icons.Keys)
        {
            Follow(item);
        }

        // Handlers of a reusable behavior, as DragMover's: attached here, not in the designer
        owner.Disposed += Owner_Disposed;
        Application.AddMessageFilter(this);
        DpiFollower.Attach(owner, DrawAll);

        // A tray menu keeps the scaling of the monitor it was made on until it opens on another
        if (owner is ToolStripDropDown menu)
        {
            menu.Opened += (_, _) =>
            {
                if (menu.DeviceDpi != _dpi)
                {
                    DrawAll(menu.DeviceDpi);
                }
            };
        }
    }

    /// <summary>Alt and a letter for a button shown as an icon, as WinForms does it for one showing its text.</summary>
    public bool PreFilterMessage(ref Message m)
    {
        if (m.Msg != (int)WM.WM_SYSCHAR || _owner?.FindForm() is not { } form
            || Control.FromChildHandle(m.HWnd)?.FindForm() != form)
        {
            return false;
        }

        char letter = (char)m.WParam;
        ToolStripItem? item = _icons.Keys.FirstOrDefault(
            button => button.DisplayStyle == ToolStripItemDisplayStyle.Image && button.Enabled && button.Available
                && button.Owner is { Visible: true } && Control.IsMnemonic(letter, button.Text));

        if (item is ToolStripDropDownItem { HasDropDownItems: true } menu and not ToolStripSplitButton)
        {
            menu.ShowDropDown();
        }
        else
        {
            item?.PerformClick();
        }

        return item is not null;
    }

    public IEnumerator<ToolStripItem> GetEnumerator() => _icons.Keys.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <returns>A glyph drawn in the color, in a square of the size in pixels; for the tests too.</returns>
    public static Bitmap DrawGlyph(char glyph, int size, Color color)
    {
        var picture = new Bitmap(size, size);

        using Graphics graphics = Graphics.FromImage(picture);
        graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        DrawGlyph(graphics, glyph, new RectangleF(0, 0, size, size), color);

        return picture;
    }

    /// <summary>A glyph drawn in the color, filling the place: for an icon drawn of parts.</summary>
    public static void DrawGlyph(Graphics graphics, char glyph, RectangleF place, Color color)
    {
        using var font = new Font(GlyphFont, place.Height, GraphicsUnit.Pixel);
        using var brush = new SolidBrush(color);
        using var format = new StringFormat(StringFormat.GenericTypographic)
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,

            // Without typographic's LineLimit: it leaves out a line that doesn't fit whole, and the glyph is as high as
            // its place, so rounding left every icon empty at 125% and 150%
            FormatFlags = StringFormatFlags.NoClip,
        };

        graphics.DrawString(glyph.ToString(), font, brush, place, format);
    }

    private static string FontName()
    {
        using var installed = new InstalledFontCollection();
        HashSet<string> names = [.. installed.Families.Select(family => family.Name)];

        return names.Contains("Segoe Fluent Icons") ? "Segoe Fluent Icons" : "Segoe MDL2 Assets";
    }

    private void Add(ToolStripItem item, IconSpec icon)
    {
        _icons[item] = icon;
        item.ImageScaling = ToolStripItemImageScaling.None;

        if (item is not ToolStripMenuItem)
        {
            item.DisplayStyle = icon.KeepsText
                ? ToolStripItemDisplayStyle.ImageAndText
                : ToolStripItemDisplayStyle.Image;
            item.AutoToolTip = true;
        }

        // One added once attached, as a menu item made later, is drawn at once
        if (_owner is not null)
        {
            Follow(item);
            Draw(item);
        }
    }

    private void Follow(ToolStripItem item)
    {
        if (item.Owner is ToolStrip strip && _followed.Add(strip))
        {
            strip.ForeColorChanged += Strip_ForeColorChanged;
        }
    }

    private void DrawAll(int dpi)
    {
        _dpi = dpi;

        foreach (ToolStripItem item in _icons.Keys)
        {
            Draw(item);
        }
    }

    private void Draw(ToolStripItem item)
    {
        IconSpec icon = _icons[item];
        int size = DpiFollower.Scaled(Size, _dpi);
        Color color = item.Owner?.ForeColor ?? SystemColors.ControlText;
        Bitmap picture;

        if (icon.Draw is { } draw)
        {
            picture = new Bitmap(size, size);

            using Graphics graphics = Graphics.FromImage(picture);
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            draw(graphics, new Rectangle(0, 0, size, size), color);
        }
        else
        {
            picture = DrawGlyph(icon.Glyph, size, color);
        }

        Image? old = item.Image;
        item.Image = picture;
        old?.Dispose();
    }

    private void Strip_ForeColorChanged(object? sender, EventArgs e)
    {
        foreach (ToolStripItem item in _icons.Keys.Where(item => item.Owner == sender))
        {
            Draw(item);
        }
    }

    private void Owner_Disposed(object? sender, EventArgs e)
    {
        Application.RemoveMessageFilter(this);

        foreach (ToolStripItem item in _icons.Keys)
        {
            Image? image = item.Image;
            item.Image = null;
            image?.Dispose();
        }
    }

    private sealed record IconSpec(
        char Glyph, bool KeepsText, Action<Graphics, Rectangle, Color>? Draw);
}
