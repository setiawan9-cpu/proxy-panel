using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

namespace ProxyPanel;

// Bahasa desain satu untuk semua panel: gelap modern seperti demo.
// Dashboard, URnetwork 78xx, Username/Password 79xx, Pengaturan,
// form Tambah/Edit, dialog, About, Change Log — tidak ada gaya jadul tertinggal.
public static class Theme
{
    public static readonly Brush Bg = Hex("#0F172A");
    public static readonly Brush Sidebar = Hex("#0B1220");
    public static readonly Brush Panel = Hex("#16213B");
    public static readonly Brush Panel2 = Hex("#1B2A4A");
    public static readonly Brush Border = Hex("#26365C");
    public static readonly Brush Text = Hex("#E8EEF9");
    public static readonly Brush Muted = Hex("#93A4C4");
    public static readonly Brush Accent = Hex("#3B82F6");
    public static readonly Brush AccentSoft = Hex("#1D3A6E");
    public static readonly Brush Green = Hex("#22C55E");
    public static readonly Brush GreenSoft = Hex("#12351F");
    public static readonly Brush Yellow = Hex("#EAB308");
    public static readonly Brush YellowSoft = Hex("#3A2F10");
    public static readonly Brush Red = Hex("#F87171");
    public static readonly Brush RedSoft = Hex("#3D1A1A");
    public static readonly Brush InputBg = Hex("#0E1830");
    public static Brush Hex(string h) => new SolidColorBrush((Color)ColorConverter.ConvertFromString(h));

    public static TextBlock T(string text, double size = 13, bool bold = false, Brush? color = null, bool wrap = true) => new()
    {
        Text = text, FontSize = size, FontFamily = new FontFamily("Segoe UI"),
        FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
        Foreground = color ?? Text, TextWrapping = wrap ? TextWrapping.Wrap : TextWrapping.NoWrap,
    };

    public static Border Card(UIElement child, Brush? bg = null, Thickness? margin = null) => new()
    {
        Background = bg ?? Panel, BorderBrush = Border, BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(14), Padding = new Thickness(16),
        Margin = margin ?? new Thickness(0), Child = child,
    };

    public static Button Btn(string text, RoutedEventHandler onClick, bool primary = false, bool danger = false)
    {
        var b = new Button
        {
            Content = text, FontFamily = new FontFamily("Segoe UI"), FontSize = 13,
            FontWeight = FontWeights.SemiBold, Cursor = Cursors.Hand,
            Foreground = primary || danger ? Brushes.White : Text,
            Background = primary ? Accent : danger ? Hex("#B91C1C") : Panel2,
            BorderBrush = primary ? Accent : Border, BorderThickness = new Thickness(1),
            Padding = new Thickness(14, 8, 14, 8), Margin = new Thickness(0, 0, 8, 8),
        };
        b.Template = RoundedTemplate();
        b.Click += onClick;
        return b;
    }

    static ControlTemplate RoundedTemplate()
    {
        var xaml = """
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                         xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                         TargetType="Button">
          <Border x:Name="bd" Background="{TemplateBinding Background}"
                  BorderBrush="{TemplateBinding BorderBrush}"
                  BorderThickness="{TemplateBinding BorderThickness}"
                  CornerRadius="10" Padding="{TemplateBinding Padding}">
            <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property="IsMouseOver" Value="True">
              <Setter TargetName="bd" Property="Opacity" Value="0.85"/>
            </Trigger>
            <Trigger Property="IsEnabled" Value="False">
              <Setter TargetName="bd" Property="Opacity" Value="0.4"/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
        """;
        return (ControlTemplate)System.Windows.Markup.XamlReader.Parse(xaml);
    }

    public static TextBox Input(string text = "", bool readOnly = false, bool mono = false) => new()
    {
        Text = text, IsReadOnly = readOnly, FontSize = 13,
        FontFamily = new FontFamily(mono ? "Consolas" : "Segoe UI"),
        Foreground = Text, Background = InputBg, BorderBrush = Border,
        BorderThickness = new Thickness(1), Padding = new Thickness(10, 8, 10, 8),
        CaretBrush = Text, Margin = new Thickness(0, 4, 0, 10),
    };

    public static Border Pill(string text, Brush fg, Brush bg) => new()
    {
        // Pill ringkas tinggi normal: VerticalAlignment Center supaya tidak
        // meregang setinggi baris list (penyebab oval besar di v0.1.2).
        Background = bg, CornerRadius = new CornerRadius(8),
        Padding = new Thickness(8, 2, 8, 2), HorizontalAlignment = HorizontalAlignment.Left,
        VerticalAlignment = VerticalAlignment.Center,
        Child = T(text, 11.5, true, fg, false),
    };
}

// Dialog gelap modern pengganti MessageBox jadul, untuk semua konfirmasi/error/Test IP.
public class MsgDialog : Window
{
    public bool Result { get; private set; }
    public MsgDialog(string title, string message, bool confirm = false)
    {
        Title = title; Width = 520; SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Theme.Bg; ResizeMode = ResizeMode.NoResize;
        var stack = new StackPanel { Margin = new Thickness(22) };
        stack.Children.Add(Theme.T(title, 17, true));
        stack.Children.Add(new Border { Height = 10 });
        stack.Children.Add(Theme.T(message, 13, false, Theme.Muted));
        stack.Children.Add(new Border { Height = 18 });
        var bar = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        if (confirm)
        {
            bar.Children.Add(Theme.Btn("Batal", (_, _) => { Result = false; Close(); }));
            bar.Children.Add(Theme.Btn("Ya, lanjutkan", (_, _) => { Result = true; Close(); }, primary: true));
        }
        else
        {
            bar.Children.Add(Theme.Btn("OK", (_, _) => { Result = true; Close(); }, primary: true));
        }
        stack.Children.Add(bar);
        Content = stack;
    }
    public static void Show(Window owner, string title, string message) =>
        new MsgDialog(title, message) { Owner = owner }.ShowDialog();
    public static bool Confirm(Window owner, string title, string message)
    {
        var d = new MsgDialog(title, message, confirm: true) { Owner = owner };
        d.ShowDialog();
        return d.Result;
    }
}

public class MainWindow : Window
{
    readonly Dictionary<string, UIElement> pages = new();
    readonly Dictionary<string, Button> navBtns = new();
    readonly TextBlock headerStatus = Theme.T("", 13, true);
    readonly TextBlock headerVersion = Theme.T("", 12, false, Theme.Muted);
    readonly WrapPanel dashCards = new();
    readonly TextBox txtYaml = Theme.Input("", readOnly: true, mono: true);
    readonly StackPanel rowsUr = new(), rowsProv = new();
    readonly TextBox txtUpdateUrl = Theme.Input();
    readonly CheckBox chkAuto = new() { Content = "Update otomatis", Foreground = Theme.Text, FontSize = 13, Margin = new Thickness(0, 2, 0, 10) };
    readonly TextBox txtMonitor = Theme.Input("15");
    readonly TextBlock lblUpdateStatus = Theme.T("", 13, false, Theme.Muted);
    readonly Button btnApplyUpdate;
    ProxyEntry? selUr, selProv;
    UpdateManifest? pendingManifest;
    readonly DispatcherTimer monitorTimer = new() { Interval = TimeSpan.FromMinutes(1) };
    DateTime lastAutoTest = DateTime.Now;

    public MainWindow()
    {
        Title = $"Proxy Panel Beta v{Store.AppVersion} (Portabel)";
        Width = 1180; Height = 760; MinWidth = 860; MinHeight = 560;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = Theme.Bg;
        btnApplyUpdate = Theme.Btn("Update Sekarang", async (_, _) => await ApplyUpdateAsync(), primary: true);
        btnApplyUpdate.IsEnabled = false;

        var root = new Grid();
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(256) });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        root.Children.Add(Sidebar());
        var right = new Grid();
        right.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        right.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        right.Children.Add(Header());
        var content = new Grid { Margin = new Thickness(20, 6, 20, 20) };
        pages["dash"] = DashboardPage();
        pages["ur"] = ProxyPage("ur", rowsUr);
        pages["prov"] = ProxyPage("provider", rowsProv);
        pages["set"] = SettingsPage();
        foreach (var p in pages.Values) content.Children.Add(p);
        Grid.SetRow(content, 1);
        right.Children.Add(content);
        Grid.SetColumn(right, 1);
        root.Children.Add(right);
        Content = root;

        monitorTimer.Tick += async (_, _) =>
        {
            if (!Store.GostRunning) return;
            if ((DateTime.Now - lastAutoTest).TotalMinutes < Store.Config.Settings.MonitorMinutes) return;
            lastAutoTest = DateTime.Now;
            foreach (var p in Store.Config.Proxies.Where(p => p.HasSecret || p.Host != ""))
                await Store.TestProxyAsync(p);
            RefreshAll();
        };
        monitorTimer.Start();
        Closing += (_, _) => Store.StopGost();
        ShowPage("dash");
        // Refresh berat (cek 20 port + pratinjau yaml) SETELAH jendela tampil,
        // supaya constructor tidak menahan jendela dan aplikasi terlihat mati.
        Loaded += (_, _) =>
        {
            Store.StartupLog("jendela utama tampil, mulai refresh awal");
            try { RefreshAll(); Store.StartupLog("refresh awal selesai"); }
            catch (Exception ex)
            {
                Store.StartupLogError("refresh-awal", ex);
                MsgDialog.Show(this, "Proxy Panel — Error",
                    "Jendela terbuka tapi refresh awal gagal: " + ex.Message +
                    "\nDetail ada di startup.log di folder aplikasi.");
            }
            if (Store.StartupWarning != "")
                MsgDialog.Show(this, "Konfigurasi bermasalah", Store.StartupWarning);
        };
    }

    UIElement Sidebar()
    {
        var panel = new StackPanel { Background = Theme.Sidebar, Margin = new Thickness(0) };
        var brand = new StackPanel { Margin = new Thickness(20, 22, 20, 18) };
        brand.Children.Add(Theme.T("Proxy Panel", 21, true));
        brand.Children.Add(Theme.T($"Beta v{Store.AppVersion} · Portabel", 12, false, Theme.Yellow));
        panel.Children.Add(brand);
        foreach (var (key, label) in new[]
        {
            ("dash", "▦  Dashboard"), ("ur", "⬢  URnetwork 78xx"),
            ("prov", "⬣  Username/Password 79xx"), ("set", "⚙  Pengaturan"),
        })
        {
            var b = new Button
            {
                Content = label, HorizontalContentAlignment = HorizontalAlignment.Left,
                FontFamily = new FontFamily("Segoe UI"), FontSize = 13,
                Foreground = Theme.Muted, Background = Brushes.Transparent,
                BorderThickness = new Thickness(0), Padding = new Thickness(14, 11, 14, 11),
                Margin = new Thickness(12, 2, 12, 2), Cursor = Cursors.Hand,
            };
            b.Template = NavTemplate();
            b.Click += (_, _) => ShowPage(key);
            navBtns[key] = b;
            panel.Children.Add(b);
        }
        var foot = new StackPanel { Margin = new Thickness(20, 24, 20, 20) };
        foot.Children.Add(Theme.T("Satu akun = satu port lokal.\nSwitcher/browser pakai\nhttp://127.0.0.1:port\ntanpa password.", 12, false, Theme.Muted));
        panel.Children.Add(foot);
        return new Border { Background = Theme.Sidebar, BorderBrush = Theme.Border, BorderThickness = new Thickness(0, 0, 1, 0), Child = panel };
    }

    static ControlTemplate NavTemplate()
    {
        var xaml = """
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                         xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                         TargetType="Button">
          <Border x:Name="bd" Background="{TemplateBinding Background}" CornerRadius="10"
                  Padding="{TemplateBinding Padding}">
            <ContentPresenter HorizontalAlignment="Left" VerticalAlignment="Center"/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property="IsMouseOver" Value="True">
              <Setter TargetName="bd" Property="Background" Value="#16213B"/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
        """;
        return (ControlTemplate)System.Windows.Markup.XamlReader.Parse(xaml);
    }

    UIElement Header()
    {
        var grid = new Grid { Margin = new Thickness(20, 16, 20, 8) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var left = new StackPanel();
        left.Children.Add(Theme.T("Kelola proxy per akun, satu port satu IP", 15, true));
        left.Children.Add(headerVersion);
        grid.Children.Add(left);
        var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        right.Children.Add(headerStatus);
        Grid.SetColumn(right, 1);
        grid.Children.Add(right);
        return grid;
    }

    void ShowPage(string key)
    {
        foreach (var kv in pages) kv.Value.Visibility = kv.Key == key ? Visibility.Visible : Visibility.Collapsed;
        foreach (var kv in navBtns)
        {
            bool active = kv.Key == key;
            kv.Value.Background = active ? Theme.AccentSoft : Brushes.Transparent;
            kv.Value.Foreground = active ? Theme.Text : Theme.Muted;
            kv.Value.FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal;
        }
    }

    // ---------- Dashboard ----------
    UIElement DashboardPage()
    {
        // Sidebar + header + kartu + tombol tetap diam; yang mengisi sisa
        // ruang dan scroll sendiri hanya pratinjau gost.yaml.
        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        grid.Children.Add(dashCards);
        var bar = new WrapPanel { Margin = new Thickness(0, 14, 0, 6) };
        bar.Children.Add(Theme.Btn("▶  Start GOST", (_, _) => { MsgDialog.Show(this, "GOST", Store.StartGost()); RefreshAll(); }, primary: true));
        bar.Children.Add(Theme.Btn("■  Stop GOST", (_, _) => { Store.StopGost(); RefreshAll(); }));
        bar.Children.Add(Theme.Btn("↻  Restart GOST", (_, _) => { Store.StopGost(); System.Threading.Thread.Sleep(400); MsgDialog.Show(this, "GOST", Store.StartGost()); RefreshAll(); }));
        bar.Children.Add(Theme.Btn("Test semua IP", async (_, _) => await TestAllAsync()));
        bar.Children.Add(Theme.Btn("Refresh", (_, _) => RefreshAll()));
        Grid.SetRow(bar, 1);
        grid.Children.Add(bar);
        var note = new StackPanel();
        note.Children.Add(Theme.T($"Beta v{Store.AppVersion} — data awal dummy, kredensial kosong. Isi dulu 1–2 proxy tes, jangan langsung proxy utama.", 13, false, Theme.Muted));
        note.Children.Add(Theme.T("Portabel: semua file (exe, gost.exe, proxy-panel.json, gost.yaml, backup, log) di folder aplikasi ini. Tanpa installer, tanpa registry, tanpa AppData. proxy-panel.json dan gost.yaml berisi kredensial: simpan privat, jangan dibagikan.", 13, false, Theme.Muted));
        var noteCard = Theme.Card(note, margin: new Thickness(0, 6, 0, 14));
        Grid.SetRow(noteCard, 2);
        grid.Children.Add(noteCard);
        var yamlGrid = new Grid();
        yamlGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        yamlGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        yamlGrid.Children.Add(Theme.T("Pratinjau gost.yaml (password disamarkan)", 13, true));
        txtYaml.MinHeight = 100;
        txtYaml.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        txtYaml.HorizontalScrollBarVisibility = ScrollBarVisibility.Auto;
        txtYaml.TextWrapping = TextWrapping.NoWrap;
        Grid.SetRow(txtYaml, 1);
        yamlGrid.Children.Add(txtYaml);
        var yamlCard = Theme.Card(yamlGrid);
        Grid.SetRow(yamlCard, 3);
        grid.Children.Add(yamlCard);
        return grid;
    }

    Border DashCard(string label, string value, string note, Brush accent, Brush soft)
    {
        var s = new StackPanel { Width = 196 };
        s.Children.Add(Theme.T(label, 12, true, Theme.Muted));
        s.Children.Add(Theme.T(value, 24, true, accent));
        s.Children.Add(Theme.T(note, 12, false, Theme.Muted));
        return Theme.Card(s, soft, new Thickness(0, 0, 12, 8));
    }

    // ---------- Tabel proxy 78xx / 79xx ----------
    UIElement ProxyPage(string kind, StackPanel rows)
    {
        bool isUr = kind == "ur";
        // Judul, keterangan, tombol, dan header kolom TETAP DIAM.
        // Yang scroll hanya daftar/list proxy di baris terakhir (Star).
        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        grid.Children.Add(Theme.T(isUr ? "URnetwork Auth Client" : "Proxy Username/Password", 18, true));
        var desc = Theme.T(isUr
            ? "Satu Auth Client = satu port 78xx = satu akun. IP residential tidak bisa dikunci mutlak; aplikasi menandai kalau IP berubah."
            : "Kredensial upstream disimpan lokal. Ke Muse Switcher/multi-browser cukup http://127.0.0.1:79xx tanpa password.",
            13, false, Theme.Muted);
        Grid.SetRow(desc, 1);
        grid.Children.Add(desc);
        var bar = new WrapPanel { Margin = new Thickness(0, 12, 0, 10) };
        bar.Children.Add(Theme.Btn(isUr ? "+ Tambah Auth Client" : "+ Tambah Proxy", (_, _) => EditProxy(kind, null), primary: true));
        bar.Children.Add(Theme.Btn("Edit", (_, _) => { var p = Selected(kind); if (p != null) EditProxy(kind, p); else MsgDialog.Show(this, "Edit", "Pilih dulu satu baris proxy."); }));
        bar.Children.Add(Theme.Btn("Hapus", (_, _) => DeleteProxy(kind)));
        bar.Children.Add(Theme.Btn("Test IP", async (_, _) =>
        {
            var p = Selected(kind);
            if (p == null) { MsgDialog.Show(this, "Test IP", "Pilih dulu satu baris proxy."); return; }
            MsgDialog.Show(this, "Test IP", await Store.TestProxyAsync(p));
            RefreshAll();
        }));
        Grid.SetRow(bar, 2);
        grid.Children.Add(bar);
        var table = new Grid();
        table.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        table.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        table.Children.Add(RowHeader());
        var listScroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = rows,
        };
        Grid.SetRow(listScroll, 1);
        table.Children.Add(listScroll);
        var tableCard = Theme.Card(table);
        Grid.SetRow(tableCard, 3);
        grid.Children.Add(tableCard);
        return grid;
    }

    static Grid Cols()
    {
        var g = new Grid();
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.4, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.55, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.2, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.7, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.8, GridUnitType.Star) });
        return g;
    }

    UIElement RowHeader()
    {
        var g = Cols();
        string[] heads = { "Nama / akun", "Port", "IP keluar", "Kota / Timezone", "Status" };
        for (int i = 0; i < heads.Length; i++)
        {
            var t = Theme.T(heads[i].ToUpperInvariant(), 11, true, Theme.Muted, false);
            Grid.SetColumn(t, i);
            g.Children.Add(t);
        }
        return new Border { Padding = new Thickness(12, 4, 12, 10), Child = g };
    }

    void FillRows(StackPanel rows, string kind)
    {
        rows.Children.Clear();
        foreach (var p in Store.Config.Proxies.Where(x => x.Kind == kind).OrderBy(x => x.Port))
        {
            bool selected = Selected(kind)?.Id == p.Id;
            var g = Cols();
            void Cell(int col, FrameworkElement el) { el.VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(el, col); g.Children.Add(el); }
            Cell(0, Theme.T(p.Name + (p.HasSecret ? "" : " (belum diisi)"), 13, true));
            Cell(1, Theme.Pill(p.Port.ToString(), Theme.Text, Theme.Panel2));
            Cell(2, Theme.T(p.LastIp == "" ? "—" : $"{p.LastIp} · {p.LastCountry} · {p.LastCity}", 13));
            Cell(3, Theme.T($"{p.City} · {p.Timezone}", 13, false, Theme.Muted));
            bool open = Store.PortListening(p.Port);
            string status = p.Status + (p.IpChanged ? " · ⚠ IP BERUBAH" : "") +
                            (open ? " · port terbuka" : " · port tertutup") +
                            (p.LastCheck != "" ? $" · {p.LastCheck}" : "");
            Brush fg = p.IpChanged ? Theme.Red : p.Status == "Aktif" && open ? Theme.Green
                : p.Status.StartsWith("Gagal") ? Theme.Red : Theme.Yellow;
            Brush bg = p.IpChanged || p.Status.StartsWith("Gagal") ? Theme.RedSoft
                : p.Status == "Aktif" && open ? Theme.GreenSoft : Theme.YellowSoft;
            Cell(4, Theme.Pill(status, fg, bg));
            var row = new Border
            {
                Background = selected ? Theme.AccentSoft : Brushes.Transparent,
                BorderBrush = Theme.Border, BorderThickness = new Thickness(0, 1, 0, 0),
                CornerRadius = new CornerRadius(8), Padding = new Thickness(12, 7, 12, 7),
                Cursor = Cursors.Hand, Child = g,
            };
            var entry = p;
            row.MouseLeftButtonUp += (_, _) =>
            {
                if (kind == "ur") selUr = entry; else selProv = entry;
                RefreshAll();
            };
            rows.Children.Add(row);
        }
    }

    ProxyEntry? Selected(string kind) => kind == "ur" ? selUr : selProv;

    // ---------- Pengaturan ----------
    UIElement SettingsPage()
    {
        var stack = new StackPanel();
        var top = new Grid { Margin = new Thickness(0, 12, 0, 12) };
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var u = new StackPanel();
        u.Children.Add(Theme.T($"Update aplikasi · versi sekarang Beta v{Store.AppVersion}", 15, true));
        u.Children.Add(Theme.T("Update tanpa download manual: cek manifest, tampilkan versi baru + Change Log, klik Update Sekarang, backup konfigurasi, ganti exe di folder portabel ini, restart. Gagal = rollback exe lama.", 13, false, Theme.Muted));
        u.Children.Add(Theme.T("URL manifest update (JSON)", 12, true, Theme.Muted));
        u.Children.Add(txtUpdateUrl);
        u.Children.Add(chkAuto);
        var uBar = new WrapPanel();
        uBar.Children.Add(Theme.Btn("Simpan pengaturan", (_, _) => { SaveSettings(); MsgDialog.Show(this, "Pengaturan", "Pengaturan tersimpan."); }));
        uBar.Children.Add(Theme.Btn("Cek Update", async (_, _) => await CheckUpdateAsync()));
        uBar.Children.Add(btnApplyUpdate);
        u.Children.Add(uBar);
        u.Children.Add(lblUpdateStatus);
        var updateCard = Theme.Card(u, margin: new Thickness(0, 0, 12, 0));
        top.Children.Add(updateCard);

        var right = new StackPanel();
        var m = new StackPanel();
        m.Children.Add(Theme.T("Pemantauan IP", 15, true));
        m.Children.Add(Theme.T("Saat GOST jalan, test ulang proxy terisi berkala dan tandai IP berubah.", 13, false, Theme.Muted));
        m.Children.Add(Theme.T("Interval cek (menit)", 12, true, Theme.Muted));
        txtMonitor.Width = 120; txtMonitor.HorizontalAlignment = HorizontalAlignment.Left;
        m.Children.Add(txtMonitor);
        m.Children.Add(Theme.Btn("Simpan pengaturan", (_, _) => { SaveSettings(); MsgDialog.Show(this, "Pengaturan", "Pengaturan tersimpan."); }));
        right.Children.Add(Theme.Card(m, margin: new Thickness(0, 0, 0, 12)));
        var bk = new StackPanel();
        bk.Children.Add(Theme.T("Backup", 15, true));
        bk.Children.Add(Theme.T("File backup berisi kredensial proxy. Simpan privat, jangan kirim ke siapa pun.", 13, false, Theme.Muted));
        var bkBar = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        bkBar.Children.Add(Theme.Btn("Export backup", (_, _) => ExportBackup()));
        bkBar.Children.Add(Theme.Btn("Import backup", (_, _) => ImportBackup()));
        bk.Children.Add(bkBar);
        right.Children.Add(Theme.Card(bk));
        Grid.SetColumn(right, 1);
        top.Children.Add(right);
        stack.Children.Add(top);

        var bottom = new Grid();
        bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var about = new StackPanel();
        about.Children.Add(Theme.T("About", 15, true));
        about.Children.Add(Theme.T(
            $"Proxy Panel Beta v{Store.AppVersion} (Portabel)\n\n" +
            "Mengelola URnetwork Auth Client (78xx) dan proxy username/password (79xx) lewat GOST lokal untuk Muse Switcher dan multi-browser.\n\n" +
            "Tanpa installer, tanpa registry, tanpa AppData. Semua file di folder aplikasi. Folder dipindah = aplikasi ikut pindah utuh.\n\n" +
            "Folder aplikasi: " + Store.BaseDir, 13, false, Theme.Muted));
        bottom.Children.Add(Theme.Card(about, margin: new Thickness(0, 0, 12, 0)));
        var log = new StackPanel();
        log.Children.Add(Theme.T("Change Log", 15, true));
        log.Children.Add(Theme.T(
            "v0.1.3 — Scroll hanya list-nya:\n" +
            "• Panel 78xx/79xx: judul, tombol, header kolom tetap diam, yang scroll hanya daftar proxy\n" +
            "• Dashboard/Pengaturan: sidebar dan header tetap, konten panjang saja yang scroll\n" +
            "• Label sidebar Username/Password 79xx utuh tidak kepotong\n" +
            "• Pill status dan port ringkas, baris list rapat\n\n" +
            "v0.1.2 — Perbaikan aplikasi tidak bisa dibuka (mati diam-diam):\n" +
            "• Seluruh startup dibungkus pencatatan: tahap + error lengkap ke startup.log\n" +
            "• Kalau gagal dibuka, muncul pesan Bahasa Indonesia + lokasi startup.log\n" +
            "• Publish single-file lebih kompatibel (tanpa kompresi, ekstrak penuh)\n" +
            "• Config lama tetap terbaca; config rusak dibackup, tidak dihapus\n\n" +
            "v0.1.1 — Redesain UI gelap modern menyeluruh semua panel:\n" +
            "• Sidebar navigasi, header ringkas, kartu Dashboard berwarna\n" +
            "• Tabel 78xx/79xx bersih, status berwarna, teks tidak nempel\n" +
            "• Pengaturan, form Tambah/Edit, dialog, About + Change Log satu bahasa desain\n" +
            "• Pesan gagal Test IP Bahasa Indonesia dengan langkah berikutnya\n\n" +
            "v0.1.0 — Beta pertama (aplikasi Windows native portabel):\n" +
            "• CRUD URnetwork 78xx + provider 79xx\n" +
            "• Generate gost.yaml, Start/Stop/Restart GOST\n" +
            "• Test IP/kota/timezone + penanda IP berubah\n" +
            "• Backup/import, pemantauan IP, update dari manifest", 13, false, Theme.Muted));
        var logCard = Theme.Card(log);
        Grid.SetColumn(logCard, 1);
        bottom.Children.Add(logCard);
        stack.Children.Add(bottom);
        // Judul Pengaturan tetap diam; konten panjang di bawahnya saja scroll.
        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        grid.Children.Add(Theme.T("Pengaturan", 18, true));
        var scroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = stack,
        };
        Grid.SetRow(scroll, 1);
        grid.Children.Add(scroll);
        return grid;
    }

    void RefreshAll()
    {
        var ur = Store.Config.Proxies.Where(p => p.Kind == "ur").ToList();
        var prov = Store.Config.Proxies.Where(p => p.Kind == "provider").ToList();
        var changed = Store.Config.Proxies.Where(p => p.IpChanged).ToList();
        headerStatus.Text = Store.GostRunning ? "● GOST AKTIF" : "● GOST MATI";
        headerStatus.Foreground = Store.GostRunning ? Theme.Green : Theme.Red;
        headerVersion.Text = $"Beta v{Store.AppVersion} · Portabel · update via tombol di Pengaturan";
        dashCards.Children.Clear();
        dashCards.Children.Add(DashCard("GOST", Store.GostRunning ? "AKTIF" : "MATI",
            Store.GostRunning ? "gost.exe jalan di folder aplikasi" : "klik Start GOST untuk menjalankan",
            Store.GostRunning ? Theme.Green : Theme.Red, Store.GostRunning ? Theme.GreenSoft : Theme.RedSoft));
        dashCards.Children.Add(DashCard("URNETWORK", $"{ur.Count} port", $"78xx · {ur.Count(p => p.HasSecret)} terisi", Theme.Accent, Theme.AccentSoft));
        dashCards.Children.Add(DashCard("USERNAME/PASSWORD", $"{prov.Count} port", $"79xx · {prov.Count(p => p.HasSecret)} terisi", Theme.Accent, Theme.AccentSoft));
        dashCards.Children.Add(DashCard("IP BERUBAH", changed.Count.ToString(),
            changed.Count == 0 ? "tidak ada IP yang berubah" : string.Join(", ", changed.Select(p => p.Name)),
            changed.Count == 0 ? Theme.Green : Theme.Yellow, changed.Count == 0 ? Theme.GreenSoft : Theme.YellowSoft));
        txtYaml.Text = Store.GenerateGostYaml(true);
        FillRows(rowsUr, "ur");
        FillRows(rowsProv, "provider");
        if (!txtUpdateUrl.IsFocused) txtUpdateUrl.Text = Store.Config.Settings.UpdateUrl;
        chkAuto.IsChecked = Store.Config.Settings.AutoUpdate;
        if (!txtMonitor.IsFocused) txtMonitor.Text = Store.Config.Settings.MonitorMinutes.ToString();
    }

    async Task TestAllAsync()
    {
        var results = new List<string>();
        foreach (var p in Store.Config.Proxies.OrderBy(x => x.Port))
            results.Add(await Store.TestProxyAsync(p));
        MsgDialog.Show(this, "Test semua IP", string.Join("\n\n", results));
        RefreshAll();
    }

    void EditProxy(string kind, ProxyEntry? existing)
    {
        var dlg = new EditProxyWindow(kind, existing) { Owner = this };
        if (dlg.ShowDialog() == true)
        {
            RefreshAll();
            MsgDialog.Show(this, "Proxy Panel", "Tersimpan. Restart GOST supaya perubahan dipakai.");
        }
    }

    void DeleteProxy(string kind)
    {
        var p = Selected(kind);
        if (p == null) { MsgDialog.Show(this, "Hapus", "Pilih dulu satu baris proxy."); return; }
        if (!MsgDialog.Confirm(this, "Konfirmasi hapus", $"Hapus {p.Name} (port {p.Port})?")) return;
        Store.Config.Proxies.Remove(p);
        if (kind == "ur") selUr = null; else selProv = null;
        Store.Save();
        RefreshAll();
    }

    void SaveSettings()
    {
        Store.Config.Settings.UpdateUrl = txtUpdateUrl.Text.Trim();
        Store.Config.Settings.AutoUpdate = chkAuto.IsChecked == true;
        Store.Config.Settings.MonitorMinutes = int.TryParse(txtMonitor.Text, out var m) ? Math.Clamp(m, 1, 1440) : 15;
        Store.Save();
    }

    async Task CheckUpdateAsync()
    {
        SaveSettings();
        try
        {
            var m = await Store.FetchManifestAsync();
            if (Store.NewerVersion(m.Version, Store.AppVersion))
            {
                pendingManifest = m;
                btnApplyUpdate.IsEnabled = true;
                lblUpdateStatus.Text = $"Update tersedia: v{m.Version}\nChange Log: {m.Notes}\nKlik Update Sekarang untuk memasang tanpa download manual.";
            }
            else
            {
                pendingManifest = null;
                btnApplyUpdate.IsEnabled = false;
                lblUpdateStatus.Text = $"Sudah versi terbaru (Beta v{Store.AppVersion}). Manifest: v{m.Version}.";
            }
        }
        catch (Exception ex)
        {
            pendingManifest = null;
            btnApplyUpdate.IsEnabled = false;
            lblUpdateStatus.Text = "Cek update gagal: " + ex.Message;
        }
    }

    async Task ApplyUpdateAsync()
    {
        if (pendingManifest == null) { await CheckUpdateAsync(); if (pendingManifest == null) return; }
        if (!MsgDialog.Confirm(this, "Update",
            $"Update ke v{pendingManifest.Version} sekarang?\nKonfigurasi dibackup dulu, exe diganti di folder ini, aplikasi restart. Port dan akun tetap.")) return;
        btnApplyUpdate.IsEnabled = false;
        lblUpdateStatus.Text = "Mengunduh update…";
        try
        {
            string msg = await Store.ApplyUpdateAsync(pendingManifest);
            MsgDialog.Show(this, "Update", msg);
            Application.Current.Shutdown();
        }
        catch (Exception ex)
        {
            lblUpdateStatus.Text = "Update gagal: " + ex.Message;
            MsgDialog.Show(this, "Update gagal", ex.Message);
            btnApplyUpdate.IsEnabled = true;
        }
    }

    void ExportBackup()
    {
        var dlg = new SaveFileDialog { FileName = "proxy-panel-backup.json", Filter = "JSON|*.json" };
        if (dlg.ShowDialog(this) != true) return;
        File.Copy(Store.ConfigPath, dlg.FileName, true);
        MsgDialog.Show(this, "Backup", "Backup tersimpan. Ingat: file ini berisi kredensial, simpan privat.");
    }

    void ImportBackup()
    {
        var dlg = new OpenFileDialog { Filter = "JSON|*.json" };
        if (dlg.ShowDialog(this) != true) return;
        try
        {
            var c = JsonSerializer.Deserialize<AppConfig>(File.ReadAllText(dlg.FileName));
            if (c == null || c.Proxies.Count == 0) throw new Exception("File backup tidak valid.");
            if (c.Proxies.GroupBy(p => p.Port).Any(g => g.Count() > 1)) throw new Exception("Ada port dobel di file backup.");
            if (!MsgDialog.Confirm(this, "Import backup",
                "Import akan mengganti konfigurasi sekarang (config lama dibackup otomatis). Lanjut?")) return;
            File.Copy(Store.ConfigPath, Path.Combine(Store.BaseDir, $"proxy-panel-backup-{DateTime.Now:yyyyMMdd-HHmmss}.json"), true);
            Store.Config = c;
            selUr = selProv = null;
            Store.Save();
            RefreshAll();
            MsgDialog.Show(this, "Import", "Import berhasil. Restart GOST supaya dipakai.");
        }
        catch (Exception ex) { MsgDialog.Show(this, "Import gagal", ex.Message); }
    }
}

// Form Tambah/Edit, tema gelap sama, mata password hitam-putih polos tanpa lingkaran.
public class EditProxyWindow : Window
{
    readonly TextBox txtName = Theme.Input(), txtCity = Theme.Input(), txtTz = Theme.Input();
    readonly TextBox txtPort = Theme.Input(), txtHost = Theme.Input(), txtUser = Theme.Input();
    readonly PasswordBox pwdSecret = new()
    {
        FontSize = 13, FontFamily = new FontFamily("Segoe UI"), Foreground = Theme.Text,
        Background = Theme.InputBg, BorderBrush = Theme.Border, BorderThickness = new Thickness(1),
        Padding = new Thickness(10, 8, 10, 8), CaretBrush = Theme.Text,
    };
    readonly TextBox txtSecretPlain = Theme.Input();
    readonly string kind;
    readonly ProxyEntry? existing;
    bool secretVisible;

    public EditProxyWindow(string kind, ProxyEntry? existing)
    {
        this.kind = kind;
        this.existing = existing;
        bool isUr = kind == "ur";
        Title = (existing == null ? "Tambah " : "Edit ") + (isUr ? "Auth Client URnetwork" : "Proxy Username/Password");
        Width = 520; SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Theme.Bg; ResizeMode = ResizeMode.NoResize;

        var stack = new StackPanel { Margin = new Thickness(24) };
        stack.Children.Add(Theme.T(Title, 18, true));
        stack.Children.Add(new Border { Height = 14 });
        void Field(string label, UIElement input)
        {
            stack.Children.Add(Theme.T(label, 12, true, Theme.Muted));
            stack.Children.Add(input);
        }
        Field("Nama / label akun", txtName);
        Field("Kota / lokasi", txtCity);
        Field("Timezone", txtTz);
        Field(isUr ? "Port lokal (78xx)" : "Port lokal (79xx)", txtPort);
        if (!isUr)
        {
            Field("Host proxy", txtHost);
            Field("Username", txtUser);
        }
        // Rahasia + mata hitam-putih polos tanpa lingkaran
        var secretGrid = new Grid { Margin = new Thickness(0, 4, 0, 10) };
        secretGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        secretGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        txtSecretPlain.Margin = new Thickness(0);
        txtSecretPlain.Visibility = Visibility.Collapsed;
        secretGrid.Children.Add(pwdSecret);
        secretGrid.Children.Add(txtSecretPlain);
        var eye = new Button
        {
            Content = "👁", Width = 40, FontSize = 15, Cursor = Cursors.Hand,
            Foreground = Brushes.Black, Background = Brushes.White,
            BorderThickness = new Thickness(0), Margin = new Thickness(8, 0, 0, 0),
            ToolTip = "Lihat/sembunyikan",
        };
        eye.Click += (_, _) =>
        {
            secretVisible = !secretVisible;
            if (secretVisible) { txtSecretPlain.Text = pwdSecret.Password; txtSecretPlain.Visibility = Visibility.Visible; pwdSecret.Visibility = Visibility.Collapsed; }
            else { pwdSecret.Password = txtSecretPlain.Text; pwdSecret.Visibility = Visibility.Visible; txtSecretPlain.Visibility = Visibility.Collapsed; }
        };
        Grid.SetColumn(eye, 1);
        secretGrid.Children.Add(eye);
        Field(isUr ? "HTTPS Proxy URL" : "Password", secretGrid);
        stack.Children.Add(Theme.T(
            existing?.HasSecret == true ? "Sudah tersimpan — kosongkan kalau tidak diubah."
            : isUr ? "Contoh: https://host:7161" : "", 12, false, Theme.Muted));
        var bar = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
        bar.Children.Add(Theme.Btn("Batal", (_, _) => { DialogResult = false; Close(); }));
        bar.Children.Add(Theme.Btn("Simpan", (_, _) => Save(), primary: true));
        stack.Children.Add(bar);
        Content = stack;

        if (existing != null)
        {
            txtName.Text = existing.Name; txtCity.Text = existing.City; txtTz.Text = existing.Timezone;
            txtPort.Text = existing.Port.ToString(); txtHost.Text = existing.Host; txtUser.Text = existing.Username;
            // rahasia tidak pernah ditampilkan balik
        }
        else
        {
            var ports = Store.Config.Proxies.Where(p => p.Kind == kind).Select(p => p.Port).DefaultIfEmpty(isUr ? 7800 : 7900);
            txtPort.Text = (ports.Max() + 1).ToString();
        }
    }

    void Save()
    {
        if (!int.TryParse(txtPort.Text.Trim(), out int port))
        {
            MsgDialog.Show(this, "Tidak valid", "Port harus angka.");
            return;
        }
        var p = existing ?? new ProxyEntry { Kind = kind, Id = Store.Config.Proxies.Select(x => x.Id).DefaultIfEmpty(0).Max() + 1 };
        string oldName = p.Name, oldCity = p.City, oldTz = p.Timezone, oldHost = p.Host, oldUser = p.Username;
        int oldPort = p.Port;
        p.Name = txtName.Text.Trim(); p.City = txtCity.Text.Trim(); p.Timezone = txtTz.Text.Trim();
        p.Port = port; p.Host = txtHost.Text.Trim(); p.Username = txtUser.Text.Trim();
        string secret = secretVisible ? txtSecretPlain.Text : pwdSecret.Password;
        if (secret != "")
        {
            if (kind == "ur") p.AuthUrl = secret.Trim(); else p.Password = secret;
        }
        string? err = Store.Validate(p, existing?.Id ?? 0);
        if (err != null)
        {
            p.Name = oldName; p.City = oldCity; p.Timezone = oldTz; p.Host = oldHost; p.Username = oldUser; p.Port = oldPort;
            MsgDialog.Show(this, "Tidak valid", err);
            return;
        }
        if (existing == null) Store.Config.Proxies.Add(p);
        Store.Save();
        DialogResult = true;
        Close();
    }
}
