using Microsoft.Maui.Controls.Shapes;

namespace Telona;

/// <summary>Tela de abertura: mostra a busca, o download e a instalação de uma versão nova.</summary>
public class LauncherView : Grid
{
    private const double BarWidth = 460, ChunkWidth = 120;
    private static readonly Color Accent = Color.FromArgb("#4CC2FF");

    private readonly Label _status = new()
        { FontSize = 22, TextColor = Color.FromArgb("#F1F1F1"), HorizontalTextAlignment = TextAlignment.Center };
    private readonly Label _detail = new()
        { FontSize = 16, TextColor = Color.FromArgb("#9AA4AD"), HorizontalTextAlignment = TextAlignment.Center, Text = " " };
    private readonly Border _fill = new()
    {
        StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 3 }, BackgroundColor = Accent,
        HeightRequest = 6, WidthRequest = ChunkWidth, HorizontalOptions = LayoutOptions.Start,
    };
    private readonly Button _skip = new()
    {
        Text = Lang.T("Agora não", "Not now"), FontSize = 16, Padding = new Thickness(28, 10), CornerRadius = 22,
        BackgroundColor = Color.FromArgb("#26FFFFFF"), TextColor = Color.FromArgb("#F1F1F1"),
        HorizontalOptions = LayoutOptions.Center, Opacity = 0, IsEnabled = false,
    };

    public event Action? SkipRequested;

    public LauncherView()
    {
        Background = new RadialGradientBrush(
            [new GradientStop(Color.FromArgb("#17303F"), 0), new GradientStop(Color.FromArgb("#0F0F0F"), 1)],
            new Point(0.5, 0.42), 0.75);

        var bar = new Border
        {
            StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 3 },
            BackgroundColor = Color.FromArgb("#22FFFFFF"), HeightRequest = 6, WidthRequest = BarWidth,
            HorizontalOptions = LayoutOptions.Center, Margin = new Thickness(0, 28, 0, 20), Content = _fill,
        };
        _skip.Clicked += (_, _) => SkipRequested?.Invoke();

        Add(new VerticalStackLayout
        {
            VerticalOptions = LayoutOptions.Center,
            HorizontalOptions = LayoutOptions.Center,
            Children =
            {
                new Image { Source = "logo.png", HeightRequest = 190, WidthRequest = 190 },
                new Label
                {
                    Text = "Telona", FontSize = 60, FontAttributes = FontAttributes.Bold, TextColor = Colors.White,
                    HorizontalTextAlignment = TextAlignment.Center, Margin = new Thickness(0, -16, 0, 0),
                },
                bar, _status, _detail,
                new ContentView { Content = _skip, Margin = new Thickness(0, 28, 0, 0) },
            },
        });
        Add(new Label
        {
            Text = Lang.T("versão", "version") + $" {Updater.Current}", FontSize = 14, TextColor = Color.FromArgb("#6B747C"),
            HorizontalOptions = LayoutOptions.End, VerticalOptions = LayoutOptions.End, Margin = 28,
        });

        Loaded += (_, _) => SetBusy(_status.Text ?? "");
        Unloaded += (_, _) => this.AbortAnimation("busy");
    }

    /// <summary>Etapa sem porcentagem: a barra fica em movimento.</summary>
    public void SetBusy(string status, string detail = " ")
    {
        SetText(status, detail);
        _fill.WidthRequest = ChunkWidth;
        this.AbortAnimation("busy");
        new Animation(x => _fill.TranslationX = x, -ChunkWidth, BarWidth, Easing.SinInOut)
            .Commit(this, "busy", length: 1300, repeat: () => true);
    }

    public void SetProgress(string status, long done, long total)
    {
        const double mb = 1024 * 1024;
        var fraction = Math.Clamp((double)done / total, 0, 1);
        SetProgress(status, fraction, $"{fraction:P0}  ·  {done / mb:F0} {Lang.T("de", "of")} {total / mb:F0} MB");
    }

    public void SetProgress(string status, double fraction, string detail)
    {
        SetText(status, detail);
        this.AbortAnimation("busy");
        _fill.TranslationX = 0;
        _fill.WidthRequest = Math.Max(6, BarWidth * fraction);
    }

    public void ShowSkip(bool visible)
    {
        _skip.IsEnabled = visible;
        _skip.Opacity = visible ? 1 : 0;
        if (visible) _skip.Focus();
    }

    private void SetText(string status, string detail)
    {
        _status.Text = status;
        _detail.Text = detail;
    }
}
