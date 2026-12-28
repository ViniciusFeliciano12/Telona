using System.ComponentModel;

namespace Telona;

/// <summary>Tela de abertura. Aqui ficam só a animação da barra e o foco; o conteúdo vem do <see cref="LauncherViewModel"/>.</summary>
public partial class LauncherView : Grid
{
    private const string BusyAnimation = "busy";
    private const double ChunkWidth = 120;

    private LauncherViewModel? _model;

    public LauncherView()
    {
        InitializeComponent();
        Loaded += (_, _) => UpdateBar();
        Unloaded += (_, _) => this.AbortAnimation(BusyAnimation);
    }

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        if (_model is not null) _model.PropertyChanged -= OnModelChanged;
        _model = BindingContext as LauncherViewModel;
        if (_model is not null) _model.PropertyChanged += OnModelChanged;
    }

    private void OnModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(LauncherViewModel.IsOpen):
                _ = ShowOrHideAsync(_model!);
                break;
            case nameof(LauncherViewModel.IsBusy) or nameof(LauncherViewModel.Progress):
                UpdateBar();
                break;
            case nameof(LauncherViewModel.CanSkip) when _model!.CanSkip:
                Dispatcher.Dispatch(() => SkipButton.Focus()); // depois de o comando habilitar o botão
                break;
        }
    }

    /// <summary>Aparece de uma vez e some aos poucos.</summary>
    private async Task ShowOrHideAsync(LauncherViewModel model)
    {
        this.CancelAnimations();
        if (!model.IsOpen) await this.FadeToAsync(0, 250);
        // Pode ter sido reaberta enquanto sumia.
        IsVisible = model.IsOpen;
        if (model.IsOpen) Opacity = 1;
        UpdateBar();
    }

    private void UpdateBar()
    {
        if (_model is not { } model) return;
        if (model is { IsOpen: true, IsBusy: true })
        {
            if (this.AnimationIsRunning(BusyAnimation)) return;
            Fill.WidthRequest = ChunkWidth;
            new Animation(x => Fill.TranslationX = x, -ChunkWidth, Track.WidthRequest, Easing.SinInOut)
                .Commit(this, BusyAnimation, length: 1300, repeat: () => true);
            return;
        }
        this.AbortAnimation(BusyAnimation);
        Fill.TranslationX = 0;
        Fill.WidthRequest = Math.Max(6, Track.WidthRequest * model.Progress);
    }
}
