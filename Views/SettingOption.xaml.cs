using System.Windows.Input;

namespace Telona;

/// <summary>Uma opção de um <see cref="OptionGroup"/>: escolhe <see cref="Value"/>, executa <see cref="Command"/> ou os dois.</summary>
public partial class SettingOption : Border
{
    public static readonly BindableProperty TextProperty = BindableProperty.Create(nameof(Text), typeof(string), typeof(SettingOption), "");
    public static readonly BindableProperty ValueProperty = BindableProperty.Create(nameof(Value), typeof(object), typeof(SettingOption));
    public static readonly BindableProperty CommandProperty = BindableProperty.Create(nameof(Command), typeof(ICommand), typeof(SettingOption));
    public static readonly BindableProperty IsCheckedProperty = BindableProperty.Create(nameof(IsChecked), typeof(bool), typeof(SettingOption), false);
    public static readonly BindableProperty IsHighlightedProperty = BindableProperty.Create(nameof(IsHighlighted), typeof(bool), typeof(SettingOption), false);

    public SettingOption() => InitializeComponent();

    public event Action? Tapped;

    public string Text { get => (string)GetValue(TextProperty); set => SetValue(TextProperty, value); }
    public object? Value { get => GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public ICommand? Command { get => (ICommand?)GetValue(CommandProperty); set => SetValue(CommandProperty, value); }

    /// <summary>É a escolha em vigor.</summary>
    public bool IsChecked { get => (bool)GetValue(IsCheckedProperty); set => SetValue(IsCheckedProperty, value); }

    /// <summary>Num menu, a opção em que o controle e o teclado estão.</summary>
    public bool IsHighlighted { get => (bool)GetValue(IsHighlightedProperty); set => SetValue(IsHighlightedProperty, value); }

    private void OnTapped(object? sender, TappedEventArgs e) => Tapped?.Invoke();
}
