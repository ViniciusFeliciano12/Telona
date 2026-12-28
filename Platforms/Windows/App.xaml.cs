namespace Telona.WinUI;

public partial class App : MauiWinUIApplication
{
    private static EventWaitHandle? _showSignal;
    private static Mutex? _running; // o instalador consulta este nome para pedir que o app seja fechado
    private static Mutex? _process; // existe até o processo terminar; ao atualizar, o instalador espera por isso

    /// <summary>Uma única instância: abrir de novo apenas traz a janela existente para frente, com o link, se houver.</summary>
    public static bool ClaimSingleInstance()
    {
        _showSignal = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\Telona.Show", out var isFirst);
        if (!isFirst)
        {
            Native.AllowSetForegroundWindow(-1); // quem recebeu o clique cede a vez à instância aberta
            _showSignal.Set();
            return false;
        }

        _process = new Mutex(false, @"Local\Telona.Process");
        SetBlocksInstaller(true);
        return true;
    }

    public App()
    {
        InitializeComponent();
        UnhandledException += (_, e) => Log.Error("Erro sem tratamento na interface", e.Exception);
        ThreadPool.RegisterWaitForSingleObject(_showSignal!, (_, _) =>
            Microsoft.Maui.Controls.Application.Current?.Dispatcher.Dispatch(() => Services.GetRequiredService<MainViewModel>().OnOpenedAgain()),
            null, Timeout.Infinite, executeOnlyOnce: false);
    }

    /// <summary>Desligado só na atualização, quando é o próprio app que abre o instalador.</summary>
    public static void SetBlocksInstaller(bool on)
    {
        if (on) _running ??= new Mutex(false, @"Local\Telona.Running");
        else { _running?.Dispose(); _running = null; }
    }

    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}
