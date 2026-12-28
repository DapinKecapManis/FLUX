<p align="center">
  <img src="docs/images/banner.png" alt="FLUX: Seret. Lepas. Selesai." width="100%">
</p>

<p align="center">
  <b>Konverter file yang dipakai dengan cara menyeret.</b><br>
  Tahan <kbd>Ctrl</kbd>, seret file, lalu lepas di format pada donut yang terbuka di kursor.
</p>

<p align="center">
  <a href="#tentang-proyek-ini"><b>Tentang</b></a> ·
  <a href="#cara-kerjanya"><b>Cara kerja</b></a> ·
  <a href="#fitur"><b>Fitur</b></a> ·
  <a href="#format"><b>Format</b></a> ·
  <a href="#instal"><b>Instal</b></a> ·
  <a href="#pengembangan"><b>Pengembangan</b></a> ·
  <a href="#lisensi"><b>Lisensi</b></a>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-1F5A49" alt="Windows 10 | 11">
  <img src="https://img.shields.io/badge/.NET-10-2D806A" alt=".NET 10">
  <img src="https://img.shields.io/badge/status-pengembangan-8A5B08" alt="Dalam pengembangan">
  <a href="LICENSE"><img src="https://img.shields.io/badge/lisensi-MIT-2F312F" alt="Lisensi MIT"></a>
</p>

<table>
  <tr>
    <td width="33%" valign="top">
      <b>Langsung di kursor</b><br>
      Tidak perlu membuka jendela app. Format muncul di tempat kamu bekerja, sesuai file yang diseret.
    </td>
    <td width="33%" valign="top">
      <b>Banyak jenis file</b><br>
      Gambar, PDF, Word, Excel, PowerPoint, HWP, audio, video, arsip, e-book, dan lainnya.
    </td>
    <td width="33%" valign="top">
      <b>Tetap di komputermu</b><br>
      File tidak diunggah. Hasilnya disimpan di komputer, file asli tetap ada.
    </td>
  </tr>
</table>

## Tentang proyek ini

Saya mengambil kode [Filee](https://github.com/KnifeLemon/Filee), konverter file open source karya KnifeLemon, lalu mengubahnya menjadi **FLUX** versi saya (**Dv Project**).

Yang saya ubah:

- Nama, logo, dan identitas menjadi FLUX
- Tampilan baru: navigasi samping, efek kaca, serta tema terang dan gelap
- Halaman Konversi, Kompres, Alat PDF, dan Riwayat
- Cara baru untuk PDF ke Word
- Beberapa fitur yang tidak saya perlukan dihapus, antara lain folder pantau, command line, galeri preset, tanda tangan PDF, dan menu klik kanan

FLUX bukan rilis resmi Filee. Mesin konversinya sebagian besar berasal dari Filee.

## Cara kerjanya

<p align="center"><img src="docs/images/donut.png" alt="Donut pilihan format" width="520"></p>

1. Pilih file di File Explorer.
2. Tahan <kbd>Ctrl</kbd> lalu seret file.
3. Lepas di format yang diinginkan pada donut.
4. Tunggu progres selesai. Kalau prosesnya lama, FLUX memberi notifikasi.

<p align="center"><img src="docs/images/progress.png" alt="Progres konversi" width="100%"></p>

## Fitur

<p align="center"><img src="docs/images/app.png" alt="Halaman Beranda FLUX" width="100%"></p>

| Fitur | Keterangan |
| --- | --- |
| **Donut Toolbar** | Aksi favorit dalam menu bundar, bisa diatur sendiri |
| **Konversi** | Ubah format satu atau banyak file sekaligus |
| **Kompres** | Perkecil ukuran: Ringan, Seimbang, atau Kuat |
| **Alat PDF** | Gabung dan pisah PDF |
| **Preset** | Simpan pengaturan konversi yang sering dipakai |
| **Riwayat** | Buka hasil konversi atau foldernya |
| **Tema** | Terang, gelap, atau mengikuti sistem |

> Gambar di halaman ini adalah ilustrasi yang dibuat dari desain FLUX, bukan screenshot.

## Format

| Jenis | Contoh |
| --- | --- |
| **Gambar** | JPG, PNG, WEBP, HEIC, AVIF, TIFF, GIF, SVG |
| **Dokumen** | PDF, DOCX, XLSX, PPTX, HWP, HWPX, TXT, Markdown, HTML |
| **Audio** | MP3, WAV, FLAC, AAC, OGG, M4A |
| **Video** | MP4, MKV, MOV, AVI, WEBM |
| **Arsip** | ZIP, 7Z, RAR, TAR |

Sebagian format membutuhkan engine tambahan. FFmpeg dan Pandoc diunduh saat pertama dijalankan (perlu internet); engine lain dipasang dari halaman **Engine**.

**PDF ke Word** memakai Microsoft Word jika terpasang. Jika tidak, tiap halaman disimpan sebagai gambar: tampilan terjaga, tetapi teks tidak bisa diedit.

## Instal

Untuk membuat installer sendiri di Windows, siapkan [.NET 10 SDK](https://dotnet.microsoft.com/download) dan PowerShell 7, lalu jalankan:

```bat
BUILD-INSTALLER.bat
```

Hasilnya ada di folder `Releases`. Paket Linux dan macOS belum diuji.

> FLUX masih dikembangkan. Belum semua format diuji, jadi simpan salinan file penting sebelum memprosesnya.

## Pengembangan

Ditulis dengan C#, .NET 10, dan Avalonia. Kode ada di folder `src`, tes di `tests`. Catatan teknis: [BUILD-FLUX.md](BUILD-FLUX.md).

## Lisensi

Lisensi MIT. Kode asal: [Filee](https://github.com/KnifeLemon/Filee), Copyright (c) 2026 Myeonggu Kim (KnifeLemon) and Filee contributors. Lihat [LICENSE](LICENSE) dan [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
