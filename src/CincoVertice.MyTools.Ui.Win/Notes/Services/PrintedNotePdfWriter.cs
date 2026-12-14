using System.ComponentModel;
using System.Drawing.Printing;
using CincoVertice.Common.WinApi.Libs;
using CincoVertice.Common.WinApi.Libs.Structs;
using CincoVertice.MyTools.Ui.Help.Models;
using CincoVertice.MyTools.Ui.Notes.Interfaces;
using CincoVertice.MyTools.Ui.Win.Help.Services;

namespace CincoVertice.MyTools.Ui.Win.Notes.Services;

/// <summary>
///     A note as a PDF, printed to Windows' own "Microsoft Print to PDF": the page the preview lays out
///     (<see cref="MarkdownRtfWriter" />, in light colors, as wide as the paper between its margins), drawn page by
///     page by RichEdit itself (EM_FORMATRANGE), so text stays text and pictures come along. On the UI thread only.
/// </summary>
public sealed class PrintedNotePdfWriter : INotePdfWriter
{
    /// <summary>The printer that writes PDF files, which comes with Windows.</summary>
    public const string PrinterName = "Microsoft Print to PDF";

    // RichEdit measures in twips, printing in hundredths of an inch
    private const double TwipsPerHundredth = 14.4;

    // How long the spooler may take to finish the file after printing returns
    private static readonly TimeSpan FileWait = TimeSpan.FromSeconds(10);

    /// <summary>Whether the PDF printer is there to print to.</summary>
    public static bool IsAvailable => PrinterSettings.InstalledPrinters.Cast<string>()
        .Contains(PrinterName, StringComparer.OrdinalIgnoreCase);

    public void Write(MarkdownDocumentModel document, string title, string path)
    {
        if (!IsAvailable)
        {
            throw new IOException(
                $"{PrinterName} isn't installed: tick it in \"Turn Windows features on or off\", then export again.");
        }

        if (File.Exists(path))
        {
            File.Delete(path);
        }

        using var print = new PrintDocument
        {
            DocumentName = title,
            PrintController = new StandardPrintController(),
        };

        print.PrinterSettings.PrinterName = PrinterName;
        print.PrinterSettings.PrintToFile = true;
        print.PrinterSettings.PrintFileName = path;

        PageSettings page = print.DefaultPageSettings;
        int width = (int)((page.Bounds.Width - page.Margins.Left - page.Margins.Right) * TwipsPerHundredth);

        using var box = new RichTextBox { DetectUrls = false, WordWrap = true };
        _ = box.Handle;
        box.Rtf = MarkdownRtfWriter.Write(document, width).Rtf;
        RemoveMarks(box);

        int from = 0;
        print.PrintPage += (_, e) => from = PrintPage(box, e, from);

        try
        {
            print.Print();
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidPrinterException)
        {
            throw new IOException(exception.Message, exception);
        }
        finally
        {
            // RichEdit keeps what it measured for the printer until told it's done
            User32.SendMessage(box.Handle, User32.EM_FORMATRANGE, 0, 0);
        }

        WaitForFile(path);
    }

    // The marks the writer puts before links and headings, for the preview to find, aren't text
    private static void RemoveMarks(RichTextBox box)
    {
        string mark = MarkdownRtfWriter.Mark.ToString();

        for (int at = box.Find(mark, 0, RichTextBoxFinds.MatchCase | RichTextBoxFinds.NoHighlight);
             at >= 0;
             at = box.Find(mark, at, RichTextBoxFinds.MatchCase | RichTextBoxFinds.NoHighlight))
        {
            box.Select(at, 1);
            box.SelectedText = string.Empty;
        }
    }

    /// <returns>The first character of the next page.</returns>
    private static int PrintPage(RichTextBox box, PrintPageEventArgs e, int from)
    {
        Graphics graphics = e.Graphics!;
        Rectangle margins = e.MarginBounds;
        Rectangle paper = e.PageBounds;

        // The printer's graphics start where it can print, not at the paper's corner
        float left = e.PageSettings.HardMarginX;
        float top = e.PageSettings.HardMarginY;

        nint hdc = graphics.GetHdc();
        int next;

        try
        {
            var range = new FORMATRANGE
            {
                Hdc = hdc,
                HdcTarget = hdc,
                Rc = TwipsOf(margins.Left - left, margins.Top - top, margins.Right - left, margins.Bottom - top),
                RcPage = TwipsOf(0, 0, paper.Width, paper.Height),
                Chrg = new CHARRANGE { CpMin = from, CpMax = -1 },
            };

            next = (int)User32.SendMessage(box.Handle, User32.EM_FORMATRANGE, 1, ref range);
        }
        finally
        {
            graphics.ReleaseHdc(hdc);
        }

        // A page that takes nothing would come back forever
        e.HasMorePages = next > from && next < box.TextLength;

        return next;
    }

    private static RECT TwipsOf(float left, float top, float right, float bottom) => new()
    {
        Left = (int)(left * TwipsPerHundredth),
        Top = (int)(top * TwipsPerHundredth),
        Right = (int)(right * TwipsPerHundredth),
        Bottom = (int)(bottom * TwipsPerHundredth),
    };

    // The spooler may write the file a moment after printing returns
    private static void WaitForFile(string path)
    {
        DateTime until = DateTime.UtcNow + FileWait;

        while (DateTime.UtcNow < until)
        {
            try
            {
                if (File.Exists(path) && new FileInfo(path).Length > 0)
                {
                    using FileStream _ = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read);

                    return;
                }
            }
            catch (IOException)
            {
                // Still being written
            }

            Thread.Sleep(100);
        }

        throw new IOException($"{PrinterName} didn't write the file in time; it may still appear.");
    }
}
