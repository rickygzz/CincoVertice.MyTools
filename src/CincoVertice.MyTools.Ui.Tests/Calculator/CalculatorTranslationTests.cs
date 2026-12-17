using CincoVertice.MyTools.Ui.Calculator.Models;
using CincoVertice.MyTools.Ui.Calculator.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.Calculator;

public class CalculatorTranslationTests
{
    [Theory]
    [InlineData("br: ¿Dónde está la estación?", "pt", "¿Dónde está la estación?")]
    [InlineData("bR: hola", "pt", "hola")]
    [InlineData("en:Bom dia", "en", "Bom dia")]
    [InlineData("  sp :  Good morning  ", "es", "Good morning")]
    [InlineData("pt: hello", "pt", "hello")]
    [InlineData("ES: hello", "es", "hello")]
    public void Of_ReadsTheLanguageAndTheText(string line, string target, string text)
    {
        Assert.Equal(new CalculatorTranslationModel(target, text), CalculatorTranslation.Of(line));
    }

    [Theory]
    [InlineData("br:")]
    [InlineData("en:   ")]
    [InlineData("xx: hola")]
    [InlineData("10:30 + 1")]
    [InlineData("2 + 3")]
    [InlineData("brr: hola")]
    public void Of_IsNull_ForAnythingElse(string line)
    {
        Assert.Null(CalculatorTranslation.Of(line));
    }

    [Theory]
    [InlineData("br:", true)]
    [InlineData("sp: Good", true)]
    [InlineData("br", false)]
    [InlineData("x: 2", false)]
    public void IsTranslation_FromTheColonOn(string line, bool expected)
    {
        Assert.Equal(expected, CalculatorTranslation.IsTranslation(line));
    }
}
