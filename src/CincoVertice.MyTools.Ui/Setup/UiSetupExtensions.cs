using CincoVertice.MyTools.Ui.Calculator.Interfaces;
using CincoVertice.MyTools.Ui.Calculator.Presenters;
using CincoVertice.MyTools.Ui.Calculator.Services;
using CincoVertice.MyTools.Ui.Shell.Presenters;
using Microsoft.Extensions.DependencyInjection;

namespace CincoVertice.MyTools.Ui.Setup;

public static class UiSetupExtensions
{
    public static IServiceCollection AddMyToolsUiLayer(IServiceCollection services)
    {
        // The calculator's br:, en: and sp: lines: online only when one is entered
        services.AddSingleton<ITextTranslator>(_ =>
            new GoogleWebTranslator(new HttpClient { Timeout = TimeSpan.FromSeconds(10) }));
        services.AddSingleton<CalculatorPresenter>();
        services.AddSingleton<TrayPresenter>();

        return services;
    }
}
