# FLUX by Dv Project (basis Flux)

Status: hanya Flux.Core yang lolos kompilasi. App, Engines, dan Platform belum di-build atau dites.

## Build
1. Windows 11, .NET 10 SDK.
2. `dotnet restore src/Flux.App`
3. `dotnet publish src/Flux.App -c Release -r win-x64 --self-contained -o out`
4. Jalankan `out\\Flux.exe`.
5. Installer: `build/build-installer.ps1` (script sudah diubah, belum dijalankan; nama dan aset installer masih Flux).

Engine belum ada: pasang dari halaman Engines. Jangan set `FluxRelease` untuk build harian
(build-installer.ps1 menyetelnya; itu juga mengaktifkan pendaftaran startup dan integrasi Explorer).

## Dependensi
.NET 10; lihat `Directory.Packages.props` (Avalonia 12.1.6, SkiaSharp 3.119.4, PDFsharp 6.2.4, dll.).
Lisensi pihak ketiga: `THIRD-PARTY-NOTICES.md`, atribusi Flux: `LICENSE`.

## Ditambahkan
- Halaman Convert, Compress, PDF Tools (Merge/Split), History. Logika: `OperationPageViewModel.cs`, `HistoryPageViewModel.cs`.
- Riwayat menyimpan ukuran awal/hasil dan durasi.
- `Controls/LiquidGlass.cs`, opsi "Kurangi efek kaca" di halaman Theme.

## Liquid Glass
Skia runtime shader: snapshot latar asli, blur 9 titik, lensing tepi berbasis SDF (aproksimasi, bukan refraksi fisik),
rim light, sheen, bayangan dalam, highlight mengikuti pointer. Tanpa GPU surface atau saat efek dikurangi: warna solid/semi-solid.
Dipakai di sidebar dan panel aksi. Belum dipakai di donut, popover, menu, dialog; belum ada shape morphing baru.

## Laporan penghapusan fitur
Dihapus: Watch Folders, CLI, Preset Gallery, PDF Sign, integrasi drag dari browser, overlay Crop, Camera RAW Develop, menu klik-kanan Explorer, jendela PDF Cleanup (Clean).

Masih ada kodenya:
- Preset Clean, Clean scan, dan PDF crop dibuang saat library dimuat (`UserDataStore.DropRemovedFeatures`); `CleanTool.cs`, `ScanCleaner`, dan opsi Clean scan di engine/editor preset masih ada.
- `WebDrop` dipertahankan karena dipakai gambar clipboard. `RawDevelop`/`AskedRaw` dipakai konversi RAW. Setting `BrowserDrops` masih ada tanpa UI.
- Logika PATH CLI di Setup masih ada (opsi dihapus, default mati).
- Kunci lokalisasi/ikon tak terpakai; integrasi Finder (macOS) dan Thunar (Linux) tidak diaudit.

## Tampilan
- About dibuat ulang mengikuti Stitch (tanpa daftar pintasan yang tidak ada di aplikasi).
- Donut: status sebagian (kuning), indeterminate, dan tepi kaca. Menu, flyout, dropdown, tooltip, kartu: gaya kaca (tint dan tepi; tanpa blur latar).
- Belum mengikuti Stitch: editor Donut Toolbar, Presets, Engines, Settings. Halaman lain belum dicocokkan piksel.

## Laporan verifikasi statis
- XAML dan JSON i18n lolos parse.
- C# dikompilasi tanpa paket NuGet dan dibandingkan dengan source asli: tidak ada error baru di luar tipe/generator yang hilang (CS0234/0246/0759/0115/0400). Kategori itu bisa menyembunyikan error nyata; binding XAML tidak diperiksa compiler.
- **BELUM TERVERIFIKASI:** NuGet restore, build Windows, test, runtime, visual, installer, benchmark.

## Test yang perlu disesuaikan
Kemungkinan gagal dikompilasi/lulus (test belum pernah dijalankan; daftar berdasarkan pencarian teks):
- tests/Flux.Core.Tests/CleanToolTests.cs
- tests/Flux.Core.Tests/PortableModeTests.cs
- tests/Flux.App.Tests/TriggerScopeTests.cs
- tests/Flux.App.Tests/ListSearchTests.cs
- tests/Flux.App.Tests/ClipboardShortcutTests.cs
- tests/Flux.App.Tests/CloseActionTests.cs
- tests/Flux.App.Tests/RecentConversionTests.cs
- tests/Flux.App.Tests/AskSaveLocationTests.cs
- tests/Flux.App.Tests/PortableModeUiTests.cs
- tests/Flux.App.Tests/RenderTests.cs
- tests/Flux.App.Tests/WhatsNewMedia.cs
- tests/Flux.App.Tests/SystemIntegrationTests.cs
- tests/Flux.App.Tests/RadialControllerTests.cs
- tests/Flux.Platform.Tests/PortableIntegrationTests.cs
- tests/Flux.Setup.Tests/UninstallerTests.cs
- tests/Flux.Setup.Tests/TestSupport.cs
- tests/Flux.App.Tests/ToolbarPaletteViewTests.cs
- tests/Flux.Setup.Tests/InstallerTests.cs
- tests/Flux.App.Tests/BrowserDropTests.cs
- tests/Flux.App.Tests/TriggerServiceLifecycleTests.cs
- tests/Flux.App.Tests/SponsorTests.cs
- tests/Flux.App.Tests/SupportersTests.cs
- tests/Flux.Platform.Tests/LinuxNativeIntegrationTests.cs
- tests/Flux.Platform.Tests/UnixPortableIntegrationTests.cs
- tests/Flux.Platform.Tests/LinuxDesktopIntegrationTests.cs
- tests/Flux.Setup.Tests/SetupOptionsTests.cs
- tests/Flux.Setup.Tests/SetupWindowTests.cs

## Putaran rename, branding, dan animasi
- Folder, project, solution (`Flux.slnx`), namespace, aset, dan skrip diganti dari Flux ke Flux/FLUX.
- Sengaja tetap "Flux": LICENSE, THIRD-PARTY-NOTICES, atribusi (README, copyright, About), URL eksternal (repo example.invalid/flux, example.invalid, mirror engine mirror.invalid yang masih dipakai untuk mengunduh engine).
- Update otomatis dimatikan selama RepositoryUrl masih repo Flux.
- Dihapus: Sponsor, supporters, kartu minta star/feedback, slide What's New Flux, docs/, skills/, dokumen komunitas upstream.
- Dipertahankan, perlu keputusan: Flux Connect (terima file dari ponsel) dan target Linux/macOS.
- Microsoft Store: tidak ditemukan referensi `ms-windows-store` / `apps.microsoft` di source.
- Animasi: logo (masuk, hover, kilau sekali), perpindahan halaman dan tema, menu/flyout/tooltip/item list, fade warna navigasi dan kartu, progress bar. Hormati Reduce Motion; tanpa loop atau timer baru. Dialog belum punya animasi khusus.
- Tidak ada dependency NuGet yang dihapus.
- Folder data dan identitas berubah; instalasi lama tidak dimigrasikan.
- Belum dijalankan: restore, build Debug/Release, unit test, aplikasi, pengujian fungsi, perbandingan visual. Test yang menyebut fitur terhapus perlu disesuaikan.
