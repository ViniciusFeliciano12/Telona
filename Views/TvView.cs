using System.Windows.Input;

namespace Telona;

/// <summary>Controle que mostra a interface de TV do YouTube. No Windows, quem o implementa é o <see cref="TvViewHandler"/>.</summary>
public class TvView : View
{
    public static readonly BindableProperty IsActiveProperty = BindableProperty.Create(nameof(IsActive), typeof(bool), typeof(TvView), false);
    public static readonly BindableProperty PlayerProperty = BindableProperty.Create(nameof(Player), typeof(TvPlayer), typeof(TvView),
        propertyChanged: (view, old, now) => ((TvView)view).OnPlayerChanged((TvPlayer?)old, (TvPlayer?)now));
    public static readonly BindableProperty PageLoadedCommandProperty = CommandProperty(nameof(PageLoadedCommand));
    public static readonly BindableProperty ExitCommandProperty = CommandProperty(nameof(ExitCommand));
    public static readonly BindableProperty FullscreenCommandProperty = CommandProperty(nameof(FullscreenCommand));
    public static readonly BindableProperty AllowPhoneCommandProperty = CommandProperty(nameof(AllowPhoneCommand));
    public static readonly BindableProperty CheckUpdateCommandProperty = CommandProperty(nameof(CheckUpdateCommand));

    private static BindableProperty CommandProperty(string name) => BindableProperty.Create(name, typeof(ICommand), typeof(TvView));

    /// <summary>Carrega o YouTube quando passa a true.</summary>
    public bool IsActive { get => (bool)GetValue(IsActiveProperty); set => SetValue(IsActiveProperty, value); }

    /// <summary>De onde vêm os pedidos do app à TV.</summary>
    public TvPlayer? Player { get => (TvPlayer?)GetValue(PlayerProperty); set => SetValue(PlayerProperty, value); }

    public ICommand? PageLoadedCommand { get => (ICommand?)GetValue(PageLoadedCommandProperty); set => SetValue(PageLoadedCommandProperty, value); }

    /// <summary>Sair, pelo YouTube ou pelo atalho do Telona.</summary>
    public ICommand? ExitCommand { get => (ICommand?)GetValue(ExitCommandProperty); set => SetValue(ExitCommandProperty, value); }
    public ICommand? FullscreenCommand { get => (ICommand?)GetValue(FullscreenCommandProperty); set => SetValue(FullscreenCommandProperty, value); }
    public ICommand? AllowPhoneCommand { get => (ICommand?)GetValue(AllowPhoneCommandProperty); set => SetValue(AllowPhoneCommandProperty, value); }
    public ICommand? CheckUpdateCommand { get => (ICommand?)GetValue(CheckUpdateCommandProperty); set => SetValue(CheckUpdateCommandProperty, value); }

    private void OnPlayerChanged(TvPlayer? old, TvPlayer? now)
    {
        if (old is not null) old.CommandRequested -= InvokeHandler;
        if (now is not null) now.CommandRequested += InvokeHandler;
    }

    private void InvokeHandler(string command, object? argument) => Handler?.Invoke(command, argument);
}
