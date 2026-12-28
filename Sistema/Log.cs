using System.Runtime.InteropServices;

namespace Telona;

/// <summary>
/// Registro de erros, só neste computador, para investigar problemas.
/// Nunca recebe endereços, buscas nem títulos: o que a pessoa assiste não interessa aqui.
/// </summary>
internal static class Log
{
    private const long MaxSize = 512 * 1024;

    public static readonly string Folder = Path.Combine(AppPaths.Data, "registros");
    private static readonly string File = Path.Combine(Folder, "telona.log");
    private static readonly string Previous = Path.Combine(Folder, "telona-anterior.log");
    private static readonly Lock Gate = new();

    /// <summary>Anota a abertura e passa a registrar os erros que ninguém tratou.</summary>
    public static void Start()
    {
        Info($"Telona {Updater.Current} aberto; {RuntimeInformation.OSDescription}");
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Write("FATAL", e.ExceptionObject.ToString() ?? "");
        TaskScheduler.UnobservedTaskException += (_, e) => Error("Tarefa sem tratamento", e.Exception);
    }

    public static void Info(string text) => Write("INFO", text);

    public static void Error(string text, Exception? ex = null) => Write("ERRO", ex is null ? text : $"{text}: {ex}");

    private static void Write(string level, string text)
    {
        lock (Gate)
        {
            try
            {
                Directory.CreateDirectory(Folder);
                if (new FileInfo(File) is { Exists: true, Length: > MaxSize }) System.IO.File.Move(File, Previous, overwrite: true);
                System.IO.File.AppendAllText(File, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {level} {text}{Environment.NewLine}");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { } // o registro nunca pode atrapalhar o app
        }
    }
}
