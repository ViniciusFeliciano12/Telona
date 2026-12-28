using System.Diagnostics;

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
            launcher.ShowBusy(Lang.T("Procurando atualizações…", "Checking for updates…"));
            return await updater.CheckAsync(CancellationToken.None) is { } release && await InstallAsync(release);
        }
        catch (Exception ex)
        {
            // Sem internet, GitHub fora do ar...: abrir a versão atual.
            Debug.WriteLine(ex);
            return false;
        }
    }

    /// <summary>Busca pedida nas configurações, com a TV aberta. Vale mesmo com a busca automática desligada.</summary>
    public async Task<bool> RunNowAsync()
    {
        if (!Updater.IsInstalled || launcher.IsOpen) return false;
        try
        {
            player.ShowToast(Lang.T("Procurando atualizações…", "Checking for updates…"));
            if (await updater.CheckAsync(CancellationToken.None) is not { } release)
            {
                player.ShowToast(Lang.T("Nenhuma atualização disponível. Versão atual:", "No updates available. Current version:") + $" {Updater.Current}");
                return false;
            }

            player.Pause();
            launcher.IsOpen = true;
            if (await InstallAsync(release)) return true;
            launcher.IsOpen = false;
            player.FocusTv();
            player.ShowToast(Lang.T("Atualização não instalada. O Telona continua na versão", "Update not installed. Telona is still on version") + $" {Updater.Current}");
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            player.ShowToast(Lang.T("Não foi possível procurar atualizações. Verifique a internet e tente de novo",
                "Could not check for updates. Check your internet connection and try again"));
        }
        return false;
    }

    private async Task<bool> InstallAsync(Updater.Release release)
    {
        try
        {
            var installer = await DownloadAsync(release);

            var status = Lang.T("Instalando a versão", "Installing version") + $" {release.Version}";
            var reopens = Lang.T("O Telona reabre sozinho.", "Telona reopens by itself.");
            launcher.ShowBusy(status, Updater.IsPerUserInstall ? reopens
                : Lang.T("Se o Windows pedir permissão, escolha Sim.", "If Windows asks for permission, choose Yes.") + " " + reopens);
            WinUI.App.SetBlocksInstaller(false);
            if (await updater.InstallAsync(installer, release,
                    percent => launcher.ShowProgress(status, percent / 100.0, $"{percent}%  ·  {reopens}"))) return true;
        }
        catch (Exception ex)
        {
            // Download interrompido, "Agora não"...: seguir na versão atual.
            Debug.WriteLine(ex);
        }
        WinUI.App.SetBlocksInstaller(true);
        return false;
    }

    private async Task<string> DownloadAsync(Updater.Release release)
    {
        var status = Lang.T("Baixando a versão", "Downloading version") + $" {release.Version}";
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
