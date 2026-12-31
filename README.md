# Proxy Panel Beta v0.1.3 (Portabel)

Aplikasi Windows native WPF tema gelap modern (jendela aplikasi sendiri, **bukan browser**) untuk mengelola
proxy URnetwork dan proxy username/password lewat GOST lokal, untuk Muse Switcher
dan multi-browser. Tiap akun/profil dikasih port lokal sendiri, IP/port berbeda-beda.

## Portabel — tanpa installer

- **Tanpa installer, tanpa registry, tanpa data di AppData.**
- Semua file di **satu folder**: `ProxyPanel-Beta.exe`, `gost.exe` (milik Anda),
  `proxy-panel.json`, `gost.yaml` hasil generate, file backup, dan `gost.log`.
- Extract zip, klik `ProxyPanel-Beta.exe`, jalan. Folder dipindah = aplikasi ikut pindah utuh.
- Exe self-contained: tidak perlu install .NET runtime atau browser. Windows 10 x64.
- Semua path di kode berbasis folder exe, bukan AppData/current working directory.

## Cara pakai

1. Extract `ProxyPanel-Beta-v0.1.3.zip` ke folder mana pun.
2. Taruh **`gost.exe`** Anda di folder yang sama dengan `ProxyPanel-Beta.exe`
   (gost tidak dibundel di paket ini).
3. Klik `ProxyPanel-Beta.exe`. Data awal dummy 20 entri, kredensial kosong.
4. **Beta: isi dulu 1–2 proxy tes/dummy, jangan langsung proxy utama.**
   - Tab **URnetwork 78xx**: 10 Auth Client, port 7801–7810
     (2 Osaka, 2 Tokyo, 4 US, HK, SG). Edit, tempel HTTPS Proxy URL dari URnetwork.
     1 auth = 1 port lokal = 1 akun.
   - Tab **Username/Password 79xx**: 10 proxy provider, port 7901–7910.
     Edit, isi host, username, password.
5. Dashboard → **Start GOST**. Aplikasi membuat `gost.yaml` otomatis dari konfigurasi.
6. Di Muse Switcher / multi-browser, isi proxy per akun:
   `http://127.0.0.1:7801`, `http://127.0.0.1:7901`, dst. **Tanpa password.**
   Timezone akun sesuaikan dengan kota port-nya.
7. **Test IP** per port atau **Test semua IP** untuk cek IP keluar, kota, timezone.
   Kalau IP berubah dari catatan sebelumnya, barisnya ditandai **IP BERUBAH**.

Catatan jujur: IP URnetwork adalah IP provider residential, **tidak bisa dikunci
mutlak selamanya** walau 1 auth 1 port. Kalau provider offline/sesi putus, IP bisa
ganti. Aplikasi memantau dan menandai perubahan itu. Proxy provider username/password
biasanya IP-nya jauh lebih tetap.

## Keamanan kredensial

- `proxy-panel.json`, `gost.yaml`, dan file backup **berisi kredensial proxy**.
  Simpan privat di folder aplikasi, jangan dibagikan, jangan upload.
- Password/HTTPS Proxy URL tidak pernah ditampilkan balik di aplikasi.
  Saat edit, kolom rahasia kosong = tidak diubah.
- Form password ada ikon mata hitam-putih polos untuk lihat/sembunyikan.

## Update tanpa download manual

Menu **Pengaturan → Update aplikasi**:

1. Isi **URL manifest update**, klik **Simpan pengaturan**.
2. Klik **Cek Update**. Kalau ada versi baru, versi + Change Log ditampilkan.
3. Klik **Update Sekarang**: aplikasi backup `proxy-panel.json` dulu, download exe
   baru, verifikasi sha256 (bila manifest menyediakan), ganti exe **di folder
   portabel yang sama**, lalu restart. Konfigurasi dan port tetap.
4. Kalau gagal, exe lama di-rollback dan pesan error ditampilkan apa adanya.
5. Ada toggle **Update otomatis** (tersimpan; pengecekan manual tetap bisa kapan pun).

### Cara menerbitkan update nanti (untuk pengelola)

Upload exe versi baru ke hosting mana pun, lalu buat file manifest JSON:

```json
{
  "version": "0.1.4",
  "url": "https://contoh-hosting/ProxyPanel-Beta.exe",
  "notes": "Perbaikan ...",
  "sha256": "hash-sha256-exe-baru"
}
```

Isi URL manifest itu di Pengaturan. Naikkan `version` setiap rilis
(v0.1.x perbaikan kecil, v0.2.0 fitur, v1.0.0 rilis besar).
Belum ada server update bawaan; URL default kosong dan statusnya jujur
"belum diatur" sampai Anda mengisinya. Karena manifest belum diatur,
v0.1.3 ini masih di-download manual sekali lagi; sesudah manifest diatur,
update berikutnya cukup lewat tombol Update di aplikasi.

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
v0.1.2 sudah terkonfirmasi kebuka visual di Windows Anda.
**Belum tercek:** tampilan v0.1.3 di Windows 10 Anda (scroll hanya list,
sidebar utuh, pill ringkas), gost.exe asli Anda, proxy asli, dan update dari
server asli. Screenshot panel 79xx saat list di-scroll untuk verifikasi.
Tes dummy dulu, laporkan hasilnya.
