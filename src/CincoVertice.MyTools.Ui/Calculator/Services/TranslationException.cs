namespace CincoVertice.MyTools.Ui.Calculator.Services;

/// <summary>Why a text couldn't be translated, said so the calculator can show it.</summary>
public sealed class TranslationException : Exception
{
    public TranslationException(string message)
        : base(message)
    {
    }

    public TranslationException(string message, Exception inner)
        : base(message, inner)
    {
    }
}
