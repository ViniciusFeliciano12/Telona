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

    public string Title => Texts.Offline_Title;
    public string Text => Texts.Offline_Text;
    public string RetryText => IsRetrying ? Texts.Offline_Retrying : Texts.Offline_Retry;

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
