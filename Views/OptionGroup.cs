namespace Telona;

/// <summary>Valores das opções de ligar e desligar, para o XAML.</summary>
public static class OnOff
{
    public static readonly object On = true, Off = false;
}

/// <summary>Opções das configurações. As que têm valor são alternativas entre si; as outras só executam um comando.</summary>
public sealed class OptionGroup : StackLayout
{
    public static readonly BindableProperty ValueProperty = BindableProperty.Create(nameof(Value), typeof(object), typeof(OptionGroup),
        defaultBindingMode: BindingMode.TwoWay, propertyChanged: (group, _, _) => ((OptionGroup)group).Refresh());

    public static readonly BindableProperty CheckedTextProperty = BindableProperty.Create(nameof(CheckedText), typeof(string), typeof(OptionGroup), "");

    /// <summary>O valor da opção marcada.</summary>
    public object? Value { get => GetValue(ValueProperty); set => SetValue(ValueProperty, value); }

    /// <summary>O texto da opção marcada, para mostrar o grupo recolhido.</summary>
    public string CheckedText { get => (string)GetValue(CheckedTextProperty); private set => SetValue(CheckedTextProperty, value); }

    /// <summary>Uma opção foi escolhida, pelo controle, pelo teclado ou pelo mouse.</summary>
    public event Action? Chosen;

    private List<SettingOption> Options => [.. Children.OfType<SettingOption>()];

    protected override void OnChildAdded(Element child)
    {
        base.OnChildAdded(child);
        if (child is not SettingOption option) return;
        option.Tapped += () => Choose(option);
        option.PropertyChanged += (_, e) => { if (e.PropertyName is nameof(SettingOption.Text) or nameof(SettingOption.Value)) Refresh(); };
        Refresh();
    }

    /// <summary>Passa à opção ao lado, parando nas pontas.</summary>
    public void Move(int step)
    {
        var options = Options;
        var current = options.FindIndex(o => o.IsChecked);
        var next = current + step;
        if (current >= 0 && next >= 0 && next < options.Count) Choose(options[next]);
    }

    /// <summary>Passa à próxima opção, voltando à primeira no fim. Se só houver uma, a executa.</summary>
    public void Activate()
    {
        var options = Options;
        Choose(options[(options.FindIndex(o => o.IsChecked) + 1) % options.Count]);
    }

    /// <summary>Num menu, destaca a opção marcada; a escolha só vale com <see cref="ChooseHighlighted"/>.</summary>
    public void HighlightChecked()
    {
        foreach (var option in Options) option.IsHighlighted = option.IsChecked;
    }

    public void MoveHighlight(int step)
    {
        var options = Options;
        var next = Math.Clamp(options.FindIndex(o => o.IsHighlighted) + step, 0, options.Count - 1);
        for (var i = 0; i < options.Count; i++) options[i].IsHighlighted = i == next;
    }

    public void ChooseHighlighted()
    {
        if (Options.Find(o => o.IsHighlighted) is { } option) Choose(option);
    }

    private void Choose(SettingOption option)
    {
        if (!option.IsEnabled) return;
        if (option.Value is { } value) Value = value;
        option.Command?.Execute(null);
        Chosen?.Invoke();
    }

    private void Refresh()
    {
        foreach (var option in Options) option.IsChecked = option.Value is { } value && value.Equals(Value);
        CheckedText = Options.Find(o => o.IsChecked)?.Text ?? "";
    }
}
