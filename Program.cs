using System.IO;
using System.Net.Http;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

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
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";  // rahasia
    public string LastIp { get; set; } = "";
    public string LastCity { get; set; } = "";
    public string LastCountry { get; set; } = "";
    public string LastCheck { get; set; } = "";
    public bool IpChanged { get; set; }
    public string Status { get; set; } = "Belum dites";
    [JsonIgnore] public bool HasSecret => Kind == "ur" ? AuthUrl != "" : Password != "";
}

public class AppSettings
{
    public string UpdateUrl { get; set; } = "";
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
    public const string AppVersion = "0.1.3";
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
            // Config lama v0.1.0/v0.1.1 tetap terbaca; field yang hilang diisi aman.
            Config.Settings ??= new AppSettings();
            Config.Proxies ??= new List<ProxyEntry>();
            foreach (var e in Config.Proxies)
            {
                e.Kind ??= "ur"; e.Name ??= ""; e.City ??= ""; e.Timezone ??= "";
                e.AuthUrl ??= ""; e.Host ??= ""; e.Username ??= ""; e.Password ??= "";
                e.LastIp ??= ""; e.LastCity ??= ""; e.LastCountry ??= "";
                e.LastCheck ??= ""; e.Status ??= "Belum dites";
            }
            if (Config.Settings.MonitorMinutes < 1) Config.Settings.MonitorMinutes = 15;
            Config.Settings.UpdateUrl ??= "";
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

    public static void Save()
    {
        var tmp = ConfigPath + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(Config, JsonOpt));
        File.Move(tmp, ConfigPath, true);
        WriteGostYaml();
    }

    static string Q(string s) => JsonSerializer.Serialize(s);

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
            if (p.Kind == "ur")
            {
                if (string.IsNullOrWhiteSpace(p.AuthUrl)) { sb.AppendLine($"  # {p.Name} (port {p.Port}) dilewati: HTTPS Proxy URL belum diisi"); continue; }
                if (!Uri.TryCreate(p.AuthUrl.Trim(), UriKind.Absolute, out var u) || u.Host == "")
                { sb.AppendLine($"  # {p.Name} (port {p.Port}) dilewati: URL tidak valid"); continue; }
                string addr = u.IsDefaultPort ? $"{u.Host}:443" : $"{u.Host}:{u.Port}";
                body = $"  - name: {chain}\n    hops:\n      - name: h1\n        nodes:\n          - name: n1\n            addr: {Q(addr)}\n            connector:\n              type: http\n            dialer:\n              type: tls\n";
            }
            else
            {
                if (string.IsNullOrWhiteSpace(p.Host) || string.IsNullOrWhiteSpace(p.Username))
                { sb.AppendLine($"  # {p.Name} (port {p.Port}) dilewati: host/username belum diisi"); continue; }
                string pw = maskSecrets ? "********" : p.Password;
                body = $"  - name: {chain}\n    hops:\n      - name: h1\n        nodes:\n          - name: n1\n            addr: {Q(p.Host.Trim())}\n            connector:\n              type: http\n              auth:\n                username: {Q(p.Username)}\n                password: {Q(pw)}\n            dialer:\n              type: tcp\n";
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

    public static string StartGost()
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
        Thread.Sleep(700);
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

    public static bool PortListening(int port)
    {
        try
        {
            using var c = new TcpClient();
            var ar = c.BeginConnect("127.0.0.1", port, null, null);
            if (!ar.AsyncWaitHandle.WaitOne(300)) return false;
            c.EndConnect(ar); // melempar bila koneksi ditolak
            return c.Connected;
        }
        catch { return false; }
    }

    public static async Task<string> TestProxyAsync(ProxyEntry p)
    {
        // Pesan sebab yang jelas dalam Bahasa Indonesia, bukan error mentah .NET.
        bool configured = p.Kind == "ur" ? !string.IsNullOrWhiteSpace(p.AuthUrl)
            : !string.IsNullOrWhiteSpace(p.Host) && !string.IsNullOrWhiteSpace(p.Username) && !string.IsNullOrWhiteSpace(p.Password);
        if (!configured)
        {
            p.Status = "Belum diisi";
            p.LastCheck = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            Save();
            return p.Kind == "ur"
                ? $"{p.Name} (port {p.Port}): belum bisa dites karena HTTPS Proxy URL URnetwork belum diisi.\nLangkah berikutnya: klik Edit pada baris ini, tempel HTTPS Proxy URL, Simpan, lalu Start/Restart GOST dan Test IP lagi."
                : $"{p.Name} (port {p.Port}): belum bisa dites karena host/username/password proxy belum lengkap diisi.\nLangkah berikutnya: klik Edit pada baris ini, lengkapi host, username, dan password, Simpan, lalu Start/Restart GOST dan Test IP lagi.";
        }
        if (!PortListening(p.Port))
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
            string csv = await client.GetStringAsync("http://ip-api.com/csv?fields=query,countryCode,city,timezone");
            var parts = csv.Trim().Split(',');
            if (parts.Length < 4) throw new Exception("jawaban ip-api tidak terbaca");
            string ip = parts[0], cc = parts[1], city = parts[2], tz = parts[3];
            p.IpChanged = p.LastIp != "" && p.LastIp != ip;
            p.LastIp = ip; p.LastCountry = cc; p.LastCity = city;
            if (tz != "") p.Timezone = tz;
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
        else if (p.Port < 7900 || p.Port > 7999) return "Port provider harus 79xx (7900-7999).";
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
        if (url == "") throw new Exception("URL manifest update belum diatur di Pengaturan.");
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        string json = await client.GetStringAsync(url);
        return JsonSerializer.Deserialize<UpdateManifest>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
               ?? throw new Exception("Manifest update tidak valid.");
    }

    // Update portabel: backup config, download exe baru ke folder yang sama,
    // verifikasi sha256, rename exe lama, pasang exe baru, restart.
    // Gagal di tengah = rollback exe lama.
    public static async Task<string> ApplyUpdateAsync(UpdateManifest m)
    {
        if (m.Url == "") throw new Exception("Manifest tidak punya URL unduhan.");
        string exe = Environment.ProcessPath ?? throw new Exception("Path exe tidak diketahui.");
        string newPath = exe + ".new", oldPath = exe + ".old";
        using (var client = new HttpClient { Timeout = TimeSpan.FromMinutes(5) })
        {
            var bytes = await client.GetByteArrayAsync(m.Url);
            if (m.Sha256 != "")
            {
                string hash = Convert.ToHexString(SHA256.HashData(bytes));
                if (!hash.Equals(m.Sha256, StringComparison.OrdinalIgnoreCase))
                    throw new Exception("sha256 update tidak cocok, update dibatalkan. Exe lama tidak disentuh.");
            }
            await File.WriteAllBytesAsync(newPath, bytes);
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
