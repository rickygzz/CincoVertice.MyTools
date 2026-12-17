using System.Net;
using System.Text;
using CincoVertice.MyTools.Ui.Calculator.Models;
using CincoVertice.MyTools.Ui.Calculator.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.Calculator;

/// <summary>Google's answers, given by a handler of the test's own: nothing goes online.</summary>
public class GoogleWebTranslatorTests
{
    private const string Answer =
        """[[["Onde fica a estação? ","¿Dónde está la estación? ",null,null,10],["Obrigado.","Gracias.",null,null,10]],null,"es",null,null,null,1]""";

    [Fact]
    public async Task TranslateAsync_AsksForTheLanguage_FromAnyOther_AndJoinsTheSentences()
    {
        // Arrange
        var handler = new AnsweringHandler(_ => Ok(Answer));
        var translator = new GoogleWebTranslator(new HttpClient(handler));

        // Act
        TranslatedTextModel translated =
            await translator.TranslateAsync(
                "¿Dónde está la estación? Gracias.", "pt", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(new TranslatedTextModel("Onde fica a estação? Obrigado.", "es"), translated);
        Uri asked = Assert.Single(handler.Asked);
        Assert.Equal("translate.googleapis.com", asked.Host);
        Assert.Contains("sl=auto", asked.Query, StringComparison.Ordinal);
        Assert.Contains("tl=pt", asked.Query, StringComparison.Ordinal);
        Assert.Contains("q=%C2%BFD%C3%B3nde%20est%C3%A1", asked.AbsoluteUri, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TranslateAsync_ALongText_GoesInParts_JoinedWithASpace()
    {
        // Arrange
        string text = string.Join(" ", Enumerable.Repeat("palabra", 400));
        var handler = new AnsweringHandler(_ => Ok("""[[["word","palabra",null,null,1]],null,"es"]"""));
        var translator = new GoogleWebTranslator(new HttpClient(handler));

        // Act
        TranslatedTextModel translated =
            await translator.TranslateAsync(text, "en", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(3, handler.Asked.Count);
        Assert.Equal("word word word", translated.Text);
        Assert.All(GoogleWebTranslator.PartsOf(text), part => Assert.True(part.Length <= GoogleWebTranslator.MaxPart));
        Assert.Equal(text, string.Join(" ", GoogleWebTranslator.PartsOf(text)));
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, "too many translations")]
    [InlineData(HttpStatusCode.Forbidden, "403")]
    public async Task TranslateAsync_ARefusal_IsSaid(HttpStatusCode status, string said)
    {
        // Arrange
        var translator = new GoogleWebTranslator(
            new HttpClient(new AnsweringHandler(_ => new HttpResponseMessage(status))));

        // Act
        TranslationException error = await Assert.ThrowsAsync<TranslationException>(
            () => translator.TranslateAsync("hola", "en", TestContext.Current.CancellationToken));

        // Assert
        Assert.Contains(said, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TranslateAsync_NoConnection_IsSaid()
    {
        // Arrange
        var translator = new GoogleWebTranslator(new HttpClient(
            new AnsweringHandler(_ => throw new HttpRequestException("No such host is known."))));

        // Act
        TranslationException error = await Assert.ThrowsAsync<TranslationException>(
            () => translator.TranslateAsync("hola", "en", TestContext.Current.CancellationToken));

        // Assert
        Assert.Equal("Google Translate couldn't be reached: No such host is known.", error.Message);
    }

    [Theory]
    [InlineData("<html>captcha</html>")]
    [InlineData("""{"error": 1}""")]
    [InlineData("[[]]")]
    [InlineData("[]")]
    public void Read_AnAnswerOfAnotherShape_IsSaid(string answer)
    {
        TranslationException error = Assert.Throws<TranslationException>(() => GoogleWebTranslator.Read(answer));

        Assert.Contains("wasn't understood", error.Message, StringComparison.Ordinal);
    }

    private static HttpResponseMessage Ok(string body) =>
        new(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private sealed class AnsweringHandler(Func<HttpRequestMessage, HttpResponseMessage> answer) : HttpMessageHandler
    {
        public List<Uri> Asked { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Asked.Add(request.RequestUri!);

            return Task.FromResult(answer(request));
        }
    }
}
