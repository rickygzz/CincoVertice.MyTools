using CincoVertice.MyTools.Ui.HotkeyEditor.Services;
using CincoVertice.MyTools.Ui.Keyboard.Interfaces;
using CincoVertice.MyTools.Ui.Win.Setup;
using CincoVertice.MyTools.Ui.Win.Shell.Actions;
using CincoVertice.MyTools.Ui.Win.Shell.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CincoVertice.MyTools.Ui.Win.Tests.Shell;

public class ActionsSetupTests
{
    [Fact]
    public void EveryAction_AndTheCatalogOfThem_CanBeMade_WithoutWaitingForItself()
    {
        // Arrange: the app's services, as Program.cs has them
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        services.AddMyToolsUiWinLayer();
        using ServiceProvider provider = services.BuildServiceProvider();
        List<string> names = [];

        // Act: on a thread of its own, since a service that needs itself, through others, never returns
        var thread = new Thread(() =>
        {
            names.AddRange(provider.GetServices<IAppAction>().Select(action => action.Name));
            _ = provider.GetRequiredService<AppActionCatalog>().GetActions();
            _ = provider.GetRequiredService<IKeyboardHotkeySource>().GetHotkeys();
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();

        // Assert
        Assert.True(thread.Join(TimeSpan.FromSeconds(20)), "Making the actions waits forever: a service needs itself");
        Assert.Contains("ShowKeyboard", names);
        Assert.Equal(names.Count, names.Distinct(StringComparer.OrdinalIgnoreCase).Count());

        // The hotkeys window's Configuration list names actions there are: a renamed one would go to Actions
        Assert.Empty(HotkeyCategories.ConfigurationActions.Except(names, StringComparer.OrdinalIgnoreCase));
    }
}
