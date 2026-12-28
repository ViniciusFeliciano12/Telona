namespace Telona;

/// <summary>
/// Conduz a atualização e mostra o andamento na tela de abertura; procurar, baixar e instalar são do <see cref="Updater"/>.
/// Os métodos devolvem true quando o instalador assumiu e o app precisa fechar.
/// </summary>
public sealed class UpdateFlow(Updater updater, LauncherViewModel launcher, ITvPlayer player)
{
    /// <summary>Busca feita ao abrir. Qualquer falha só deixa a atualização para depois.</summary>
    public async Task<bool> RunAtStartupAsync()
    {
        // --atualizado: aberto pelo instalador. Não procurar de novo evita um ciclo se algo der errado.
        if (!Updater.IsInstalled || Environment.GetCommandLineArgs().Contains("--atualizado")) return false;
        if (!Updater.AutoCheck) { updater.DeleteDownloads(); return false; }
        try
        {
            launcher.ShowBusy(Texts.Update_Checking);
            return await updater.CheckAsync(CancellationToken.None) is { } release && await InstallAsync(release);
        }
        catch (Exception ex)
        {
            // Sem internet, GitHub fora do ar...: abrir a versão atual.
            Log.Error("Busca por atualização ao abrir", ex);
            return false;
        }
    }

    /// <summary>Busca pedida nas configurações, com a TV aberta. Vale mesmo com a busca automática desligada.</summary>
    public async Task<bool> RunNowAsync()
    {
        if (!Updater.IsInstalled || launcher.IsOpen) return false;
        try
        {
            player.ShowToast(Texts.Update_Checking);
            if (await updater.CheckAsync(CancellationToken.None) is not { } release)
            {
                player.ShowToast(Lang.Format(Texts.Update_NoneAvailable, Updater.Current));
                return false;
            }

            player.Pause();
            launcher.IsOpen = true;
            if (await InstallAsync(release)) return true;
            launcher.IsOpen = false;
            player.FocusTv();
            player.ShowToast(Lang.Format(Texts.Update_NotInstalled, Updater.Current));
        }
        catch (Exception ex)
        {
            Log.Error("Atualização pedida nas configurações", ex);
            player.ShowToast(Texts.Update_Failed);
        }
        return false;
    }

    private async Task<bool> InstallAsync(Release release)
    {
        try
        {
            var installer = await DownloadAsync(release);

            var status = Lang.Format(Texts.Update_Installing, release.Version);
            var reopens = Texts.Update_Reopens;
            launcher.ShowBusy(status, Updater.IsPerUserInstall ? reopens
                : Texts.Update_AskPermission + " " + reopens);
            WinUI.App.SetBlocksInstaller(false);
            if (await updater.InstallAsync(installer, release,
                    percent => launcher.ShowProgress(status, percent / 100.0, $"{percent}%  ·  {reopens}"))) return true;
        }
        catch (Exception ex)
        {
            // Download interrompido, "Agora não"...: seguir na versão atual.
            Log.Error("Atualização interrompida", ex);
        }
        WinUI.App.SetBlocksInstaller(true);
        return false;
    }

    private async Task<string> DownloadAsync(Release release)
    {
        var status = Lang.Format(Texts.Update_Downloading, release.Version);
        launcher.ShowDownload(status, 0, release.Size);
        var skip = launcher.AllowSkip();
        try
        {
            // Um aviso atrasado não pode voltar a barra depois de o download terminar ou ser cancelado.
            var progress = new Progress<long>(done => { if (launcher.CanSkip && !skip.IsCancellationRequested) launcher.ShowDownload(status, done, release.Size); });
            return await updater.DownloadAsync(release, progress, skip);
        }
        finally { launcher.DisallowSkip(); }
    }
}
