namespace Telona;

/// <summary>Uma linha das configurações: título, explicação e, à direita, as opções.</summary>
[ContentProperty(nameof(Options))]
public partial class SettingRow : Border
{
    public static readonly BindableProperty TitleProperty = BindableProperty.Create(nameof(Title), typeof(string), typeof(SettingRow), "");
    public static readonly BindableProperty DetailProperty = BindableProperty.Create(nameof(Detail), typeof(string), typeof(SettingRow), "");
    public static readonly BindableProperty IsSelectedProperty = BindableProperty.Create(nameof(IsSelected), typeof(bool), typeof(SettingRow), false);

    public SettingRow() => InitializeComponent();

    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string Detail { get => (string)GetValue(DetailProperty); set => SetValue(DetailProperty, value); }

    /// <summary>A linha em que o controle e o teclado estão.</summary>
    public bool IsSelected { get => (bool)GetValue(IsSelectedProperty); set => SetValue(IsSelectedProperty, value); }

    public OptionGroup Options { get => (OptionGroup)Host.Content; set => Host.Content = value; }
}
