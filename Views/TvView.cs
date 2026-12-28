using System.Windows.Input;

namespace Telona;

/// <summary>Controle que mostra a interface de TV do YouTube. No Windows, quem o implementa é o <see cref="TvViewHandler"/>.</summary>
public class TvView : View
{
    public static readonly BindableProperty IsActiveProperty = BindableProperty.Create(nameof(IsActive), typeof(bool), typeof(TvView), false);
    public static readonly BindableProperty PlayerProperty = BindableProperty.Create(nameof(Player), typeof(TvPlayer), typeof(TvView),
        propertyChanged: (view, old, now) => ((TvView)view).OnPlayerChanged((TvPlayer?)old, (TvPlayer?)now));
    public static readonly BindableProperty PageLoadedCommandProperty = CommandProperty(nameof(PageLoadedCommand));
    public static readonly BindableProperty LoadFailedCommandProperty = CommandProperty(nameof(LoadFailedCommand));
    public static readonly BindableProperty ExitCommandProperty = CommandProperty(nameof(ExitCommand));
    public static readonly BindableProperty FullscreenCommandProperty = CommandProperty(nameof(FullscreenCommand));
    public static readonly BindableProperty OpenHelpCommandProperty = CommandProperty(nameof(OpenHelpCommand));

    public static readonly BindableProperty OpenSettingsCommandProperty = CommandProperty(nameof(OpenSettingsCommand));
    public static readonly BindableProperty OverlayKeyCommandProperty = CommandProperty(nameof(OverlayKeyCommand));
    public static readonly BindableProperty VideoEndedCommandProperty = CommandProperty(nameof(VideoEndedCommand));

    private static BindableProperty CommandProperty(string name) => BindableProperty.Create(name, typeof(ICommand), typeof(TvView));

    /// <summary>Carrega o YouTube quando passa a true.</summary>
    public bool IsActive { get => (bool)GetValue(IsActiveProperty); set => SetValue(IsActiveProperty, value); }

    /// <summary>De onde vêm os pedidos do app à TV.</summary>
    public TvPlayer? Player { get => (TvPlayer?)GetValue(PlayerProperty); set => SetValue(PlayerProperty, value); }

    public ICommand? PageLoadedCommand { get => (ICommand?)GetValue(PageLoadedCommandProperty); set => SetValue(PageLoadedCommandProperty, value); }

    /// <summary>O YouTube não abriu, por falta de internet, por exemplo.</summary>
    public ICommand? LoadFailedCommand { get => (ICommand?)GetValue(LoadFailedCommandProperty); set => SetValue(LoadFailedCommandProperty, value); }

    /// <summary>Sair, pelo YouTube ou pelo atalho do Telona.</summary>
    public ICommand? ExitCommand { get => (ICommand?)GetValue(ExitCommandProperty); set => SetValue(ExitCommandProperty, value); }
    public ICommand? FullscreenCommand { get => (ICommand?)GetValue(FullscreenCommandProperty); set => SetValue(FullscreenCommandProperty, value); }
    public ICommand? OpenHelpCommand { get => (ICommand?)GetValue(OpenHelpCommandProperty); set => SetValue(OpenHelpCommandProperty, value); }

    public ICommand? OpenSettingsCommand { get => (ICommand?)GetValue(OpenSettingsCommandProperty); set => SetValue(OpenSettingsCommandProperty, value); }

    /// <summary>Tecla apertada com uma tela do app por cima; o argumento é o nome dela.</summary>
    public ICommand? OverlayKeyCommand { get => (ICommand?)GetValue(OverlayKeyCommandProperty); set => SetValue(OverlayKeyCommandProperty, value); }

    /// <summary>A página pausou no fim do vídeo, como pedido por <see cref="ITvPlayer.SetStopAtEnd"/>.</summary>
    public ICommand? VideoEndedCommand { get => (ICommand?)GetValue(VideoEndedCommandProperty); set => SetValue(VideoEndedCommandProperty, value); }

    private void OnPlayerChanged(TvPlayer? old, TvPlayer? now)
    {
        if (old is not null) old.CommandRequested -= InvokeHandler;
        if (now is not null) now.CommandRequested += InvokeHandler;
    }

    private void InvokeHandler(string command, object? argument) => Handler?.Invoke(command, argument);
}
