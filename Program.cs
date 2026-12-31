using System.IO;
using System.Net.Http;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.IO.Compression;

namespace ProxyPanel;

public class ProxyEntry
{
    public int Id { get; set; }
    public string Kind { get; set; } = "ur"; // ur | provider
    public string Name { get; set; } = "";
    public string City { get; set; } = "";
    public string Timezone { get; set; } = "";
    public int Port { get; set; }
    public string AuthUrl { get; set; } = "";   // URnetwork HTTPS proxy URL (rahasia)
    public string Host { get; set; } = "";      // provider host:port
    public string Protocol { get; set; } = "http"; // provider: http | socks5
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";  // rahasia
    public string LastIp { get; set; } = "";
    public string LastCity { get; set; } = "";
    public string LastCountry { get; set; } = "";
    public string LastCheck { get; set; } = "";
    public bool IpChanged { get; set; }
    public string Status { get; set; } = "Belum dites";
    // Hanya untuk petunjuk form edit "rahasia sudah tersimpan".
    // BUKAN definisi terisi: pakai Store.IsConfigured untuk itu.
    [JsonIgnore] public bool HasSecret => Kind == "ur" ? AuthUrl != "" : Password != "";
}

public class AppSettings
{
    public string UpdateUrl { get; set; } = Store.DefaultUpdateUrl;
    public bool AutoUpdate { get; set; }
    public int MonitorMinutes { get; set; } = 15;
}

public class AppConfig
{
    public AppSettings Settings { get; set; } = new();
    public List<ProxyEntry> Proxies { get; set; } = new();
}

public class UpdateManifest
{
    public string Version { get; set; } = "";
    public string Url { get; set; } = "";
    public string Notes { get; set; } = "";
    public string Sha256 { get; set; } = "";
}

public static class Store
{
    public const string AppVersion = "0.1.8";
    public const string DefaultUpdateUrl = "https://raw.githubusercontent.com/setiawan9-cpu/proxy-panel/main/update.json";
    // PORTABEL: semua path berbasis folder exe. Bukan AppData, bukan registry,
    // bukan current working directory. Folder dipindah = aplikasi ikut utuh.
    public static string BaseDir => Path.GetDirectoryName(Environment.ProcessPath) ?? AppContext.BaseDirectory;
    public static string ConfigPath => Path.Combine(BaseDir, "proxy-panel.json");
    public static string GostYamlPath => Path.Combine(BaseDir, "gost.yaml");
    public static string GostExePath => Path.Combine(BaseDir, "gost.exe");
    public static string GostLogPath => Path.Combine(BaseDir, "gost.log");
    public static AppConfig Config = new();
    public static Process? GostProcess;
    public static string StartupWarning = "";
    public static string StartupLogPath => Path.Combine(BaseDir, "startup.log");

    // Log tahap startup di folder exe. Tidak pernah menulis kredensial.
    public static void StartupLog(string stage)
    {
        try { File.AppendAllText(StartupLogPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {stage}{Environment.NewLine}"); } catch { }
    }
    public static void StartupLogError(string stage, Exception ex)
    {
        try { File.AppendAllText(StartupLogPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] ERROR tahap={stage}{Environment.NewLine}{ex}{Environment.NewLine}"); } catch { }
    }

    static readonly JsonSerializerOptions JsonOpt = new() { WriteIndented = true };

    public static AppConfig DummyConfig()
    {
        var c = new AppConfig();
        var ur = new[]
        {
            ("Osaka-1","Osaka, JP","Asia/Tokyo"),("Osaka-2","Osaka, JP","Asia/Tokyo"),
            ("Tokyo-1","Tokyo, JP","Asia/Tokyo"),("Tokyo-2","Tokyo, JP","Asia/Tokyo"),
            ("US-1","Los Angeles, US","America/Los_Angeles"),("US-2","Los Angeles, US","America/Los_Angeles"),
            ("US-3","New York, US","America/New_York"),("US-4","Chicago, US","America/Chicago"),
            ("HK-1","Hong Kong, HK","Asia/Hong_Kong"),("SG-1","Singapore, SG","Asia/Singapore"),
        };
        for (int i = 0; i < ur.Length; i++)
            c.Proxies.Add(new ProxyEntry { Id = i + 1, Kind = "ur", Name = ur[i].Item1, City = ur[i].Item2, Timezone = ur[i].Item3, Port = 7801 + i });
        for (int i = 0; i < 10; i++)
            c.Proxies.Add(new ProxyEntry { Id = 11 + i, Kind = "provider", Name = $"Provider-US-{i + 1}", City = "Los Angeles, US", Timezone = "America/Los_Angeles", Port = 7901 + i });
        return c;
    }

    public static void Load()
    {
        StartupWarning = "";
        if (!File.Exists(ConfigPath)) { Config = DummyConfig(); Save(); return; }
        try
        {
            Config = JsonSerializer.Deserialize<AppConfig>(File.ReadAllText(ConfigPath))
                ?? throw new InvalidDataException("Isi proxy-panel.json kosong/tidak terbaca.");
            // Config lama tetap terbaca; field hilang diisi aman dan data
            // Test IP lama yang kolomnya bergeser dipulihkan (lihat
            // NormalizeConfig). Kredensial tidak disentuh.
            if (NormalizeConfig(Config))
            {
                StartupLog("data Test IP lama kolom IP/kota/timezone dipulihkan dari parser ip-api lama");
                try { Save(); } catch (Exception ex) { StartupLogError("simpan-hasil-migrasi", ex); }
            }
        }
        catch (Exception ex)
        {
            // Config rusak: JANGAN hapus kredensial user. Salin apa adanya ke
            // file backup bertimestamp, baru jalan dengan data dummy.
            string backup = Path.Combine(BaseDir, $"proxy-panel-rusak-{DateTime.Now:yyyyMMdd-HHmmss}.json");
            try { File.Copy(ConfigPath, backup, true); } catch { backup = "(gagal menyalin backup)"; }
            StartupLogError("baca-config", ex);
            StartupWarning = "File konfigurasi proxy-panel.json rusak/tidak terbaca, jadi aplikasi jalan dengan data dummy dulu.\n\n" +
                $"Config lama TIDAK dihapus: sudah disalin ke {Path.GetFileName(backup)} di folder aplikasi (berisi kredensial Anda, simpan privat).\n" +
                "Perbaiki file itu atau import backup lewat Pengaturan, lalu restart aplikasi.";
            Config = DummyConfig();
            Save();
        }
    }

    static bool IsIpAddress(string? value) =>
        !string.IsNullOrWhiteSpace(value) && IPAddress.TryParse(value.Trim(), out _);

    static bool IsCountryCode(string? value) =>
        value is { Length: 2 } && value.All(char.IsAsciiLetter);

    static bool LooksLikeTimezone(string? value) =>
        !string.IsNullOrWhiteSpace(value) &&
        (value.Contains('/') || value.Equals("UTC", StringComparison.OrdinalIgnoreCase) ||
         value.StartsWith("Etc/", StringComparison.OrdinalIgnoreCase));

    // Parser lama membaca CSV ip-api berdasarkan posisi, padahal ip-api
    // menjawab countryCode,city,timezone,query. Akibatnya data tersimpan
    // bergeser persis seperti baris jp2 Pak Rak:
    //   LastIp="JP", LastCountry="Tokyo", LastCity="Asia/Tokyo",
    //   Timezone="43.153.176.82".
    // Pola itu cukup khas untuk dipulihkan tanpa mengarang:
    //   IP=Timezone lama, negara=LastIp lama, kota tes=LastCountry lama,
    //   timezone=LastCity lama. City target user tidak ditimpa.
    // Bila timezone hasil pulihan tidak meyakinkan, kosongkan dan tandai
    // perlu Test IP ulang; IP/negara/kota yang jelas tetap dipulihkan.
    public static bool RepairShiftedIpApiData(ProxyEntry e)
    {
        if (!IsCountryCode(e.LastIp?.Trim()) || !IsIpAddress(e.Timezone))
            return false;

        string country = e.LastIp!.Trim().ToUpperInvariant();
        string testedCity = (e.LastCountry ?? "").Trim();
        string timezone = (e.LastCity ?? "").Trim();
        string ip = e.Timezone!.Trim();

        e.LastIp = ip;
        e.LastCountry = country;
        e.LastCity = testedCity;
        if (LooksLikeTimezone(timezone))
        {
            e.Timezone = timezone;
        }
        else
        {
            e.Timezone = "";
            e.Status = "Perlu Test IP ulang";
        }
        return true;
    }

    // Normalisasi config dari Load maupun Import backup. Mengembalikan
    // true bila ada data lama yang dipulihkan/diisi dan perlu disimpan.
    public static bool NormalizeConfig(AppConfig config)
    {
        bool changed = false;
        if (config.Settings == null) { config.Settings = new AppSettings(); changed = true; }
        if (config.Proxies == null) { config.Proxies = new List<ProxyEntry>(); changed = true; }
        foreach (var e in config.Proxies)
        {
            e.Kind ??= "ur"; e.Name ??= ""; e.City ??= ""; e.Timezone ??= "";
            e.AuthUrl ??= ""; e.Host ??= ""; e.Username ??= ""; e.Password ??= "";
            string protocol = NormalizeProtocol(e.Protocol);
            if (e.Protocol != protocol) { e.Protocol = protocol; changed = true; }
            e.LastIp ??= ""; e.LastCity ??= ""; e.LastCountry ??= "";
            e.LastCheck ??= ""; e.Status ??= "Belum dites";
            if (RepairShiftedIpApiData(e)) changed = true;
            // Status awal mengikuti definisi terisi yang sama dengan label,
            // Dashboard, Test IP, dan gost.yaml. Provider host-only tanpa
            // login adalah terisi, jadi status awalnya
            // "Belum dites", bukan "Belum diisi". Status hasil tes
            // (Aktif/Gagal/dll) tidak ditimpa di sini.
            string initialStatus = IsConfigured(e) ? "Belum dites" : "Belum diisi";
            if ((e.Status == "Belum dites" || e.Status == "Belum diisi") &&
                e.Status != initialStatus)
            {
                e.Status = initialStatus;
                changed = true;
            }
        }
        if (config.Settings.MonitorMinutes < 1) { config.Settings.MonitorMinutes = 15; changed = true; }
        if (string.IsNullOrWhiteSpace(config.Settings.UpdateUrl))
        { config.Settings.UpdateUrl = DefaultUpdateUrl; changed = true; }
        return changed;
    }

    // Parse jawaban JSON ip-api berdasarkan NAMA field, bukan posisi.
    // Contoh nyata: {"countryCode":"US","city":"Dallas",
    // "timezone":"America/Chicago","query":"57.141.18.81"}.
    // JSON juga aman untuk nama kota yang mengandung koma.
    public static (string Ip, string CountryCode, string City, string Timezone) ParseIpApiJson(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
            throw new Exception("jawaban ip-api tidak terbaca");
        string Get(string name) =>
            root.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String
                ? (v.GetString() ?? "").Trim() : "";
        string status = Get("status");
        if (status != "" && !status.Equals("success", StringComparison.OrdinalIgnoreCase))
            throw new Exception("jawaban ip-api tidak terbaca");
        string ip = Get("query"), cc = Get("countryCode"), city = Get("city"), tz = Get("timezone");
        if (!IsIpAddress(ip)) throw new Exception("jawaban ip-api tidak terbaca");
        return (ip, cc, city, tz);
    }

    public static void Save()
    {
        // Simpan selalu dalam keadaan ternormalisasi, termasuk status awal
        // sesudah Edit/Tambah/Import, supaya tidak ada definisi "terisi"
        // kedua yang tertinggal di data tersimpan.
        NormalizeConfig(Config);
        var tmp = ConfigPath + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(Config, JsonOpt));
        File.Move(tmp, ConfigPath, true);
        WriteGostYaml();
    }

    static string Q(string s) => JsonSerializer.Serialize(s);

    // Protokol provider: config lama yang belum punya field ini (atau
    // nilainya tidak dikenal) dianggap HTTP, perilaku versi sebelumnya.
    public static string NormalizeProtocol(string? protocol) =>
        string.Equals(protocol?.Trim(), "socks5", StringComparison.OrdinalIgnoreCase)
            ? "socks5" : "http";

    // Host provider wajib "host:port" polos, tanpa skema/path/kredensial.
    // Contoh valid: 203.0.113.10:8888, proxy.example.com:1080,
    // [2001:db8::1]:1080. Contoh tidak valid: http://host:8888,
    // host tanpa port, host:0, host:99999, user:pass@host:8888.
    public static bool IsValidProviderHost(string? host)
    {
        string value = (host ?? "").Trim();
        if (value == "" || value.Any(char.IsWhiteSpace) ||
            value.Contains("://") || value.Contains('/') ||
            value.Contains('@') || value.Contains('?') || value.Contains('#'))
            return false;

        string hostname;
        string portText;
        if (value.StartsWith('['))
        {
            int close = value.IndexOf(']');
            if (close <= 1 || close + 1 >= value.Length || value[close + 1] != ':')
                return false;
            hostname = value[1..close];
            portText = value[(close + 2)..];
            if (!IPAddress.TryParse(hostname, out var ip) ||
                ip.AddressFamily != AddressFamily.InterNetworkV6)
                return false;
        }
        else
        {
            int colon = value.LastIndexOf(':');
            if (colon <= 0 || colon != value.IndexOf(':'))
                return false;
            hostname = value[..colon];
            portText = value[(colon + 1)..];
            if (hostname.StartsWith('.') || hostname.EndsWith('.') ||
                hostname.Contains("..") ||
                hostname.Any(c => !(char.IsAsciiLetterOrDigit(c) || c == '.' || c == '-' || c == '_')))
                return false;
        }
        return int.TryParse(portText, out int port) && port is >= 1 and <= 65535;
    }

    static bool HasCompleteProviderAuth(ProxyEntry p) =>
        string.IsNullOrWhiteSpace(p.Username) == string.IsNullOrEmpty(p.Password);

    // SATU definisi "terisi/terkonfigurasi" untuk semua tempat: label
    // "(belum diisi)", hitungan Dashboard, status awal, target pemantauan,
    // Test IP, dan generate gost.yaml. Jangan buat definisi kedua dari
    // HasSecret/login: provider tanpa login tetap terisi.
    // - URnetwork: HTTPS Proxy URL terisi dan valid.
    // - Provider: host:port valid; login opsional sebagai
    //   pasangan (dua-duanya terisi, atau dua-duanya kosong untuk proxy
    //   gratis tanpa login seperti ProxyScrape Pak Rak).
    public static bool IsConfigured(ProxyEntry p)
    {
        if (p.Kind == "ur")
            return Uri.TryCreate((p.AuthUrl ?? "").Trim(), UriKind.Absolute, out var u) &&
                   u.Scheme == "https" && u.Host != "";
        return IsValidProviderHost(p.Host) && HasCompleteProviderAuth(p);
    }

    // Alasan rinci hanya untuk pesan/gost.yaml bila IsConfigured false;
    // keputusan terisi/tidak tetap dari IsConfigured di atas.
    static string NotConfiguredReason(ProxyEntry p)
    {
        if (p.Kind == "ur")
            return string.IsNullOrWhiteSpace(p.AuthUrl)
                ? "HTTPS Proxy URL belum diisi"
                : "HTTPS Proxy URL tidak valid";
        if (string.IsNullOrWhiteSpace(p.Host)) return "host belum diisi";
        if (!IsValidProviderHost(p.Host)) return "host harus format host:port valid";
        return "login harus dua-duanya terisi atau dua-duanya kosong";
    }

    public static string GenerateGostYaml(bool maskSecrets)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"# Dibuat otomatis oleh Proxy Panel Beta v{AppVersion} - jangan edit manual, edit lewat aplikasi.");
        sb.AppendLine("# File ini berisi kredensial proxy. Simpan privat, jangan dibagikan.");
        sb.AppendLine("log:\n  level: error\n\nservices:");
        var chains = new List<string>();
        int configured = 0;
        foreach (var p in Config.Proxies.OrderBy(x => x.Port))
        {
            string chain = $"c-{p.Id}";
            string body;
            if (!IsConfigured(p))
            {
                sb.AppendLine($"  # {p.Name} (port {p.Port}) dilewati: {NotConfiguredReason(p)}");
                continue;
            }
            if (p.Kind == "ur")
            {
                // IsConfigured sudah memastikan URL HTTPS ini valid.
                Uri.TryCreate(p.AuthUrl.Trim(), UriKind.Absolute, out var u);
                string addr = u!.IsDefaultPort ? $"{u.Host}:443" : $"{u.Host}:{u.Port}";
                body = $"  - name: {chain}\n    hops:\n      - name: h1\n        nodes:\n          - name: n1\n            addr: {Q(addr)}\n            connector:\n              type: http\n            dialer:\n              type: tls\n";
            }
            else
            {
                bool hasUsername = !string.IsNullOrWhiteSpace(p.Username);
                string protocol = NormalizeProtocol(p.Protocol);
                string auth = "";
                if (hasUsername)
                {
                    string pw = maskSecrets ? "********" : p.Password;
                    auth = $"              auth:\n                username: {Q(p.Username.Trim())}\n                password: {Q(pw)}\n";
                }
                body = $"  - name: {chain}\n    hops:\n      - name: h1\n        nodes:\n          - name: n1\n            addr: {Q(p.Host.Trim())}\n            connector:\n              type: {protocol}\n{auth}            dialer:\n              type: tcp\n";
            }
            configured++;
            sb.AppendLine($"  - name: {Q($"p-{p.Port}-{p.Name}")}\n    addr: {Q($"127.0.0.1:{p.Port}")}\n    handler:\n      type: auto\n      chain: {chain}\n    listener:\n      type: tcp");
            chains.Add(body);
        }
        if (configured == 0) sb.AppendLine("  # belum ada proxy terkonfigurasi (semua dummy/kosong)");
        sb.AppendLine("\nchains:");
        foreach (var ch in chains) sb.Append(ch);
        if (chains.Count == 0) sb.AppendLine("  []");
        return sb.ToString();
    }

    public static void WriteGostYaml() => File.WriteAllText(GostYamlPath, GenerateGostYaml(false));

    public static bool GostRunning => GostProcess is { HasExited: false };

    public static async Task<string> StartGostAsync()
    {
        if (GostRunning) return "GOST sudah jalan.";
        if (!File.Exists(GostExePath))
            return $"gost.exe tidak ditemukan di folder aplikasi ({BaseDir}). Taruh gost.exe di folder yang sama dengan ProxyPanel-Beta.exe.";
        WriteGostYaml();
        var psi = new ProcessStartInfo(GostExePath, $"-C \"{GostYamlPath}\"")
        {
            WorkingDirectory = BaseDir, UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true,
        };
        GostProcess = Process.Start(psi);
        if (GostProcess == null) return "Gagal menjalankan gost.exe.";
        GostProcess.OutputDataReceived += (_, e) => AppendLog(e.Data);
        GostProcess.ErrorDataReceived += (_, e) => AppendLog(e.Data);
        GostProcess.BeginOutputReadLine(); GostProcess.BeginErrorReadLine();
        await Task.Delay(700); // jangan bekukan UI thread
        return GostProcess.HasExited ? "gost berhenti langsung setelah start. Cek gost.log dan konfigurasi proxy." : "GOST jalan.";
    }

    static void AppendLog(string? line)
    {
        if (line == null) return;
        try { File.AppendAllText(GostLogPath, line + Environment.NewLine); } catch { }
    }

    public static void StopGost()
    {
        try { if (GostRunning) GostProcess!.Kill(true); } catch { }
        GostProcess = null;
    }

    // Cek port ASYNC: tidak pernah memblokir UI thread. Timeout pendek
    // karena target selalu 127.0.0.1 (port terbuka menjawab instan,
    // port tertutup ditolak instan; timeout hanya untuk kasus aneh).
    public static async Task<bool> PortListeningAsync(int port, int timeoutMs = 150)
    {
        try
        {
            using var c = new TcpClient();
            using var cts = new CancellationTokenSource(timeoutMs);
            await c.ConnectAsync("127.0.0.1", port, cts.Token);
            return c.Connected;
        }
        catch { return false; }
    }

    // Cek semua port PARALEL di background: 20 port selesai ~secepat
    // satu port, bukan 20 x timeout berurutan di UI thread (penyebab lag).
    public static async Task<Dictionary<int, bool>> CheckPortsAsync(IEnumerable<int> ports)
    {
        var list = ports.Distinct().ToList();
        var results = await Task.WhenAll(list.Select(async port => (port, open: await PortListeningAsync(port))));
        return results.ToDictionary(r => r.port, r => r.open);
    }

    // Sesudah Test IP berhasil, Kota/lokasi dan Timezone entri otomatis
    // mengikuti hasil deteksi ip-api untuk URnetwork 78xx maupun Proxy
    // 79xx. Contoh Provider-US-1 terdeteksi Tyachiv, UA, Europe/Kyiv:
    // kolom Kota/Timezone berubah ke itu, bukan lagi target dummy
    // Los Angeles/America/Los_Angeles. Edit manual tetap bisa, tetapi
    // Test IP berhasil berikutnya memperbarui lagi. Nama/label akun
    // TIDAK diubah otomatis. Field deteksi kosong tidak mengarang.
    public static void ApplyDetectedLocation(ProxyEntry p, string city, string countryCode, string timezone)
    {
        string place = string.Join(", ", new[] { city?.Trim(), countryCode?.Trim() }
            .Where(x => !string.IsNullOrWhiteSpace(x)));
        if (place != "") p.City = place;
        if (!string.IsNullOrWhiteSpace(timezone)) p.Timezone = timezone.Trim();
    }

    public static async Task<string> TestProxyAsync(ProxyEntry p)
    {
        // Pesan sebab yang jelas dalam Bahasa Indonesia, bukan error mentah .NET.
        bool configured = IsConfigured(p);
        if (!configured)
        {
            p.Status = "Belum diisi";
            p.LastCheck = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            Save();
            return p.Kind == "ur"
                ? $"{p.Name} (port {p.Port}): belum bisa dites karena HTTPS Proxy URL URnetwork belum diisi atau tidak valid.\nLangkah berikutnya: klik Edit pada baris ini, tempel HTTPS Proxy URL, Simpan, lalu Start/Restart GOST dan Test IP lagi."
                : $"{p.Name} (port {p.Port}): belum bisa dites karena host proxy belum valid atau login tidak lengkap.\nLangkah berikutnya: klik Edit pada baris ini, isi Host proxy format host:port (mis. 203.0.113.10:8888), pilih protokol HTTP/SOCKS5, dan kosongkan login bila proxy tanpa login atau isi dua-duanya bila proxy pakai login. Simpan, lalu Start/Restart GOST dan Test IP lagi.";
        }
        if (!await PortListeningAsync(p.Port))
        {
            p.Status = "Gagal · port tertutup";
            p.LastCheck = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            Save();
            return $"{p.Name} (port {p.Port}): port lokal tertutup, GOST belum jalan atau belum membuka port ini.\nLangkah berikutnya: ke Dashboard, klik Start GOST (atau Restart GOST kalau baru edit proxy), tunggu status AKTIF, lalu Test IP lagi. Pastikan gost.exe ada di folder aplikasi yang sama.";
        }
        try
        {
            var handler = new HttpClientHandler { Proxy = new WebProxy($"http://127.0.0.1:{p.Port}"), UseProxy = true };
            using var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(10) };
            // JSON bernama field: urutan field ip-api tidak bisa lagi
            // menggeser IP/negara/kota/timezone seperti parser CSV lama.
            string json = await client.GetStringAsync(
                "http://ip-api.com/json/?fields=status,query,countryCode,city,timezone");
            var (ip, cc, city, tz) = ParseIpApiJson(json);
            p.IpChanged = p.LastIp != "" && p.LastIp != ip;
            p.LastIp = ip; p.LastCountry = cc; p.LastCity = city;
            ApplyDetectedLocation(p, city, cc, tz);
            p.Status = "Aktif";
            p.LastCheck = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            Save();
            return $"{p.Name}: IP {ip} · {city}, {cc}";
        }
        catch (Exception ex)
        {
            AppendLog($"Test IP {p.Name} port {p.Port} gagal: {ex}");
            bool refused = ex.ToString().Contains("Connection refused") || ex.ToString().Contains("actively refused")
                || (ex.InnerException is SocketException se && se.SocketErrorCode == SocketError.ConnectionRefused);
            if (refused)
            {
                p.Status = "Gagal · port tertutup";
                p.LastCheck = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                Save();
                return $"{p.Name} (port {p.Port}): port lokal tertutup, GOST belum jalan atau belum membuka port ini.\nLangkah berikutnya: ke Dashboard, klik Start GOST (atau Restart GOST kalau baru edit proxy), tunggu status AKTIF, lalu Test IP lagi. Pastikan gost.exe ada di folder aplikasi yang sama.";
            }
            bool timeout = ex is TaskCanceledException || ex.InnerException is TimeoutException;
            p.Status = timeout ? "Gagal · timeout" : "Gagal · tidak terhubung";
            p.LastCheck = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            Save();
            return timeout
                ? $"{p.Name} (port {p.Port}): test IP timeout, proxy tidak menjawab dalam 10 detik.\nLangkah berikutnya: cek koneksi internet dan status provider/URnetwork, Restart GOST di Dashboard, lalu Test IP lagi. Detail teknis ada di gost.log."
                : $"{p.Name} (port {p.Port}): test IP gagal, proxy tidak bisa dihubungi.\nLangkah berikutnya: pastikan GOST AKTIF di Dashboard, kredensial proxy benar, lalu Restart GOST dan Test IP lagi. Detail teknis ada di gost.log.";
        }
    }

    public static string? Validate(ProxyEntry p, int excludeId)
    {
        if (string.IsNullOrWhiteSpace(p.Name)) return "Nama wajib diisi.";
        if (p.Kind == "ur")
        {
            if (p.Port < 7800 || p.Port > 7899) return "Port URnetwork harus 78xx (7800-7899).";
            if (p.AuthUrl != "" && (!Uri.TryCreate(p.AuthUrl, UriKind.Absolute, out var u) || u.Scheme != "https" || u.Host == ""))
                return "HTTPS Proxy URL tidak valid, contoh https://host:7161";
        }
        else
        {
            if (p.Port < 7900 || p.Port > 7999) return "Port provider harus 79xx (7900-7999).";
            if (string.IsNullOrWhiteSpace(p.Host))
                return "Host proxy wajib diisi format host:port, contoh 203.0.113.10:8888.";
            if (!IsValidProviderHost(p.Host))
                return "Host proxy tidak valid. Isi format host:port polos tanpa http://, contoh 203.0.113.10:8888 atau proxy.example.com:1080. Port harus 1-65535.";
            bool hasUsername = !string.IsNullOrWhiteSpace(p.Username);
            bool hasPassword = !string.IsNullOrEmpty(p.Password);
            if (hasUsername && !hasPassword)
                return "Username terisi tapi password kosong. Isi password-nya, atau kosongkan username juga bila proxy tanpa login.";
            if (!hasUsername && hasPassword)
                return "Password terisi tapi username kosong. Isi username-nya, atau kosongkan password juga bila proxy tanpa login.";
        }
        var dup = Config.Proxies.FirstOrDefault(o => o.Id != excludeId && o.Port == p.Port);
        if (dup != null) return $"Port {p.Port} sudah dipakai {dup.Name}.";
        return null;
    }

    public static bool NewerVersion(string a, string b)
    {
        var pa = a.Split('.'); var pb = b.Split('.');
        for (int i = 0; i < 3; i++)
        {
            int x = i < pa.Length && int.TryParse(pa[i], out var vx) ? vx : 0;
            int y = i < pb.Length && int.TryParse(pb[i], out var vy) ? vy : 0;
            if (x != y) return x > y;
        }
        return false;
    }

    public static async Task<UpdateManifest> FetchManifestAsync()
    {
        string url = Config.Settings.UpdateUrl.Trim();
        if (url == "") url = DefaultUpdateUrl;
        // Anti-cache: raw.githubusercontent.com/CDN bisa menyajikan manifest
        // lama beberapa menit (kejadian sha256 gagal di Pak Rak). Cache-buster
        // + header no-cache memastikan manifest terbaru yang terbaca.
        string sep = url.Contains('?') ? "&" : "?";
        string freshUrl = $"{url}{sep}t={DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        using var req = new HttpRequestMessage(HttpMethod.Get, freshUrl);
        req.Headers.CacheControl = new System.Net.Http.Headers.CacheControlHeaderValue { NoCache = true, NoStore = true };
        req.Headers.Pragma.ParseAdd("no-cache");
        using var resp = await client.SendAsync(req);
        resp.EnsureSuccessStatusCode();
        string json = await resp.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<UpdateManifest>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
               ?? throw new Exception("Manifest update tidak valid.");
    }

    static string ShortHash(string h) => h.Length <= 16 ? h.ToLowerInvariant() : h[..16].ToLowerInvariant() + "…";

    // Update portabel: backup config, download exe baru ke folder yang sama,
    // verifikasi sha256, rename exe lama, pasang exe baru, restart.
    // Gagal di tengah = rollback exe lama.
    public static async Task<string> ApplyUpdateAsync(UpdateManifest m)
    {
        if (m.Url == "") throw new Exception("Manifest tidak punya URL unduhan.");
        string exe = Environment.ProcessPath ?? throw new Exception("Path exe tidak diketahui.");
        string newPath = exe + ".new", oldPath = exe + ".old";
        using (var client = new HttpClient { Timeout = TimeSpan.FromMinutes(10) })
        {
            // Unduhan update berupa ZIP terkompresi (~60-70 MB) berisi exe
            // tanpa kompresi single-file (~155 MB): unduhan kecil, tapi exe
            // tetap format yang terbukti bisa dibuka sejak v0.1.2.
            // URL .exe langsung tetap didukung untuk manifest lama.
            var bytes = await client.GetByteArrayAsync(m.Url);
            if (m.Sha256 != "")
            {
                string hash = Convert.ToHexString(SHA256.HashData(bytes));
                if (!hash.Equals(m.Sha256, StringComparison.OrdinalIgnoreCase))
                    throw new Exception("sha256 update tidak cocok, update dibatalkan. Exe lama tidak disentuh.\n" +
                        $"Manifest: {ShortHash(m.Sha256)} · Unduhan: {ShortHash(hash)} ({bytes.Length} byte)\n" +
                        "Biasanya manifest/CDN belum sinkron dengan rilis; coba Cek Update lagi beberapa menit lagi.");
            }
            if (m.Url.Split('?')[0].EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
            {
                using var ms = new MemoryStream(bytes);
                using var zip = new ZipArchive(ms, ZipArchiveMode.Read);
                var entry = zip.Entries.FirstOrDefault(e =>
                    string.Equals(Path.GetFileName(e.FullName), "ProxyPanel-Beta.exe", StringComparison.OrdinalIgnoreCase))
                    ?? throw new Exception("Zip update tidak berisi ProxyPanel-Beta.exe, update dibatalkan. Exe lama tidak disentuh.");
                using var src = entry.Open();
                using var dst = File.Create(newPath);
                await src.CopyToAsync(dst);
            }
            else
            {
                await File.WriteAllBytesAsync(newPath, bytes);
            }
        }
        // backup konfigurasi dulu
        if (File.Exists(ConfigPath))
            File.Copy(ConfigPath, Path.Combine(BaseDir, $"proxy-panel-backup-sebelum-update-{DateTime.Now:yyyyMMdd-HHmmss}.json"), true);
        StopGost();
        try
        {
            if (File.Exists(oldPath)) File.Delete(oldPath);
            File.Move(exe, oldPath);          // exe berjalan boleh di-rename di Windows
            File.Move(newPath, exe);
        }
        catch (Exception ex)
        {
            try { if (!File.Exists(exe) && File.Exists(oldPath)) File.Move(oldPath, exe); } catch { }
            try { if (File.Exists(newPath)) File.Delete(newPath); } catch { }
            throw new Exception("Gagal memasang exe baru, rollback ke versi lama. Detail: " + ex.Message);
        }
        Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = BaseDir, UseShellExecute = true });
        return $"Update ke v{m.Version} terpasang. Aplikasi restart, konfigurasi dan port tetap.";
    }
}


public static class Program
{
    [STAThread]
    public static void Main()
    {
        string stage = "mulai";
        try
        {
            Store.StartupLog($"=== Proxy Panel Beta v{Store.AppVersion} startup ===");
            AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            {
                if (e.ExceptionObject is Exception ex) Store.StartupLogError("appdomain-unhandled", ex);
            };
            System.Threading.Tasks.TaskScheduler.UnobservedTaskException += (_, e) =>
            {
                Store.StartupLogError("task-unobserved", e.Exception);
                e.SetObserved();
            };

            stage = "baca-config";
            Store.StartupLog("tahap: baca konfigurasi proxy-panel.json");
            Store.Load();
            if (Store.StartupWarning != "") Store.StartupLog("peringatan: konfigurasi rusak, sudah dibackup, jalan dengan dummy");

            stage = "tulis-gost-yaml";
            Store.StartupLog("tahap: tulis gost.yaml");
            Store.WriteGostYaml();

            stage = "buat-aplikasi-wpf";
            Store.StartupLog("tahap: buat Application WPF");
            var app = new System.Windows.Application();
            app.DispatcherUnhandledException += (_, e) =>
            {
                Store.StartupLogError("dispatcher-unhandled", e.Exception);
                try
                {
                    System.Windows.MessageBox.Show(
                        "Proxy Panel mengalami error dan harus ditutup.\n\n" +
                        "Ringkasan: " + e.Exception.Message + "\n\n" +
                        "Detail lengkap ada di startup.log di folder aplikasi:\n" + Store.StartupLogPath,
                        "Proxy Panel Beta — Error", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                } catch { }
                e.Handled = true;
                app.Shutdown(1);
            };

            stage = "buat-jendela-utama";
            Store.StartupLog("tahap: buat jendela utama (MainWindow)");
            var window = new MainWindow();

            stage = "tampilkan-jendela";
            Store.StartupLog("tahap: tampilkan jendela utama");
            app.Run(window);
            Store.StartupLog("aplikasi ditutup normal");
        }
        catch (Exception ex)
        {
            Store.StartupLogError(stage, ex);
            try
            {
                System.Windows.MessageBox.Show(
                    "Proxy Panel gagal dibuka pada tahap: " + stage + ".\n\n" +
                    "Ringkasan error: " + ex.Message + "\n\n" +
                    "Detail lengkap ada di startup.log di folder aplikasi:\n" + Store.StartupLogPath + "\n\n" +
                    "Kirim file startup.log itu untuk diagnosis. Konfigurasi dan kredensial Anda tidak dihapus.",
                    "Proxy Panel Beta — Gagal dibuka", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }
            catch { /* MessageBox pun gagal: startup.log tetap jadi bukti */ }
        }
    }
}
