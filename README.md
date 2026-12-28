<p align="center"><img src="docs/images/banner.png" alt="FLUX - Transform Files. Simplify Work." width="100%"></p>

# FLUX

**FLUX** adalah aplikasi desktop untuk mengonversi, mengompres, menggabung, dan memisah file langsung di komputer sendiri. Dikembangkan oleh **Dv Project** dari [Filee](https://github.com/KnifeLemon/Filee) karya KnifeLemon, dengan nama, logo, dan tampilan baru.

> Status: **dalam pengembangan**. Belum semua format dan platform diuji. Simpan salinan file penting sebelum memprosesnya.

## Tampilan

> Gambar di bawah **dibuat ulang dari kode tampilan**, bukan screenshot. Tampilan asli bisa sedikit berbeda.

![Halaman Beranda](docs/images/app.png)

### Donut

Tahan tombol pintasan, seret file dari File Explorer, lalu lepas di format tujuan.

<p align="center"><img src="docs/images/donut.png" alt="Donut pilihan format" width="60%"></p>

### Progres

![Progres konversi](docs/images/progress.png)

## Fitur

- **Convert**: dokumen, PDF, gambar, audio, video, arsip, dan format lain
- **Compress**: memperkecil ukuran file
- **PDF Tools**: gabung dan pisah PDF
- **History**: riwayat konversi beserta ukuran dan durasi
- **Donut**, preset, dan pintasan yang bisa diatur
- Tema terang dan gelap

Sebagian format membutuhkan engine tambahan. FFmpeg dan Pandoc diunduh saat pertama dijalankan, jadi perlu internet. Engine lain dipasang dari halaman **Engines**.

**PDF ke Word:** memakai Microsoft Word jika terpasang. Jika tidak, tiap halaman disimpan sebagai gambar (tampilan terjaga, teks tidak bisa diedit).

## Build

Kebutuhan: Windows 11, [.NET 10 SDK](https://dotnet.microsoft.com/download), dan PowerShell 7.

```bat
BUILD-INSTALLER.bat
```

Hasilnya ada di folder `Releases`. Paket Linux dan macOS belum diuji. Catatan teknis: [BUILD-FLUX.md](BUILD-FLUX.md).

## Kredit dan lisensi

FLUX adalah turunan dari [Filee](https://github.com/KnifeLemon/Filee), Copyright (c) 2026 Myeonggu Kim (KnifeLemon) and Filee contributors, lisensi MIT. FLUX bukan rilis resmi Filee.

Lihat [LICENSE](LICENSE) dan [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
