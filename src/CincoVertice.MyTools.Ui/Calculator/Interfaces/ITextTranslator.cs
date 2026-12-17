using CincoVertice.MyTools.Ui.Calculator.Models;
using CincoVertice.MyTools.Ui.Calculator.Services;

namespace CincoVertice.MyTools.Ui.Calculator.Interfaces;

/// <summary>Translates text, online: the calculator's br:, en: and sp: lines.</summary>
public interface ITextTranslator
{
    /// <summary>The text in another language, the one it's in found by the service.</summary>
    /// <param name="target">The language to translate to, as the service names it: pt, en, es.</param>
    /// <exception cref="TranslationException">The service couldn't be reached, refused, or wasn't understood.</exception>
    Task<TranslatedTextModel> TranslateAsync(string text, string target, CancellationToken cancellation = default);
}
