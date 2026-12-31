# Proxy Panel Beta v0.1.8 (Portabel)

Aplikasi Windows native WPF tema gelap modern (jendela aplikasi sendiri, **bukan browser**) untuk mengelola
proxy URnetwork dan proxy HTTP/SOCKS5 (login opsional) lewat GOST lokal, untuk Muse Switcher
dan multi-browser. Tiap akun/profil dikasih port lokal sendiri, IP/port berbeda-beda.

## Portabel — tanpa installer

- **Tanpa installer, tanpa registry, tanpa data di AppData.**
- Semua file di **satu folder**: `ProxyPanel-Beta.exe`, `gost.exe` (milik Anda),
  `proxy-panel.json`, `gost.yaml` hasil generate, file backup, dan `gost.log`.
- Extract zip, klik `ProxyPanel-Beta.exe`, jalan. Folder dipindah = aplikasi ikut pindah utuh.
- Exe self-contained: tidak perlu install .NET runtime atau browser. Windows 10 x64.
- Semua path di kode berbasis folder exe, bukan AppData/current working directory.

## Cara pakai

1. Extract `ProxyPanel-Beta-v0.1.8.zip` ke folder mana pun.
2. Taruh **`gost.exe`** Anda di folder yang sama dengan `ProxyPanel-Beta.exe`
   (gost tidak dibundel di paket ini).
3. Klik `ProxyPanel-Beta.exe`. Data awal dummy 20 entri, kredensial kosong.
4. **Beta: isi dulu 1–2 proxy tes/dummy, jangan langsung proxy utama.**
   - Tab **URnetwork 78xx**: 10 Auth Client, port 7801–7810
     (2 Osaka, 2 Tokyo, 4 US, HK, SG). Edit, tempel HTTPS Proxy URL dari URnetwork.
     1 auth = 1 port lokal = 1 akun.
   - Tab **Proxy 79xx**: 10 proxy, port 7901–7910.
     Edit, pilih protokol **HTTP** atau **SOCKS5**, isi host format
     `host:port` (mis. `203.0.113.10:8888`). Username/password
     **opsional**: kosongkan dua-duanya untuk proxy tanpa login,
     atau isi dua-duanya untuk proxy yang pakai login. Provider
     host-only tanpa login tetap terhitung **terisi** di label baris
     dan Dashboard.
5. Dashboard → **Start GOST**. Aplikasi membuat `gost.yaml` otomatis dari konfigurasi.
6. Di Muse Switcher / multi-browser, isi proxy per akun:
   `http://127.0.0.1:7801`, `http://127.0.0.1:7901`, dst. **Tanpa password.**
   Timezone akun sesuaikan dengan kota port-nya.
7. **Test IP** per port atau **Test semua IP** untuk cek IP keluar, kota, timezone.
   Sesudah Test IP berhasil, **Kota/lokasi dan Timezone otomatis**
   mengikuti hasil deteksi (78xx dan 79xx) dan tersimpan; edit manual
   tetap bisa, Test IP berikutnya memperbarui lagi. Nama akun tidak
   diubah otomatis.
   Kalau IP berubah dari catatan sebelumnya, barisnya ditandai **IP BERUBAH**.
   Kolom **IP KELUAR** bersih: hanya alamat IP, satu baris. Kota dan
   timezone hasil deteksi tampil di kolom **KOTA / TIMEZONE**
   responsif: jendela lebar tetap 1 baris "kota, negara · timezone",
   jendela sempit timezone turun utuh ke baris bawah. Data Test IP lama yang kolomnya sempat tertukar oleh
   parser versi sebelumnya dipulihkan otomatis saat aplikasi dibuka,
   tanpa menyentuh kredensial.

Catatan jujur: IP URnetwork adalah IP provider residential, **tidak bisa dikunci
mutlak selamanya** walau 1 auth 1 port. Kalau provider offline/sesi putus, IP bisa
ganti. Aplikasi memantau dan menandai perubahan itu. Proxy berbayar dengan login
biasanya IP-nya jauh lebih tetap; proxy gratis tanpa login bisa mati
atau ganti IP sewaktu-waktu.

## Keamanan kredensial

- `proxy-panel.json`, `gost.yaml`, dan file backup **berisi kredensial proxy**.
  Simpan privat di folder aplikasi, jangan dibagikan, jangan upload.
- Password/HTTPS Proxy URL tidak pernah ditampilkan balik di aplikasi.
  Saat edit, kolom rahasia kosong = tidak diubah.
- Form password ada ikon mata hitam-putih polos untuk lihat/sembunyikan.

## Update tanpa download manual

Menu **Pengaturan → Update aplikasi**. URL manifest default sudah terisi:
`https://raw.githubusercontent.com/setiawan9-cpu/proxy-panel/main/update.json`

1. Klik **Cek Update** (anti-cache, selalu membaca manifest terbaru).
   Kalau ada versi baru, versi + Change Log ditampilkan.
2. Klik **Update Sekarang**: aplikasi backup `proxy-panel.json` dulu,
   download **zip update terkompresi sekitar 60–70 MB** (bukan exe
   155 MB), verifikasi sha256 zip-nya, ekstrak exe, ganti exe **di
   folder portabel yang sama**, lalu restart. Konfigurasi dan port tetap.
3. Exe di dalam zip tetap tanpa kompresi single-file (format yang
   terbukti bisa dibuka sejak perbaikan startup v0.1.2); yang
   dikompresi hanya file unduhannya.
4. Kalau gagal (termasuk sha256 tidak cocok, dengan hash manifest vs
   unduhan ditampilkan ringkas), exe lama tidak disentuh/di-rollback.
5. Ada toggle **Update otomatis** (tersimpan; pengecekan manual tetap
   bisa kapan pun).

### Cara menerbitkan update (untuk pengelola)

Rilis diterbitkan lewat GitHub Actions di repo
`setiawan9-cpu/proxy-panel`: naikkan versi di `ProxyPanel.csproj` +
CHANGELOG, push source, workflow build exe, membuat zip update,
menerbitkan GitHub Release, lalu memperbarui `update.json`
(version, url zip rilis, notes dari CHANGELOG, sha256 zip) dan
meng-commit-nya. Manifest manual contohnya:

```json
{
  "version": "0.1.8",
  "url": "https://github.com/setiawan9-cpu/proxy-panel/releases/download/v0.1.8/ProxyPanel-Beta.zip",
  "notes": "Perbaikan ...",
  "sha256": "hash-sha256-file-zip-update"
}
```

## Backup / Import

Pengaturan → **Export backup** / **Import backup** (JSON).
Import membackup konfigurasi lama otomatis sebelum mengganti.
File backup berisi kredensial — simpan privat.

## File di folder aplikasi

| File | Isi |
|---|---|
| `ProxyPanel-Beta.exe` | Aplikasi (self-contained) |
| `gost.exe` | GOST milik Anda, taruh sendiri di folder ini |
| `proxy-panel.json` | Konfigurasi + kredensial (privat) |
| `gost.yaml` | Hasil generate otomatis, jangan edit manual |
| `gost.log` | Log GOST |
| `startup.log` | Log tahap startup + error lengkap (kirim ini bila aplikasi gagal dibuka) |
| `proxy-panel-backup-*.json` | Backup otomatis sebelum import/update |

## Status Beta

Sudah terverifikasi di sisi build: exe Windows x64 terbentuk, logika konfigurasi/
generate gost.yaml/update-manifest dites dengan data dummy.
v0.1.2 sudah terkonfirmasi kebuka visual di Windows Anda, v0.1.3
scroll-hanya-list juga sudah terlihat di screenshot Anda.
Screenshot v0.1.6 Anda membuktikan Osaka-1 7801 Aktif, Provider-US-1
7901 SOCKS5 tanpa auth Aktif, dan GOST AKTIF; v0.1.8 memperbaiki label
"(belum diisi)" dan hitungan Dashboard untuk provider host-only itu.
**Belum tercek:** v0.1.8 di Windows 10 Anda (Provider-US-1 tanpa label
"(belum diisi)", Dashboard PROXY terhitung 1 terisi, dan
scrollbar semua panel/list/pratinjau yaml gelap ramping, 4 kartu
Dashboard muat 1 baris, label Proxy 79xx, logo P di taskbar, dan
kota/timezone otomatis sesudah Test IP, kolom IP bersih, dan
kolom Kota/Timezone responsif),
pill pilihan protokol HTTP/SOCKS5 v0.1.7, dan update zip dari rilis
GitHub.
Tes dummy dulu, laporkan hasilnya.
