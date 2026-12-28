using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Telona;

/// <summary>Aviso de que o YouTube não abriu. Fica aberto até uma tentativa dar certo.</summary>
public partial class OfflineViewModel(ITvPlayer player) : OverlayViewModel(player)
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RetryText))]
    [NotifyCanExecuteChangedFor(nameof(RetryCommand))]
    private partial bool IsRetrying { get; set; }

    public string Title => Lang.T("Não foi possível abrir o YouTube", "YouTube could not be opened");
    public string Text => Lang.T("Verifique a internet e tente de novo.", "Check your internet connection and try again.");
    public string RetryText => IsRetrying ? Lang.T("Tentando…", "Trying…") : Lang.T("Tentar de novo (A / Enter)", "Try again (A / Enter)");

    /// <summary>Chamado a cada falha, inclusive a de uma nova tentativa.</summary>
    public override void Open()
    {
        IsRetrying = false;
        base.Open();
    }

    public override void PressKey(string key)
    {
        if (key == "Enter" && RetryCommand.CanExecute(null)) RetryCommand.Execute(null);
    }

    private bool CanRetry => !IsRetrying;

    [RelayCommand(CanExecute = nameof(CanRetry))]
    private void Retry()
    {
        IsRetrying = true;
        Player.GoToTv();
        Player.FocusTv();
    }
}
