using QRCoder;

namespace Telona;

/// <summary>Compartilhar o vídeo: copia o link e monta o QR code.</summary>
internal static class ShareCode
{
    /// <param name="Rows">O QR code, uma linha de 0 e 1 por fileira.</param>
    public sealed record Result(string Url, bool Copied, string[] Rows);

    /// <summary>Null se não houver vídeo nem playlist para compartilhar.</summary>
    public static async Task<Result?> CreateAsync(string? video, string? list)
    {
        if (Links.ToShareUrl(video, list) is not { } url) return null;
        var copied = true;
        try { await Clipboard.Default.SetTextAsync(url); }
        catch (System.Runtime.InteropServices.COMException) { copied = false; } // outro programa está usando a área de transferência

        using var generator = new QRCodeGenerator();
        using var qr = generator.CreateQrCode(url, QRCodeGenerator.ECCLevel.M);
        return new Result(url, copied,
            [.. qr.ModuleMatrix.Select(row => string.Concat(row.Cast<bool>().Select(dark => dark ? '1' : '0')))]);
    }
}
