using System.Runtime.CompilerServices;
using Microsoft.UI.Dispatching;

namespace Telona.WinUI;

/// <summary>Entrada do app. Links são resolvidos aqui, antes de carregar qualquer parte da interface.</summary>
internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        // Usado pelo instalador quando a opção do celular é marcada.
        if (args.Contains("--liberar-celular")) { Firewall.AllowAsync().GetAwaiter().GetResult(); return; }

        // telona: vem de páginas da web. Só abre vídeos; nunca repassa um endereço ao navegador.
        if (args.Select(Links.FromOwnScheme).FirstOrDefault(u => u is not null) is { } own)
        {
            if (Links.ToTvQuery(own) is not { } video) return;
            Links.SavePending(video);
            Run();
            return;
        }

        var url = args.FirstOrDefault(Links.IsWebUrl);
        if (url is not null)
        {
            // Como app padrão de links, o Telona recebe todos: os que não são de vídeo seguem para o navegador.
            if (Links.ToTvQuery(url) is not { } query) { Browser.Open(url); return; }
            Links.SavePending(query);
        }
        Run();
    }

    // Separado do Main para que repassar um link não carregue o WinUI nem o MAUI.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Run()
    {
        if (!App.ClaimSingleInstance()) return;
        Log.Start();
        Lang.Apply();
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
