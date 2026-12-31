# Change Log — Proxy Panel

## v0.1.3 (scroll hanya list-nya, dari screenshot Windows Pak Rak)

- Panel URnetwork 78xx dan Username/Password 79xx: sidebar, header judul,
  keterangan, tombol Tambah/Edit/Hapus/Test IP, dan header kolom tabel
  tetap diam. Yang scroll hanya daftar/list proxy-nya
- Dashboard: kartu, tombol, dan catatan tetap diam; pratinjau gost.yaml
  mengisi sisa ruang dan scroll sendiri. Pengaturan: judul tetap diam,
  konten panjang di bawahnya saja yang scroll
- Item sidebar aktif "Username/Password 79xx" utuh tidak kepotong lagi
  (sidebar dilebarkan, teks dirapikan)
- Pill status "Belum dites · port tertutup" dan pill port ringkas tinggi
  normal, tidak oval besar memanjang lagi; baris list rapat
- Fitur/logika tidak berubah: startup fix v0.1.2 (startup.log, dialog
  error, publish kompatibel), CRUD, generate gost.yaml, Start/Stop GOST,
  Test IP, backup/import, update via tombol, kredensial tidak ditampilkan
  balik, mata password polos tanpa lingkaran

Catatan: karena URL manifest update belum diatur, v0.1.3 ini masih
di-download manual sekali lagi. Sesudah manifest diatur, update
berikutnya cukup lewat tombol Update di aplikasi.

## v0.1.2 (perbaikan: v0.1.1 tidak bisa dibuka / mati diam-diam di Windows Pak Rak)

- Seluruh startup dibungkus pencatatan: setiap tahap (baca config, tulis
  gost.yaml, buat Application WPF, buat jendela, tampilkan jendela, refresh
  awal) ditulis ke `startup.log` di folder aplikasi, lengkap dengan
  exception penuh bila gagal. Aplikasi tidak boleh mati diam-diam lagi
- Kalau gagal dibuka, muncul MessageBox Bahasa Indonesia berisi tahap yang
  gagal, ringkasan error, dan lokasi `startup.log` untuk dikirim diagnosis
- Publish single-file lebih kompatibel: kompresi single-file dimatikan,
  `IncludeNativeLibrariesForSelfExtract` + `IncludeAllContentForSelfExtract`
  (ekstrak penuh), InvariantGlobalization dimatikan. Tetap satu exe portabel
- Refresh berat awal (cek 20 port) dipindah sesudah jendela tampil, supaya
  constructor tidak menahan jendela dan aplikasi terlihat tidak merespon
- Config lama v0.1.0/v0.1.1 tetap terbaca; field yang hilang diisi aman.
  Config rusak tidak membuat aplikasi mati: config lama disalin apa adanya
  ke `proxy-panel-rusak-<tanggal>.json` (kredensial tidak dihapus), aplikasi
  jalan dengan dummy dan menampilkan peringatan jelas
- UI gelap modern semua panel tetap, fitur tidak berubah

Catatan: karena URL manifest update belum diatur, v0.1.2 ini masih
di-download manual sekali lagi. Sesudah manifest diatur, update
berikutnya cukup lewat tombol Update di aplikasi.

## v0.1.1 (redesain UI gelap modern menyeluruh, dari screenshot Windows Pak Rak)

- REDESAIN menyeluruh semua panel satu bahasa desain gelap modern seperti demo
  (migrasi UI WinForms → WPF .NET 8, tetap native portabel bukan browser):
  sidebar navigasi kiri dengan item aktif jelas, header ringkas berisi nama
  aplikasi + label Beta v0.1.1 + status GOST + indikator versi/update,
  kartu Dashboard berwarna lembut label+angka+keterangan, tabel bersih baris
  rapat status berwarna (hijau aktif, kuning belum dites, merah IP
  berubah/port tertutup), tombol utama aksen, sekunder netral, sudut
  membulat, Segoe UI konsisten. Berlaku untuk Dashboard, URnetwork 78xx,
  Username/Password 79xx, Pengaturan, form Tambah/Edit, dialog Test IP dan
  konfirmasi/error, About, Change Log — tidak ada panel gaya jadul tertinggal
- Tabel URnetwork 78xx dan Username/Password 79xx: teks tidak nempel lagi
  ("Osaka-1 (belum diisi)", "Osaka, JP · Asia/Tokyo",
  "Belum dites · port tertutup"), baris tabel lebih rapat
- Pengaturan: panel Pemantauan IP dan Backup terpisah dengan judul jelas,
  About dan Change Log berdampingan terbaca penuh (bisa di-scroll)
- Dialog Test IP: pesan gagal Bahasa Indonesia yang jelas sebabnya
  (proxy belum diisi / GOST belum jalan / port tertutup / timeout)
  beserta langkah berikutnya; error mentah .NET hanya ke gost.log
- Header lebih ringkas: path folder tidak lagi mendominasi
  (folder aplikasi tetap terlihat di About dan tooltip header)
- Fitur/logika tidak berubah: CRUD, generate gost.yaml, Start/Stop GOST,
  Test IP, backup/import, update via tombol manifest, portabel folder exe

Catatan: karena URL manifest update belum diatur, v0.1.1 ini masih
di-download manual sekali lagi. Sesudah manifest diatur, update
berikutnya cukup lewat tombol Update di aplikasi.

## v0.1.0 (Beta pertama)

Aplikasi Windows native portabel (jendela aplikasi sendiri, bukan browser,
tanpa installer/registry/AppData, self-contained single exe).

- Dashboard: status GOST, ringkasan port URnetwork 78xx + provider 79xx,
  penanda IP berubah, pratinjau gost.yaml (password disamarkan)
- CRUD URnetwork Auth Client 78xx (7801–7810: 2 Osaka, 2 Tokyo, 4 US, HK, SG),
  1 auth = 1 port lokal = 1 akun, validasi port unik
- CRUD proxy provider username/password 79xx (7901–7910), validasi port unik
- Generate gost.yaml otomatis: listener 127.0.0.1:port, chain URnetwork
  connector http + dialer tls, chain provider connector http auth + dialer tcp
- Start/Stop/Restart gost.exe di folder yang sama, status proses + port listening
- Test IP/kota/timezone per port dan semua port lewat ip-api, simpan IP terakhir,
  tandai IP berubah dari catatan sebelumnya
- Pemantauan IP berkala saat GOST jalan (interval bisa diatur)
- Backup export/import JSON (config lama dibackup otomatis sebelum import)
- Update tanpa download manual dari manifest JSON: cek versi + Change Log,
  backup konfigurasi, download exe, verifikasi sha256, ganti exe di folder
  portabel yang sama, restart, rollback bila gagal; toggle update otomatis
- Password field ikon mata hitam-putih polos tanpa lingkaran;
  kredensial tidak pernah ditampilkan balik
- Data awal dummy 20 entri, kredensial kosong
- About + Change Log berdampingan di Pengaturan, label Beta v0.1.0
