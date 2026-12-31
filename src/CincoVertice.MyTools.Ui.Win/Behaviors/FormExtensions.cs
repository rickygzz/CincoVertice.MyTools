using CincoVertice.Common.WinApi.Helpers;

namespace CincoVertice.MyTools.Ui.Win.Behaviors;

public static class FormExtensions
{
    /// <summary>
    ///     Brings the form to the foreground with the keyboard focus when it is shown, even while another application
    ///     is active, e.g. a dialog opened from a global hotkey. Windows would otherwise show it without focus.
    /// </summary>
    public static void ActivateWhenShown(this Form form)
    {
        form.Shown += (_, _) =>
        {
            WindowHelper.ForceForeground(form.Handle);
            form.Activate();
        };
    }

    /// <summary>
    ///     Centers the form on the screen the mouse cursor is on.
    /// </summary>
    public static void CenterOnCursorScreen(this Form form)
    {
        Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;

        form.Location = new Point(
            area.Left + (area.Width - form.Width) / 2,
            area.Top + (area.Height - form.Height) / 2);
    }

    /// <summary>
    ///     Centers the form on the mouse cursor, inside the working area of the screen the cursor is on.
    /// </summary>
    public static void CenterOnCursor(this Form form)
    {
        Point cursor = Cursor.Position;

        form.Location = PlacedAt(cursor, form.Size, Screen.FromPoint(cursor).WorkingArea);
    }

    /// <summary>
    ///     Moves the form to the screen the mouse cursor is on, centered on the cursor, maximized there if it was. An
    ///     open form already on that screen stays where the user put it.
    /// </summary>
    public static void MoveToCursorScreen(this Form form)
    {
        Point cursor = Cursor.Position;
        Screen screen = Screen.FromPoint(cursor);

        if (!form.Visible || !Screen.FromControl(form).Equals(screen))
        {
            form.MoveInto(screen.WorkingArea, cursor);
        }
    }

    /// <summary>Moves the form into the area, centered on the cursor, smaller when it wouldn't fit.</summary>
    internal static void MoveInto(this Form form, Rectangle area, Point cursor)
    {
        // A maximized form keeps to its screen: its place only changes while it isn't
        bool isMaximized = form.WindowState == FormWindowState.Maximized;

        if (isMaximized)
        {
            form.WindowState = FormWindowState.Normal;
        }

        // On a screen with another scaling the first move changes its size, so it's placed again at the new one
        form.Location = PlacedAt(cursor, form.Size, area);
        form.Size = new Size(Math.Min(form.Width, area.Width), Math.Min(form.Height, area.Height));
        form.Location = PlacedAt(cursor, form.Size, area);

        if (isMaximized)
        {
            form.WindowState = FormWindowState.Maximized;
        }
    }

    /// <summary>
    ///     Where a window of this size goes to be centered on the cursor, moved inside the area where it would leave
    ///     it; one larger than the area starts at its top left corner.
    /// </summary>
    internal static Point PlacedAt(Point cursor, Size size, Rectangle area) => new(
        Math.Max(area.Left, Math.Min(cursor.X - size.Width / 2, area.Right - size.Width)),
        Math.Max(area.Top, Math.Min(cursor.Y - size.Height / 2, area.Bottom - size.Height)));

    /// <summary>
    ///     Moves the form up if its bottom edge is below its screen's working area, e.g. after it grew.
    /// </summary>
    public static void KeepBottomOnScreen(this Form form)
    {
        Rectangle area = Screen.FromControl(form).WorkingArea;

        if (form.Bottom > area.Bottom)
        {
            form.Top = Math.Max(area.Top, area.Bottom - form.Height);
        }
    }

    /// <summary>Shows a minimized form again, as it was before; any other form stays as it is.</summary>
    public static void Restore(this Form form)
    {
        if (form.WindowState == FormWindowState.Minimized)
        {
            form.WindowState = FormWindowState.Normal;
        }
    }

    /// <summary>
    ///     Hides the form when it is minimized, so it goes to the systray instead of the taskbar.
    /// </summary>
    public static void HideOnMinimize(this Form form)
    {
        form.Resize += (_, _) =>
        {
            if (form.WindowState == FormWindowState.Minimized)
            {
                form.Hide();
            }
        };
    }

    /// <summary>
    ///     Makes a user close (X, Alt+F4, Close()) hide the form instead, so a singleton form is not disposed and can
    ///     be shown again. Windows shutdown, Task Manager, Application.Exit, etc. still close it.
    /// </summary>
    public static void HideOnUserClose(this Form form)
    {
        form.FormClosing += (_, e) =>
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                form.Hide();
            }
        };
    }

    /// <summary>
    ///     Makes F1 in the form open the user guide at its page. F1 goes to the control with the focus first, then up
    ///     to the form, so no control has to know about it.
    /// </summary>
    /// <param name="topic">The page, as a link, e.g. "04-snipping.md#recordingcfg"; asked each time.</param>
    /// <param name="openHelp">Opens the guide at a link.</param>
    public static void OpenHelpOnF1(this Form form, Func<string> topic, Action<string> openHelp)
    {
        form.HelpRequested += (_, e) =>
        {
            e.Handled = true;
            openHelp(topic());
        };
    }
}
