namespace Telona;

/// <summary>Tela de configurações: cada linha é um <see cref="SettingRow"/>.</summary>
public partial class SettingsViewModel : OverlayViewModel
{
    public SettingsViewModel(ITvPlayer player) : base(player)
    {
        // Só a cópia feita pelo instalador se atualiza e se oferece para abrir links.
        var rows = new List<SettingRow>
        {
            new(() => Lang.T("Atualizações automáticas", "Automatic updates"),
                () => Updater.IsInstalled ? Lang.T("Procurar uma versão nova ao abrir o Telona", "Check for a new version when Telona opens")
                    : Lang.T("Vale para o Telona instalado; esta cópia de desenvolvimento não se atualiza", "For the installed Telona; this development copy does not update itself"),
                new SettingOption(() => Lang.T("Ativadas", "On"), () => Updater.AutoCheck, () => Updater.AutoCheck = true),
                new SettingOption(() => Lang.T("Desativadas", "Off"), () => !Updater.AutoCheck, () => Updater.AutoCheck = false)),
            new(() => Lang.T("Atualizar agora", "Update now"),
                () => Updater.IsInstalled ? Lang.T("Se houver uma versão nova, ela é instalada na hora", "If there is a new version, it is installed right away")
                    : Lang.T("Disponível só no Telona instalado", "Only available in the installed Telona"),
                new SettingOption(() => Lang.T("Buscar atualização", "Check for updates"), () => false, RequestUpdateCheck, () => Updater.IsInstalled)),
            // A escolha é feita no Windows; por isso há um botão, e não ligado/desligado.
            new(() => Browser.IsDefault ? Lang.T("Links do YouTube (experimental): ativado", "YouTube links (experimental): on")
                    : Lang.T("Links do YouTube (experimental): desativado", "YouTube links (experimental): off"),
                LinksDetail,
                new SettingOption(() => Browser.IsDefault ? Lang.T("Restaurar navegador padrão", "Restore default browser")
                        : Lang.T("Ativar no Windows", "Turn on in Windows"),
                    () => false, ChangeLinks, CanChangeLinks)),
        };
        rows.Add(new(() => Lang.T("Notificações na tela cheia", "Notifications in full screen"),
            () => Lang.T("Silenciadas: o Windows ativa o Não perturbe enquanto o Telona está em tela cheia",
                "Muted: Windows turns on Do not disturb while Telona is in full screen"),
            new SettingOption(() => Lang.T("Permitidas", "Allowed"), () => AppSettings.NotificationsInFullscreen, () => AppSettings.NotificationsInFullscreen = true),
            new SettingOption(() => Lang.T("Silenciadas", "Muted"), () => !AppSettings.NotificationsInFullscreen, () => AppSettings.NotificationsInFullscreen = false)));
        rows.Add(new(() => Lang.T("Tema", "Theme"),
            () => Lang.T("Vale para as telas do Telona; o YouTube na TV é sempre escuro", "For Telona's own screens; YouTube on TV is always dark"),
            ThemeOption(ThemeChoice.Dark, "Noturno", "Dark"),
            ThemeOption(ThemeChoice.Light, "Claro", "Light"),
            ThemeOption(ThemeChoice.System, "Igual ao Windows", "Same as Windows")));
        rows.Add(new(() => Lang.T("Idioma", "Language"),
            () => Lang.T("Vale para as telas do Telona, não para o YouTube", "For Telona's own screens, not YouTube"),
            LanguageOption(LanguageChoice.System, "Igual ao Windows", "Same as Windows"),
            LanguageOption(LanguageChoice.Portuguese, "Português", "Português"),
            LanguageOption(LanguageChoice.English, "English", "English")));

        Rows = rows;
        foreach (var row in Rows) row.Changed += OnRowChanged;
    }

    public event Action? UpdateCheckRequested;

    public IReadOnlyList<SettingRow> Rows { get; }

    public string Title => Lang.T("Configurações", "Settings");
    public string VersionText => Lang.T("Versão", "Version") + $" {Updater.Current}";
    public string HintText => Lang.T("Setas: escolher  ·  A / Enter: mudar", "Arrows: choose  ·  A / Enter: change");
    public string CloseText => Lang.T("Fechar (B / Esc)", "Close (B / Esc)");

    public override void Open()
    {
        Browser.RememberDefault();
        Select(Rows[0]);
        base.Open();
    }

    /// <summary>Ao voltar ao app: a escolha dos links pode ter mudado nas Configurações do Windows.</summary>
    public void RefreshIfOpen()
    {
        if (!IsOpen) return;
        Browser.RememberDefault();
        Refresh();
        Player.FocusTv();
    }

    public override void PressKey(string key)
    {
        var index = Rows.ToList().FindIndex(r => r.IsSelected);
        switch (key)
        {
            case "ArrowUp": Select(Rows[Math.Max(index - 1, 0)]); break;
            case "ArrowDown": Select(Rows[Math.Min(index + 1, Rows.Count - 1)]); break;
            case "ArrowLeft": Rows[index].Move(-1); break;
            case "ArrowRight": Rows[index].Move(1); break;
            case "Enter": Rows[index].Activate(); break;
            case "Escape" or "F2": Close(); break;
        }
    }

    private static SettingOption ThemeOption(ThemeChoice choice, string pt, string en) =>
        new(() => Lang.T(pt, en), () => AppSettings.Theme == choice, () => AppSettings.Theme = choice);

    private static SettingOption LanguageOption(LanguageChoice choice, string pt, string en) =>
        new(() => Lang.T(pt, en), () => AppSettings.Language == choice, () => AppSettings.Language = choice);

    private static bool CanChangeLinks() => Browser.CanBeDefault || Browser.IsDefault;

    private static string LinksDetail()
    {
        if (!CanChangeLinks()) return Lang.T("Disponível só no Telona instalado", "Only available in the installed Telona");
        var browser = Browser.FallbackName;
        return Browser.IsDefault
            ? Lang.T($"O Windows entrega todos os links ao Telona, que repassa ao {browser} os que não são de vídeos do YouTube",
                $"Windows sends all links to Telona, which passes those that are not YouTube videos on to {browser}")
            : Lang.T($"Opcional. O Telona vira o app padrão de todos os links e repassa ao {browser} os que não são de vídeos do YouTube",
                $"Optional. Telona becomes the default app for all links and passes those that are not YouTube videos on to {browser}");
    }

    private static void ChangeLinks()
    {
        if (Browser.IsDefault) Browser.OpenRestoreSettings();
        else Browser.OpenDefaultAppSettings();
    }

    // Fecha antes: o andamento aparece na TV, por trás desta tela.
    private void RequestUpdateCheck()
    {
        Close();
        UpdateCheckRequested?.Invoke();
    }

    private void OnRowChanged(SettingRow row)
    {
        Select(row);
        row.Refresh();
        Player.FocusTv(); // um clique pode ter tirado o foco da página
    }

    private void Select(SettingRow row)
    {
        foreach (var r in Rows) r.IsSelected = r == row;
    }

    protected override void Refresh()
    {
        foreach (var row in Rows) row.Refresh();
        base.Refresh();
    }
}
