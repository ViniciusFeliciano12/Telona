using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Telona;

/// <summary>O que a tela de abertura mostra: a busca, o download e a instalação de uma versão nova.</summary>
public partial class LauncherViewModel : ObservableObject
{
    private CancellationTokenSource? _skip;

    public LauncherViewModel() => AppSettings.Changed += () =>
    {
        OnPropertyChanged(nameof(SkipText));
        OnPropertyChanged(nameof(VersionText));
    };

    /// <summary>A tela de abertura está cobrindo a TV.</summary>
    [ObservableProperty]
    public partial bool IsOpen { get; set; } = true;

    [ObservableProperty]
    public partial string Status { get; private set; } = "";

    [ObservableProperty]
    public partial string Detail { get; private set; } = " "; // o espaço reserva a linha

    /// <summary>Etapa sem porcentagem: a barra fica em movimento.</summary>
    [ObservableProperty]
    public partial bool IsBusy { get; private set; } = true;

    /// <summary>De 0 a 1; só vale com <see cref="IsBusy"/> desligado.</summary>
    [ObservableProperty]
    public partial double Progress { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SkipCommand))]
    public partial bool CanSkip { get; private set; }

    public string SkipText => Lang.T("Agora não", "Not now");
    public string VersionText => Lang.T("versão", "version") + $" {Updater.Current}";

    [RelayCommand(CanExecute = nameof(CanSkip))]
    private void Skip() => _skip?.Cancel();

    /// <summary>Mostra o botão "Agora não", que cancela o token devolvido.</summary>
    public CancellationToken AllowSkip()
    {
        _skip = new CancellationTokenSource();
        CanSkip = true;
        return _skip.Token;
    }

    public void DisallowSkip() => CanSkip = false;

    public void ShowBusy(string status, string detail = " ")
    {
        Status = status;
        Detail = detail;
        IsBusy = true;
    }

    public void ShowProgress(string status, double fraction, string detail)
    {
        Status = status;
        Detail = detail;
        Progress = fraction;
        IsBusy = false;
    }

    public void ShowDownload(string status, long done, long total)
    {
        const double mb = 1024 * 1024;
        var fraction = Math.Clamp((double)done / total, 0, 1);
        ShowProgress(status, fraction, $"{fraction:P0}  ·  {done / mb:F0} {Lang.T("de", "of")} {total / mb:F0} MB");
    }
}
