using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Telona;

/// <summary>
/// Base das telas por cima da TV. A página continua com o foco, porque é ela que lê o controle (inject.js),
/// e repassa as teclas para <see cref="PressKey"/>, por meio do <see cref="MainViewModel"/>.
/// </summary>
public abstract partial class OverlayViewModel : ObservableObject
{
    protected OverlayViewModel(ITvPlayer player)
    {
        Player = player;
        OpenCommand = new RelayCommand(Open);
        CloseCommand = new RelayCommand(Close);
        KeepFocusCommand = new RelayCommand(player.FocusTv);
        AppSettings.Changed += Refresh; // os textos seguem o idioma
    }

    protected ITvPlayer Player { get; }

    [ObservableProperty]
    public partial bool IsOpen { get; private set; }

    // Escritos à mão, sem [RelayCommand]: o editor de XAML não encontra comandos gerados numa classe base.
    public IRelayCommand OpenCommand { get; }
    public IRelayCommand CloseCommand { get; }

    /// <summary>Um clique numa área sem função tira o foco da página; isto o devolve.</summary>
    public IRelayCommand KeepFocusCommand { get; }

    public virtual void Open()
    {
        Refresh();
        IsOpen = true;
        Player.FocusTv();
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        Player.FocusTv();
    }

    /// <summary>Tecla repassada pela página; os botões do controle chegam como a tecla equivalente.</summary>
    public abstract void PressKey(string key);

    protected virtual void Refresh() => OnPropertyChanged(string.Empty); // todas as propriedades
}
