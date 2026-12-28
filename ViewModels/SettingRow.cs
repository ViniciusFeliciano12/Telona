using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Telona;

/// <summary>Uma linha das configurações. Os textos são funções porque mudam com o idioma.</summary>
public partial class SettingRow : ObservableObject
{
    private readonly Func<string> _title, _detail;

    public SettingRow(Func<string> title, Func<string> detail, params SettingOption[] options)
    {
        _title = title;
        _detail = detail;
        Options = options;
        foreach (var option in options) option.Chosen += () => Changed?.Invoke(this);
    }

    /// <summary>Uma opção foi escolhida, pelo controle, pelo teclado ou pelo mouse.</summary>
    public event Action<SettingRow>? Changed;

    public string Title => _title();
    public string Detail => _detail();
    public IReadOnlyList<SettingOption> Options { get; }

    /// <summary>A linha em que o controle e o teclado estão.</summary>
    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    /// <summary>Passa à opção ao lado, parando nas pontas.</summary>
    public void Move(int step)
    {
        var current = Current;
        var next = current + step;
        if (current >= 0 && next >= 0 && next < Options.Count) Options[next].Choose();
    }

    /// <summary>Passa à próxima opção, voltando à primeira no fim. Se só houver uma, a executa.</summary>
    public void Activate() => Options[(Current + 1) % Options.Count].Choose();

    public void Refresh()
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Detail));
        foreach (var option in Options) option.Refresh();
    }

    // -1 numa linha que só tem uma ação.
    private int Current => Options.ToList().FindIndex(o => o.IsChecked);
}

/// <param name="isEnabled">Sem ele, a opção vale sempre. Uma desativada aparece apagada, e o texto da linha diz por quê.</param>
public partial class SettingOption(Func<string> label, Func<bool> isChecked, Action apply, Func<bool>? isEnabled = null) : ObservableObject
{
    public event Action? Chosen;

    public string Label => label();
    public bool IsChecked => isChecked();
    public bool IsEnabled => isEnabled?.Invoke() ?? true;

    [RelayCommand]
    public void Choose()
    {
        if (IsEnabled) apply();
        Chosen?.Invoke();
    }

    public void Refresh()
    {
        OnPropertyChanged(nameof(Label));
        OnPropertyChanged(nameof(IsChecked));
        OnPropertyChanged(nameof(IsEnabled));
    }
}
