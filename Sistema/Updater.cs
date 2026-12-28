using System.Diagnostics;
using System.Net.Http.Headers;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Win32;

namespace Telona;

/// <summary>Procura um release mais novo no GitHub, baixa o instalador, confere o SHA-256 e o executa.</summary>
public sealed class Updater(string dataDir)
{
    public sealed record Release(Version Version, string Url, long Size, string Sha256);

    private static readonly TimeSpan CheckTimeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan StallTimeout = TimeSpan.FromSeconds(20);
    public static Version Current { get; } = Normalize(typeof(Updater).Assembly.GetName().Version!);

    private static readonly HttpClient Http = CreateClient();

    // O instalador cria este mutex quando já tem permissão para continuar e só espera o app fechar.
    private const string InstallerReady = @"Local\Telona.InstallerReady";

    private readonly string _dir = Path.Combine(dataDir, "atualizacao");

    // O instalador põe o app em {pasta}\programa.
    private static string InstallDir { get; } =
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..")).TrimEnd('\\');

    /// <summary>Só a cópia feita pelo instalador se atualiza; a compilada ou copiada à mão, não.</summary>
    public static bool IsInstalled { get; } =
        File.Exists(Path.Combine(InstallDir, "unins000.exe"));

    // A existência do arquivo desliga a busca ao abrir.
    private static readonly string AutoCheckOff = Path.Combine(AppPaths.Data, "sem-atualizacao");

    /// <summary>Procurar versão nova ao abrir. Desligado, o app vai direto para a TV e só procura quando pedido.</summary>
    public static bool AutoCheck
    {
        get => !File.Exists(AutoCheckOff);
        set
        {
            try
            {
                if (value) File.Delete(AutoCheckOff);
                else File.WriteAllText(AutoCheckOff, "");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    private static Version Normalize(Version v) => new(v.Major, v.Minor, Math.Max(v.Build, 0));

    private static HttpClient CreateClient()
    {
        var http = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("Telona", Current.ToString()));
        return http;
    }

    /// <summary>Devolve o release mais novo, ou null se o app já está em dia.</summary>
    public async Task<Release?> CheckAsync(CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(CheckTimeout);

        var feed = typeof(Updater).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .First(a => a.Key == "UpdateFeed").Value;
        using var doc = JsonDocument.Parse(await Http.GetStringAsync(feed, timeout.Token));

        var tag = doc.RootElement.GetProperty("tag_name").GetString()!.TrimStart('v', 'V');
        if (!Version.TryParse(tag, out var parsed)) return null;
        var version = Normalize(parsed);
        if (version <= Current)
        {
            DeleteDownloads();
            return null;
        }

        foreach (var asset in doc.RootElement.GetProperty("assets").EnumerateArray())
        {
            if (!asset.GetProperty("name").GetString()!.EndsWith("-instalador.exe", StringComparison.OrdinalIgnoreCase)) continue;
            // Sem o SHA-256 publicado pelo GitHub não há como conferir o arquivo.
            if (!asset.TryGetProperty("digest", out var d) || d.GetString() is not { } digest ||
                !digest.StartsWith("sha256:", StringComparison.Ordinal)) return null;
            return new Release(version, asset.GetProperty("browser_download_url").GetString()!,
                asset.GetProperty("size").GetInt64(), digest["sha256:".Length..]);
        }
        return null;
    }

    /// <summary>Apaga o instalador já usado, que de outro modo ficaria até a próxima busca.</summary>
    public void DeleteDownloads()
    {
        try { if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>Baixa o instalador (ou reaproveita o já baixado) e confere o SHA-256.</summary>
    public async Task<string> DownloadAsync(Release release, IProgress<long> progress, CancellationToken ct)
    {
        Directory.CreateDirectory(_dir);
        var file = Path.Combine(_dir, $"Telona-{release.Version}-instalador.exe");
        if (File.Exists(file))
        {
            await using (var ready = File.OpenRead(file))
                if (await MatchesAsync(ready, release, ct)) return file;
            File.Delete(file);
        }

        var partial = file + ".parcial";
        using var stall = CancellationTokenSource.CreateLinkedTokenSource(ct);
        stall.CancelAfter(StallTimeout);
        using var response = await Http.GetAsync(release.Url, HttpCompletionOption.ResponseHeadersRead, stall.Token);
        response.EnsureSuccessStatusCode();
        await using (var input = await response.Content.ReadAsStreamAsync(stall.Token))
        await using (var output = new FileStream(partial, FileMode.Create, FileAccess.ReadWrite))
        {
            var buffer = new byte[128 * 1024];
            long total = 0;
            int read;
            while ((read = await input.ReadAsync(buffer, stall.Token)) > 0)
            {
                stall.CancelAfter(StallTimeout); // o limite vale para a conexão parada, não para o download todo
                total += read;
                if (total > release.Size) throw new InvalidDataException("Download maior que o esperado.");
                await output.WriteAsync(buffer.AsMemory(0, read), ct);
                progress.Report(total);
            }
            output.Position = 0;
            if (!await MatchesAsync(output, release, ct)) throw new InvalidDataException("O arquivo baixado não confere.");
        }
        File.Move(partial, file, overwrite: true);
        return file;
    }

    private static async Task<bool> MatchesAsync(Stream stream, Release release, CancellationToken ct) =>
        stream.Length == release.Size &&
        Convert.ToHexString(await SHA256.HashDataAsync(stream, ct)).Equals(release.Sha256, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Roda o instalador oculto. Ele extrai a versão nova ao lado desta, informando a porcentagem.
    /// True: só falta trocar as pastas, e o app deve fechar já (o instalador o reabre).
    /// False: a permissão de administrador foi recusada ou ele falhou, e o app segue na versão atual.
    /// </summary>
    public async Task<bool> InstallAsync(string installer, Release release, Action<int> progress)
    {
        // Aberto sem compartilhar escrita até o fim: ninguém troca o arquivo depois de conferido.
        await using var locked = new FileStream(installer, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (!await MatchesAsync(locked, release, CancellationToken.None)) return false;

        var percentFile = Path.Combine(_dir, "progresso");
        File.Delete(percentFile);
        using var setup = Process.Start(new ProcessStartInfo(installer,
            $"/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /ATUALIZAR=2 /PROGRESSO=\"{percentFile}\" {(IsPerUserInstall ? "/CURRENTUSER" : "/ALLUSERS")} /DIR=\"{InstallDir}\"")
            { UseShellExecute = true, WorkingDirectory = _dir }); // herdar a pasta do app a deixaria presa
        if (setup is null) return false;
        var last = -1;
        while (!setup.HasExited)
        {
            if (IsInstallerReady())
            {
                Native.AllowSetForegroundWindow(-1); // para a versão nova abrir na frente
                return true;
            }
            if (ReadPercent(percentFile) is { } percent && percent != last) progress(last = percent);
            await Task.Delay(150);
        }
        return false;
    }

    private static int? ReadPercent(string file)
    {
        try
        {
            using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            return int.TryParse(reader.ReadToEnd(), out var percent) ? Math.Clamp(percent, 0, 100) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; } // ainda não criado
    }

    /// <summary>Instalado só para este usuário: atualizar não exige administrador.</summary>
    public static bool IsPerUserInstall { get; } = FindPerUserInstall();

    // Sem isso, atualizar uma cópia instalada só para o usuário criaria outra, para todos, em Arquivos de Programas.
    private static bool FindPerUserInstall()
    {
        using var root = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall");
        return root?.GetSubKeyNames().Any(name =>
        {
            using var key = root.OpenSubKey(name);
            return string.Equals((key?.GetValue("InstallLocation") as string)?.TrimEnd('\\'), InstallDir, StringComparison.OrdinalIgnoreCase);
        }) ?? false;
    }

    private static bool IsInstallerReady()
    {
        try
        {
            if (!Mutex.TryOpenExisting(InstallerReady, out var mutex)) return false;
            mutex.Dispose();
            return true;
        }
        catch (UnauthorizedAccessException) { return true; } // existe, mas pertence ao instalador elevado
    }
}
