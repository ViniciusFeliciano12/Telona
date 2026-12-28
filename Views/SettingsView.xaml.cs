namespace Telona;

/// <summary>Tela de configurações, por cima da TV. As escolhas ficam no <see cref="SettingsViewModel"/>.</summary>
public partial class SettingsView : OverlayView
{
    private readonly List<SettingRow> _rows;
    private SettingsViewModel? _model;

    public SettingsView()
    {
        InitializeComponent();
        _rows = [.. RowList.Children.OfType<SettingRow>()];
        foreach (var row in _rows) row.Options.Chosen += () => { Select(row); KeepFocus(); };
        LanguageButton.Tapped += OpenLanguageMenu;
        LanguageOptions.Chosen += CloseLanguageMenu;
    }

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        if (_model is not null) _model.KeyPressed -= OnKeyPressed;
        _model = BindingContext as SettingsViewModel;
        if (_model is not null) _model.KeyPressed += OnKeyPressed;
    }

    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
        if (propertyName != nameof(IsVisible) || _rows is null) return;
        LanguageMenu.IsVisible = false;
        if (IsVisible) Select(_rows[0]);
    }

    // Os botões do controle chegam como a tecla equivalente.
    private void OnKeyPressed(string key)
    {
        if (LanguageMenu.IsVisible && key != "F2")
        {
            switch (key)
            {
                case "ArrowUp": LanguageOptions.MoveHighlight(-1); break;
                case "ArrowDown": LanguageOptions.MoveHighlight(1); break;
                case "Enter": LanguageOptions.ChooseHighlighted(); break;
                case "Escape": CloseLanguageMenu(); break;
            }
            return;
        }

        var index = _rows.FindIndex(r => r.IsSelected);
        switch (key)
        {
            case "ArrowUp": Select(_rows[Math.Max(index - 1, 0)]); break;
            case "ArrowDown": Select(_rows[Math.Min(index + 1, _rows.Count - 1)]); break;
            case "ArrowLeft": _rows[index].Options.Move(-1); break;
            case "ArrowRight": _rows[index].Options.Move(1); break;
            case "Enter" when _rows[index] == LanguageRow: OpenLanguageMenu(); break;
            case "Enter": _rows[index].Options.Activate(); break;
            case "Escape" or "F2": _model?.Close(); break;
        }
    }

    private void Select(SettingRow row)
    {
        foreach (var r in _rows) r.IsSelected = r == row;
    }

    // Logo acima do botão. Um Picker tiraria o foco da página, e o controle deixaria de funcionar.
    private void OpenLanguageMenu()
    {
        double right = LanguageButton.Width, top = 0;
        for (VisualElement? e = LanguageButton; e is not null && e != Panel; e = e.Parent as VisualElement) { right += e.X; top += e.Y; }
        LanguageMenuCard.Margin = new Thickness(0, 0, Panel.Width - right, Panel.Height - top + 6);
        LanguageOptions.HighlightChecked();
        LanguageMenu.IsVisible = true;
    }

    private void CloseLanguageMenu()
    {
        LanguageMenu.IsVisible = false;
        KeepFocus();
    }

    private void OnOutsideMenuTapped(object? sender, TappedEventArgs e) => CloseLanguageMenu();

    // Um clique pode ter tirado o foco da página.
    private void KeepFocus() => _model?.KeepFocusCommand.Execute(null);
}
