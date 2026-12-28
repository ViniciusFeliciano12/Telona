using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security;
using System.Text;
using System.Text.RegularExpressions;

namespace Telona;

/// <summary>
/// Protocolo DIAL (o mesmo das smart TVs): anuncia o PC na rede local via SSDP e recebe,
/// por HTTP, o código de pareamento enviado pelo app do YouTube no celular.
/// </summary>
public sealed partial class DialServer : IDisposable
{
    public const int Port = 47321;
    private const int MaxHeader = 8192, MaxBody = 4096;
    private const string ServiceType = "urn:dial-multiscreen-org:service:dial:1";
    private static readonly IPAddress Multicast = IPAddress.Parse("239.255.255.250");

    /// <summary>Interceptada dentro do WebView; nunca chega à rede.</summary>
    public static readonly string DialDataUrl = $"http://localhost:{Port}/apps/YouTube/dial_data";

    private readonly CancellationTokenSource _cts = new();
    private readonly ConcurrentDictionary<string, string> _additionalData = new();
    private readonly string _uuid;
    private TcpListener? _http;
    private UdpClient? _ssdp;

    public string FriendlyName { get; } = $"Telona ({Environment.MachineName})";
    public bool IsRunning { get; private set; }

    /// <summary>Query string já validada, pronta para anexar à URL da TV.</summary>
    public event Action<string>? LaunchRequested;
    public event Action? StopRequested;

    public DialServer(string dataDir)
    {
        var file = Path.Combine(dataDir, "device-id");
        if (File.Exists(file) && Guid.TryParse(File.ReadAllText(file), out var id)) _uuid = id.ToString();
        else File.WriteAllText(file, _uuid = Guid.NewGuid().ToString());
    }

    public void Start()
    {
        if (IsRunning) return;
        try
        {
            _http = new TcpListener(IPAddress.Any, Port);
            _http.Start();

            // A porta 1900 é compartilhada com o serviço SSDP do Windows.
            _ssdp = new UdpClient { ExclusiveAddressUse = false };
            _ssdp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            _ssdp.Client.Bind(new IPEndPoint(IPAddress.Any, 1900));
            // Entra no grupo em cada placa de rede, senão VPN/Hyper-V podem "roubar" a escolha padrão.
            var joined = 0;
            foreach (var ip in LocalAddresses())
            {
                try { _ssdp.JoinMulticastGroup(Multicast, ip); joined++; }
                catch (SocketException) { }
            }
            if (joined == 0) _ssdp.JoinMulticastGroup(Multicast);

            _ = AcceptLoopAsync(_http);
            _ = SsdpLoopAsync(_ssdp);
            IsRunning = true;
        }
        catch (SocketException)
        {
            // Sem descoberta automática; "Vincular com código da TV" continua funcionando.
            _http?.Stop();
            _ssdp?.Dispose();
        }
    }

    private static IEnumerable<IPAddress> LocalAddresses() =>
        System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up && n.SupportsMulticast)
            .SelectMany(n => n.GetIPProperties().UnicastAddresses)
            .Select(a => a.Address)
            .Where(a => a.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a));

    public void SetAdditionalData(string form)
    {
        foreach (var (key, value) in ParseForm(form)) _additionalData[key] = value;
    }

    private async Task SsdpLoopAsync(UdpClient udp)
    {
        while (!_cts.IsCancellationRequested)
        {
            try
            {
                var packet = await udp.ReceiveAsync(_cts.Token);
                var text = Encoding.ASCII.GetString(packet.Buffer);
                if (!text.StartsWith("M-SEARCH", StringComparison.OrdinalIgnoreCase)) continue;

                var st = SearchTarget().Match(text).Groups[1].Value.Trim();
                if (st != ServiceType && st != "ssdp:all") continue;

                // Descobre qual IP deste PC é alcançável por quem perguntou.
                using var probe = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                probe.Connect(packet.RemoteEndPoint);
                var ip = ((IPEndPoint)probe.LocalEndPoint!).Address;

                var reply = "HTTP/1.1 200 OK\r\n" +
                            "CACHE-CONTROL: max-age=1800\r\nEXT:\r\n" +
                            $"LOCATION: http://{ip}:{Port}/dd.xml\r\n" +
                            "SERVER: Windows/10 UPnP/1.1 Telona/0.1\r\n" +
                            $"ST: {ServiceType}\r\nUSN: uuid:{_uuid}::{ServiceType}\r\n\r\n";
                await udp.SendAsync(Encoding.ASCII.GetBytes(reply), packet.RemoteEndPoint, _cts.Token);
            }
            catch (SocketException) { }
            catch (Exception ex) when (ex is OperationCanceledException or ObjectDisposedException) { return; }
        }
    }

    private async Task AcceptLoopAsync(TcpListener listener)
    {
        while (!_cts.IsCancellationRequested)
        {
            try { _ = HandleAsync(await listener.AcceptTcpClientAsync(_cts.Token)); }
            catch (SocketException) { }
            catch (Exception ex) when (ex is OperationCanceledException or ObjectDisposedException) { return; }
        }
    }

    private async Task HandleAsync(TcpClient client)
    {
        using var _ = client;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(_cts.Token);
        timeout.CancelAfter(TimeSpan.FromSeconds(5));
        try
        {
            var stream = client.GetStream();
            var request = await ReadRequestAsync(stream, timeout.Token);
            if (request is null) return;
            var baseUrl = $"http://{client.Client.LocalEndPoint}";
            await stream.WriteAsync(Encoding.UTF8.GetBytes(Respond(request, baseUrl)), timeout.Token);
        }
        catch (Exception ex) when (ex is IOException or SocketException or OperationCanceledException or ObjectDisposedException) { }
    }

    private sealed record Request(string Method, string Path, Dictionary<string, string> Headers, string Body);

    private static async Task<Request?> ReadRequestAsync(NetworkStream stream, CancellationToken ct)
    {
        var buffer = new byte[MaxHeader + MaxBody];
        int length = 0, headerEnd;
        while ((headerEnd = buffer.AsSpan(0, length).IndexOf("\r\n\r\n"u8)) < 0)
        {
            if (length >= MaxHeader) return null;
            var read = await stream.ReadAsync(buffer.AsMemory(length, MaxHeader - length), ct);
            if (read == 0) return null;
            length += read;
        }

        var lines = Encoding.ASCII.GetString(buffer, 0, headerEnd).Split("\r\n");
        var start = lines[0].Split(' ');
        if (start.Length < 3) return null;
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in lines.Skip(1))
        {
            var colon = line.IndexOf(':');
            if (colon > 0) headers[line[..colon].Trim()] = line[(colon + 1)..].Trim();
        }

        var contentLength = 0;
        if (headers.TryGetValue("Content-Length", out var cl) &&
            (!int.TryParse(cl, out contentLength) || contentLength is < 0 or > MaxBody)) return null;

        var bodyStart = headerEnd + 4;
        while (length < bodyStart + contentLength)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(length, bodyStart + contentLength - length), ct);
            if (read == 0) return null;
            length += read;
        }
        return new Request(start[0], start[1].Split('?')[0], headers,
            Encoding.UTF8.GetString(buffer, bodyStart, contentLength));
    }

    private string Respond(Request r, string baseUrl)
    {
        // Sites abertos num navegador da rede não podem comandar a TV (CSRF / DNS rebinding).
        if (r.Headers.TryGetValue("Origin", out var origin) && origin.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            return Http("403 Forbidden");
        if (r.Headers.TryGetValue("Host", out var host) && !IPEndPoint.TryParse(host, out var _))
            return Http("403 Forbidden");

        switch (r.Method, r.Path)
        {
            case ("GET", "/dd.xml"):
                return Http("200 OK", $"""
                    <?xml version="1.0" encoding="UTF-8"?>
                    <root xmlns="urn:schemas-upnp-org:device-1-0">
                      <specVersion><major>1</major><minor>0</minor></specVersion>
                      <device>
                        <deviceType>urn:schemas-upnp-org:device:tvdevice:1</deviceType>
                        <friendlyName>{SecurityElement.Escape(FriendlyName)}</friendlyName>
                        <manufacturer>Telona</manufacturer>
                        <modelName>Telona</modelName>
                        <UDN>uuid:{_uuid}</UDN>
                      </device>
                    </root>
                    """, $"Application-URL: {baseUrl}/apps/\r\n");

            case ("GET", "/apps/YouTube"):
                // Só dizemos "running" quando já há dados para o celular se conectar direto;
                // caso contrário ele deve fazer o POST com um código de pareamento.
                var running = _additionalData.ContainsKey("screenId");
                var extra = string.Concat(_additionalData.Select(p => $"<{p.Key}>{SecurityElement.Escape(p.Value)}</{p.Key}>"));
                return Http("200 OK", $"""
                    <?xml version="1.0" encoding="UTF-8"?>
                    <service xmlns="urn:dial-multiscreen-org:schemas:dial" dialVer="2.1">
                      <name>YouTube</name>
                      <options allowStop="true"/>
                      <state>{(running ? "running" : "stopped")}</state>
                      {(running ? "<link rel=\"run\" href=\"run\"/>" : "")}
                      <additionalData>{extra}</additionalData>
                    </service>
                    """);

            case ("POST", "/apps/YouTube"):
                var query = string.Join('&', ParseForm(r.Body)
                    .Where(p => p.Key != "additionalDataUrl")
                    .Select(p => $"{p.Key}={Uri.EscapeDataString(p.Value)}"));
                LaunchRequested?.Invoke(query);
                return Http("201 Created", "", $"LOCATION: {baseUrl}/apps/YouTube/run\r\n");

            case ("DELETE", "/apps/YouTube/run"):
                StopRequested?.Invoke();
                return Http("200 OK");

            default:
                return Http("404 Not Found");
        }
    }

    private static string Http(string status, string body = "", string headers = "") =>
        $"HTTP/1.1 {status}\r\nContent-Type: text/xml; charset=\"utf-8\"\r\n" +
        $"Content-Length: {Encoding.UTF8.GetByteCount(body)}\r\nConnection: close\r\n{headers}\r\n{body}";

    private static IEnumerable<KeyValuePair<string, string>> ParseForm(string form)
    {
        foreach (var part in form.Trim().Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var eq = part.IndexOf('=');
            if (eq <= 0 || !SafeKey().IsMatch(part[..eq])) continue;
            yield return new(part[..eq], WebUtility.UrlDecode(part[(eq + 1)..]));
        }
    }

    [GeneratedRegex(@"^ST:(.*)$", RegexOptions.IgnoreCase | RegexOptions.Multiline)]
    private static partial Regex SearchTarget();

    [GeneratedRegex(@"^[A-Za-z_][A-Za-z0-9_]{0,63}$")]
    private static partial Regex SafeKey();

    public void Dispose()
    {
        _cts.Cancel();
        _http?.Stop();
        _ssdp?.Dispose();
    }
}
