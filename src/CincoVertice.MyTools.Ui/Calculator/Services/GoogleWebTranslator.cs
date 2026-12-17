using System.Net;
using System.Text;
using System.Text.Json;
using CincoVertice.MyTools.Ui.Calculator.Interfaces;
using CincoVertice.MyTools.Ui.Calculator.Models;

namespace CincoVertice.MyTools.Ui.Calculator.Services;

/// <summary>
///     Google Translate's web endpoint, the one its own pages use: no key, but no promise either. It isn't an API Google
///     offers, so it may refuse a run of requests for a while, or change its answer; both are said, not thrown at the
///     user. A long text goes in parts, each short enough for a link.
/// </summary>
public sealed class GoogleWebTranslator : ITextTranslator
{
    /// <summary>The most characters a request carries; a longer text is split at spaces.</summary>
    public const int MaxPart = 1500;

    private const string Address = "https://translate.googleapis.com/translate_a/single";

    private readonly HttpClient _http;

    public GoogleWebTranslator(HttpClient http)
    {
        _http = http;
    }

    public async Task<TranslatedTextModel> TranslateAsync(
        string text,
        string target,
        CancellationToken cancellation = default)
    {
        var translated = new StringBuilder();
        string? source = null;

        foreach (string part in PartsOf(text))
        {
            (string partText, string? partSource) = await TranslatePartAsync(part, target, cancellation);

            if (translated.Length > 0 && !char.IsWhiteSpace(translated[^1]) && !partText.StartsWith(' '))
            {
                translated.Append(' ');
            }

            translated.Append(partText);
            source ??= partSource;
        }

        return new TranslatedTextModel(translated.ToString(), source);
    }

    /// <summary>The text in parts of at most <see cref="MaxPart" /> characters, split after a space when there's one.</summary>
    public static IReadOnlyList<string> PartsOf(string text)
    {
        List<string> parts = [];
        int start = 0;

        while (text.Length - start > MaxPart)
        {
            int space = text.LastIndexOf(' ', start + MaxPart - 1, MaxPart);
            int end = space > start ? space + 1 : start + MaxPart;

            parts.Add(text[start..end].TrimEnd());
            start = end;
        }

        parts.Add(text[start..]);

        return parts;
    }

    /// <summary>
    ///     Reads an answer: an array whose first item lists the sentences, each with its translation first, and whose
    ///     third is the language found.
    /// </summary>
    /// <exception cref="TranslationException">It isn't that.</exception>
    public static TranslatedTextModel Read(string answer)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(answer);
            JsonElement root = document.RootElement;
            var text = new StringBuilder();

            foreach (JsonElement sentence in root[0].EnumerateArray())
            {
                if (sentence.ValueKind == JsonValueKind.Array && sentence[0].ValueKind == JsonValueKind.String)
                {
                    text.Append(sentence[0].GetString());
                }
            }

            string? source = root.GetArrayLength() > 2 && root[2].ValueKind == JsonValueKind.String
                ? root[2].GetString()
                : null;

            return text.Length > 0
                ? new TranslatedTextModel(text.ToString(), source)
                : throw Unread();
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or IndexOutOfRangeException)
        {
            throw Unread(ex);
        }
    }

    private static TranslationException Unread(Exception? inner = null)
    {
        const string message = "Google Translate's answer wasn't understood: Google may have changed it";

        return inner is null ? new TranslationException(message) : new TranslationException(message, inner);
    }

    private async Task<(string Text, string? Source)> TranslatePartAsync(
        string part,
        string target,
        CancellationToken cancellation)
    {
        string address = $"{Address}?client=gtx&sl=auto&tl={Uri.EscapeDataString(target)}&dt=t"
            + $"&q={Uri.EscapeDataString(part)}";
        HttpResponseMessage response;

        try
        {
            response = await _http.GetAsync(address, cancellation);
        }
        catch (HttpRequestException ex)
        {
            throw new TranslationException($"Google Translate couldn't be reached: {ex.Message}", ex);
        }
        catch (TaskCanceledException ex) when (!cancellation.IsCancellationRequested)
        {
            throw new TranslationException("Google Translate didn't answer in time", ex);
        }

        using (response)
        {
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                throw new TranslationException(
                    "Google Translate refused: too many translations in a short time. Try again later");
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new TranslationException(
                    $"Google Translate refused: {(int)response.StatusCode} {response.ReasonPhrase}");
            }

            TranslatedTextModel read = Read(await response.Content.ReadAsStringAsync(cancellation));

            return (read.Text, read.Source);
        }
    }
}
