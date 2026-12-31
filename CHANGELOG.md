# Change Log — Proxy Panel

## v0.1.8 (provider tanpa login terhitung terisi, dari 6 screenshot v0.1.6 Pak Rak)

- Screenshot membuktikan Osaka-1 7801 dan Provider-US-1 7901
  (SOCKS5 tanpa auth) sama-sama Aktif dan GOST AKTIF, tetapi
  Provider-US-1 masih berlabel "(belum diisi)" dan Dashboard
  PROXY masih "0 terisi". Sebabnya label dan hitungan
  Dashboard memakai `HasSecret` (password), sedangkan Test IP dan
  `gost.yaml` sudah menerima provider host-only
- Sekarang satu fungsi `Store.IsConfigured` dipakai semua tempat:
  label "(belum diisi)", hitungan Dashboard, status awal, target
  pemantauan IP, Test IP, dan generate `gost.yaml`
- Definisi terisi: URnetwork = HTTPS Proxy URL terisi dan valid;
  provider = host `host:port` valid dengan login
  opsional sebagai pasangan (dua-duanya terisi, atau dua-duanya
  kosong untuk proxy tanpa login). Auth setengah tetap tidak
  terkonfigurasi dan alasannya ditampilkan di `gost.yaml`
- Status awal mengikuti definisi yang sama: entri terisi yang belum
  dites tampil "Belum dites", entri kosong tampil "Belum diisi";
  status hasil tes Aktif/Gagal tidak ditimpa
- `HasSecret` hanya tersisa untuk petunjuk form edit bahwa
  password/URL sudah tersimpan, bukan lagi penentu terisi
- Scrollbar vertikal putih besar bawaan Windows diganti style gelap
  ramping selaras tema di semua panel: list 78xx/79xx, Pengaturan,
  pratinjau `gost.yaml` (vertikal + horizontal), dialog, dan form
  Edit/Tambah. Track gelap, thumb terlihat tapi tidak mencolok,
  hover/drag biru aksen jelas
- Kartu Dashboard dibuat ramping/kecil dalam Grid 4 kolom sama lebar
  sehingga GOST, URNETWORK, PROXY, dan IP BERUBAH selalu muat
  **1 baris**, tidak turun 3+1; font/padding dikecilkan secukupnya
  dan tetap terbaca
- Istilah panel 79xx diringkas jadi **Proxy** di semua tempat:
  sidebar "Proxy 79xx", kartu Dashboard "PROXY", judul panel, form
  Tambah/Edit Proxy, pesan, About, dan dokumentasi. Label field
  Username/Password di form tetap terpisah sebagai penjelasan login
  opsional
- Logo **P** baru untuk taskbar: P tebal putih-biru di rounded
  square gelap dengan aksen rute/port hijau, digambar sendiri
  sebagai vektor (`proxy-panel-icon.svg` + PNG sumber) dan
  `proxy-panel.ico` multi-ukuran 16/24/32/48/64/128/256, terpasang
  sebagai ApplicationIcon exe dan ikon jendela WPF
- Kota/lokasi dan Timezone sekarang **otomatis** sesudah Test IP
  berhasil, untuk URnetwork 78xx dan Proxy 79xx: kota, negara, dan
  timezone hasil deteksi ip-api disimpan ke config dan tampil di
  kolom Kota/Timezone. Contoh Provider-US-1 terdeteksi Tyachiv, UA,
  Europe/Kyiv maka barisnya berubah ke itu, tidak lagi
  Los Angeles/America/Los_Angeles. Edit manual tetap bisa, Test IP
  berhasil berikutnya memperbarui lagi; nama/label akun tidak
  diubah otomatis. Form Tambah/Edit memberi keterangan singkat ini
- Kolom **IP KELUAR** bersih: hanya alamat IP saja, satu baris,
  tanpa kota/negara di bawahnya, di panel 78xx dan 79xx. Kota dan
  timezone hasil deteksi tampil di kolom **KOTA/TIMEZONE**
- Kolom **KOTA/TIMEZONE** responsif di panel 78xx dan 79xx, tidak
  dipaksa selalu dua baris: jendela lebar = "kota, negara · timezone"
  tetap **1 baris**; jendela sempit/dirapatkan = timezone turun utuh
  ke baris bawah dengan teks lebih kecil/redup. Kota dan timezone
  adalah elemen utuh NoWrap dalam WrapPanel, jadi tidak patah di
  tengah kata seperti "America/ Los_Angeles". Lebar kolom
  disesuaikan (kolom IP yang bersih lebih ramping, kolom
  Kota/Timezone lebih lega) dan tinggi baris dirapikan
- Auto-update GitHub diaktifkan: source v0.1.8 di-push ke repo
  `setiawan9-cpu/proxy-panel`, workflow rilis dinamis membaca versi
  dari csproj, build exe, menerbitkan release + zip update sekitar
  63 MB, lalu memperbarui manifest `update.json` sendiri. File biner
  ikon tidak ikut ter-push, jadi logo P dihasilkan saat build dari
  bentuk vektor `proxy-panel-icon.svg` bila `.ico`/`.png` belum ada
- Pill protokol v0.1.7, anti-lag async, parser IP JSON, migrasi
  data, startup.log, update zip sekitar 63 MB, mata password polos,
  dan sifat portabel tidak berubah

## v0.1.7 (pilihan protokol terbaca, dari screenshot dropdown v0.1.6 Pak Rak)

- Dropdown Protokol proxy di form Edit/Tambah provider diganti dua
  tombol/pill **HTTP** dan **SOCKS5**: yang terpilih biru aksen teks
  putih, yang tidak terpilih gelap teks terang. Dropdown bawaan WPF
  latarnya putih sehingga teks tema gelap jadi putih-di-atas-putih
  tidak terbaca
- Pilihan tersimpan tetap sama di config (`Protocol`: `http` /
  `socks5`), config lama aman, connector GOST tidak berubah
- Audit kelas bug sama: tidak ada ComboBox/dropdown lain di aplikasi
- Provider tanpa auth, anti-lag async, parser IP JSON, migrasi data,
  startup.log, update zip sekitar 63 MB, mata password polos, dan
  sifat portabel tidak berubah

## v0.1.6 (proxy provider tanpa login + pilihan HTTP/SOCKS5, dari screenshot ProxyScrape Pak Rak)

- Proxy 79xx sekarang boleh **tanpa login** (proxy gratis
  tanpa login): kosongkan dua-duanya. Form memberi label
  "opsional, kosongkan bila proxy tanpa login" pada username dan password
- Pilihan **protokol HTTP / SOCKS5** di form Tambah/Edit provider,
  tersimpan di config (`Protocol`) dan dipakai sebagai connector GOST
  (`type: http` / `type: socks5`). Config lama yang belum punya field
  ini tetap dianggap HTTP
- `gost.yaml`: provider tanpa auth menghasilkan connector tanpa blok
  `auth`; provider dengan auth tetap seperti sebelumnya. Test IP
  menganggap provider siap cukup dengan host valid
- Validasi host wajib format `host:port` polos yang valid (tanpa
  `http://`, port 1–65535). Username tanpa password atau sebaliknya
  ditolak dengan pesan jelas; mengosongkan username saat edit menghapus
  password lama supaya bisa pindah ke proxy tanpa login
- Perbaikan anti-lag v0.1.4, parser IP JSON + migrasi jp2 v0.1.5,
  startup.log, update zip sekitar 63 MB, mata password polos, dan
  sifat portabel tidak berubah

## v0.1.5 (perbaikan kolom IP/kota tertukar, dari screenshot baris jp2 Pak Rak)

- Penyebab: Test IP lama membaca CSV ip-api berdasarkan posisi
  (`query,countryCode,city,timezone`), padahal ip-api menjawab
  `countryCode,city,timezone,query`. Semua field bergeser: kolom
  IP KELUAR tampil "JP · Tokyo · Asia/Tokyo" dan IP asli
  43.153.176.82 menimpa timezone di kolom KOTA/TIMEZONE
- Test IP sekarang memakai endpoint JSON ip-api dan membaca field
  berdasarkan nama (`query`, `countryCode`, `city`, `timezone`),
  jadi urutan jawaban tidak bisa menggeser data lagi dan nama kota
  yang mengandung koma tetap aman
- Data lama yang sudah bergeser dipulihkan otomatis saat aplikasi
  dibuka atau backup di-import: IP diambil dari timezone lama,
  negara dari LastIp lama, kota hasil tes dari LastCountry lama,
  timezone dari LastCity lama. Kota target dan kredensial user
  tidak disentuh. Bila timezone hasil pulihan tidak meyakinkan,
  baris ditandai "Perlu Test IP ulang" dan tidak dikarang
- Kolom IP KELUAR menampilkan IP hasil tes dengan kota/negara hasil
  tes ringkas di bawahnya; kolom KOTA/TIMEZONE menampilkan kota
  target + timezone yang diatur. Berlaku sama di panel 78xx dan 79xx
- Perbaikan lag v0.1.4, startup.log, update zip sekitar 63 MB,
  manifest anti-cache, dan sifat portabel tidak berubah

## v0.1.4 (perbaikan lag list proxy, dari laporan Windows Pak Rak)

- Klik baris, navigasi panel, dan render list sekarang instan dari cache:
  tidak ada lagi cek port sinkron (300ms × 20 port) di UI thread yang
  membuat aplikasi beku sampai ~6 detik tiap refresh/klik
- Status port dicek async paralel di background (semua port sekaligus,
  timeout 150ms untuk 127.0.0.1), pill status diperbarui tanpa
  membekukan UI; ada indikator "mengecek port…" di header, port yang
  belum pernah dicek ditandai jujur "port dicek…"
- Restart GOST tidak lagi Sleep di UI thread; pratinjau gost.yaml hanya
  diperbarui bila isinya berubah; Test semua IP dan pemantauan IP
  berjalan paralel terbatas (5 sekaligus)
- URL manifest update default terisi
  (raw.githubusercontent.com/setiawan9-cpu/proxy-panel/main/update.json)
  bila config belum punya URL; cek manifest anti-cache (cache-buster +
  header no-cache) supaya manifest lama tidak terbaca lagi
- Pesan update gagal sha256 sekarang menampilkan hash manifest vs hash
  unduhan ringkas + ukuran file untuk diagnosis
- Unduhan update sekarang zip terkompresi sekitar 60–70 MB berisi exe,
  bukan exe 155 MB; exe tetap tanpa kompresi single-file supaya bug
  tidak bisa dibuka v0.1.1 tidak kembali. Aplikasi mengekstrak exe dari
  zip sesudah verifikasi sha256 zip-nya

## v0.1.3 (scroll hanya list-nya, dari screenshot Windows Pak Rak)

- Panel URnetwork 78xx dan Proxy 79xx: sidebar, header judul,
  keterangan, tombol Tambah/Edit/Hapus/Test IP, dan header kolom tabel
  tetap diam. Yang scroll hanya daftar/list proxy-nya
- Dashboard: kartu, tombol, dan catatan tetap diam; pratinjau gost.yaml
  mengisi sisa ruang dan scroll sendiri. Pengaturan: judul tetap diam,
  konten panjang di bawahnya saja yang scroll
- Item sidebar aktif "Proxy 79xx" utuh tidak kepotong lagi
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
  Proxy 79xx, Pengaturan, form Tambah/Edit, dialog Test IP dan
  konfirmasi/error, About, Change Log — tidak ada panel gaya jadul tertinggal
- Tabel URnetwork 78xx dan Proxy 79xx: teks tidak nempel lagi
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
- CRUD Proxy 79xx (7901–7910), validasi port unik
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
