namespace Telona;

/// <summary>Valores das opções de ligar e desligar, para o XAML.</summary>
public static class OnOff
{
    public static readonly object On = true, Off = false;
}

/// <summary>Uma opção que só se conhece com o app aberto, como um monitor.</summary>
public sealed record OptionItem(string Text, object Value);

/// <summary>Opções das configurações. As que têm valor são alternativas entre si; as outras só executam um comando.</summary>
public class OptionGroup : StackLayout
{
    public static readonly BindableProperty ValueProperty = BindableProperty.Create(nameof(Value), typeof(object), typeof(OptionGroup),
        defaultBindingMode: BindingMode.TwoWay, propertyChanged: (group, _, _) => ((OptionGroup)group).Refresh());

    public static readonly BindableProperty MoreOptionsProperty = BindableProperty.Create(nameof(MoreOptions), typeof(IReadOnlyList<OptionItem>), typeof(OptionGroup),
        propertyChanged: (group, _, now) => ((OptionGroup)group).ReplaceMore((IReadOnlyList<OptionItem>?)now ?? []));

    private readonly List<SettingOption> _more = [];
    private SettingOption? _button;

    /// <summary>O valor da opção marcada.</summary>
    public object? Value { get => GetValue(ValueProperty); set => SetValue(ValueProperty, value); }

    /// <summary>Opções acrescentadas às do XAML.</summary>
    public IReadOnlyList<OptionItem>? MoreOptions { get => (IReadOnlyList<OptionItem>?)GetValue(MoreOptionsProperty); set => SetValue(MoreOptionsProperty, value); }

    /// <summary>Muitas opções para mostrar lado a lado: só a marcada aparece, num botão que abre um menu. No XAML, vem antes das opções.</summary>
    public bool IsMenu
    {
        get => _button is not null;
        set
        {
            if (!value || IsMenu) return;
            _button = new SettingOption();
            _button.Tapped += () => MenuRequested?.Invoke();
            Children.Add(_button);
        }
    }

    /// <summary>Uma opção foi escolhida, pelo controle, pelo teclado ou pelo mouse.</summary>
    public event Action? Chosen;

    public event Action? MenuRequested;

    public List<SettingOption> Options => [.. Children.OfType<SettingOption>().Where(o => o != _button)];

    protected override void OnChildAdded(Element child)
    {
        base.OnChildAdded(child);
        if (child is not SettingOption option || option == _button) return;
        if (IsMenu) option.IsVisible = false;
        option.Tapped += () => Choose(option);
        option.PropertyChanged += (_, e) => { if (e.PropertyName is nameof(SettingOption.Text) or nameof(SettingOption.Value)) Refresh(); };
        Refresh();
    }

    /// <summary>Passa à opção ao lado, parando nas pontas. Num menu, não faz nada: a escolha seria às cegas.</summary>
    public void Move(int step)
    {
        if (IsMenu) return;
        var options = Options;
        var current = options.FindIndex(o => o.IsChecked);
        var next = current + step;
        if (current >= 0 && next >= 0 && next < options.Count) Choose(options[next]);
    }

    /// <summary>Abre o menu ou passa à próxima opção, voltando à primeira no fim. Se só houver uma, a executa.</summary>
    public void Activate()
    {
        if (IsMenu) { MenuRequested?.Invoke(); return; }
        var options = Options;
        Choose(options[(options.FindIndex(o => o.IsChecked) + 1) % options.Count]);
    }

    /// <summary>Passa a mostrar as mesmas opções de outro grupo, com a marcada em destaque; é como o menu se abre.</summary>
    public void ShowOptionsOf(OptionGroup other)
    {
        Children.Clear();
        Value = other.Value;
        foreach (var o in other.Options) Children.Add(new SettingOption { Text = o.Text, Value = o.Value, IsHighlighted = o.IsChecked });
        if (Options is [var first, ..] all && !all.Exists(o => o.IsHighlighted)) first.IsHighlighted = true;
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

    private void ReplaceMore(IReadOnlyList<OptionItem> items)
    {
        foreach (var old in _more) Children.Remove(old);
        _more.Clear();
        foreach (var item in items)
        {
            var option = new SettingOption { Text = item.Text, Value = item.Value };
            _more.Add(option);
            Children.Add(option);
        }
        Refresh();
    }

    private void Refresh()
    {
        foreach (var option in Options) option.IsChecked = option.Value is { } value && value.Equals(Value);
        if (_button is not null) _button.Text = Options.Find(o => o.IsChecked)?.Text + "  ▾";
    }
}
