using Microsoft.UI.Dispatching;

namespace Telona.WinUI;

/// <summary>Entrada do app. Links são resolvidos aqui, antes de carregar qualquer parte da interface.</summary>
internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        var url = args.FirstOrDefault(Links.IsWebUrl);
        if (url is not null)
        {
            // Como app padrão de links, o Telona recebe todos: os que não são de vídeo seguem para o navegador.
            if (Links.ToTvQuery(url) is not { } query) { Browser.Open(url); return; }
            Links.SavePending(query);
        }
        if (!App.ClaimSingleInstance()) return;
        Browser.RememberDefault();

        WinRT.ComWrappersSupport.InitializeComWrappers();
        Microsoft.UI.Xaml.Application.Start(_ =>
        {
            SynchronizationContext.SetSynchronizationContext(
                new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread()));
            new App();
        });
    }
}
