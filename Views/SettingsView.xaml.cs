namespace Telona;

/// <summary>Tela de configurações, por cima da TV. As escolhas ficam no <see cref="SettingsViewModel"/>.</summary>
public partial class SettingsView : OverlayView
{
    private readonly VerticalStackLayout[] _pages;
    private List<SettingRow> _rows = []; // as da aba aberta
    private SettingsViewModel? _model;
    private OptionGroup? _menuOwner; // de qual linha é o menu aberto

    public SettingsView()
    {
        InitializeComponent();
        _pages = [DisplayRows, ControllerRows, SystemRows]; // na ordem das abas
        foreach (var row in _pages.SelectMany(p => p.Children).OfType<SettingRow>())
        {
            row.Options.Chosen += () => { Select(row); KeepFocus(); };
            row.Options.MenuRequested += () => { Select(row); OpenMenu(row.Options); };
        }
        Tabs.Chosen += () => { ShowTab(); KeepFocus(); };
        Menu.Chosen += ChooseFromMenu;
        ShowTab();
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
        if (propertyName != nameof(IsVisible) || _pages is null) return;
        MenuLayer.IsVisible = false;
        if (!IsVisible) return;
        Tabs.Value = Tabs.Options[0].Value;
        ShowTab();
    }

    private void ShowTab()
    {
        var index = Tabs.Options.FindIndex(o => o.IsChecked);
        for (var i = 0; i < _pages.Length; i++) _pages[i].IsVisible = i == index;
        _rows = [.. _pages[index].Children.OfType<SettingRow>()];
        Select(_rows[0]);
    }

    // Os botões do controle chegam como a tecla equivalente; RB chega como F7, que tem função na ajuda.
    private void OnKeyPressed(string key)
    {
        if (MenuLayer.IsVisible && key != "F2")
        {
            switch (key)
            {
                case "ArrowUp": Menu.MoveHighlight(-1); break;
                case "ArrowDown": Menu.MoveHighlight(1); break;
                case "Enter": Menu.ChooseHighlighted(); break;
                case "Escape": CloseMenu(); break;
            }
            return;
        }

        var index = _rows.FindIndex(r => r.IsSelected);
        switch (key)
        {
            case "PageUp": Tabs.Move(-1); break;
            case "PageDown" or "F7": Tabs.Move(1); break;
            case "ArrowUp": Select(_rows[Math.Max(index - 1, 0)]); break;
            case "ArrowDown": Select(_rows[Math.Min(index + 1, _rows.Count - 1)]); break;
            case "ArrowLeft": _rows[index].Options.Move(-1); break;
            case "ArrowRight": _rows[index].Options.Move(1); break;
            case "Enter": _rows[index].Options.Activate(); break;
            case "Escape" or "F2": _model?.Close(); break;
        }
    }

    private void Select(SettingRow row)
    {
        foreach (var r in _rows) r.IsSelected = r == row;
        if (row.Height > 0) _ = Scroller.ScrollToAsync(row, ScrollToPosition.MakeVisible, animated: false);
    }

    // Abaixo do botão ou, se não couber, acima. Um Picker tiraria o foco da página, e o controle deixaria de funcionar.
    private void OpenMenu(OptionGroup owner)
    {
        const double gap = 6;
        _menuOwner = owner;
        Menu.ShowOptionsOf(owner);
        MenuLayer.IsVisible = true;

        double right = owner.Width, top = 0;
        for (VisualElement? e = owner; e is not null && e != Panel; e = e.Parent as VisualElement)
        {
            right += e.X;
            top += e.Y - (e is ScrollView scroll ? scroll.ScrollY : 0);
        }
        var height = ((IView)MenuCard).Measure(double.PositiveInfinity, double.PositiveInfinity).Height - MenuCard.Margin.VerticalThickness;
        var y = top + owner.Height + gap;
        if (y + height > Panel.Height) y = Math.Max(0, top - gap - height);
        MenuCard.Margin = new Thickness(0, y, Panel.Width - right, 0);
    }

    private void ChooseFromMenu()
    {
        if (_menuOwner is not null) _menuOwner.Value = Menu.Value;
        CloseMenu();
    }

    private void CloseMenu()
    {
        MenuLayer.IsVisible = false;
        KeepFocus();
    }

    private void OnOutsideMenuTapped(object? sender, TappedEventArgs e) => CloseMenu();

    // Um clique pode ter tirado o foco da página.
    private void KeepFocus() => _model?.KeepFocusCommand.Execute(null);
}
