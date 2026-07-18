using IPMAN.POS.UI.Utilities;
using Microsoft.Extensions.DependencyInjection;
using System.Windows;


namespace IPMAN.POS.UI.Utilities;

public static class ScopedWindow
{
    public static TWindow Create<TWindow>(
        IServiceProvider serviceProvider)
        where TWindow : Window
    {
        IServiceScope scope =
            serviceProvider.CreateScope();

        TWindow window =
            scope.ServiceProvider
                .GetRequiredService<TWindow>();

        window.Closed += (_, _) =>
        {
            scope.Dispose();
        };

        return window;
    }
}