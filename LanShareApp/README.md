<div align="center">

# LAN Share

**The offline-first two-way file transfer app for Windows & mobile**

LAN Share runs an embedded Kestrel web server inside a Windows Forms desktop app, transfers multi-gigabyte files across your local Wi-Fi, Hotspot, or USB cable, and never sends a single byte to the internet.

</div>

---

## Table of Contents

- [Overview](#overview-)
- [Features](#features-)
- [Architecture](#architecture-)
- [Tech Stack](#tech-stack-)
- [Building & Running](#building--running-)
- [Transfer Workflow](#transfer-workflow-)
- [Privacy & Offline Security](#privacy--offline-security-)
- [Contributing](#contributing-)

---

## Overview 🌌

Most file-sharing tools either force you through cloud servers, throttle speeds over the internet, or require installing separate apps on every device. **LAN Share** embeds an ASP.NET Core (Kestrel) server directly inside a minimal Windows desktop app so your laptop and any phone, tablet, or computer on the same local network can exchange files directly—with no login, no cable-only lock-in, and no internet required.

Everything runs fully offline — there's no external server to trust, because there isn't one.

---

## Features ✨

**Offline by default & local-only**  
All UI assets, API routes, and QR generators run locally on `http://0.0.0.0:5050` with zero external scripts, zero CDNs, and zero NuGet packages. Works over Wi-Fi, phone hotspot (Mobile Data OFF), or USB Tethering (Wi-Fi & Data OFF).  
`Zero Internet` · `Local IPv4` · `Embedded Fallback UI`

**Zero-copy laptop sharing**  
Drag and drop files directly onto the Windows window (or click to browse). Laptop files are linked in memory (`ShareLocalFileAsync`) and streamed straight from their original disk path—sharing a 2.6 GB video takes milliseconds and uses zero extra disk space.  
`Instant Share` · `Zero Disk Duplication` · `Drag & Drop`

**High-throughput & resumable multi-GB transfers**  
Tuned with `1 MB` sequential `FileStream` buffers and `4 MB` Kestrel socket buffers (supporting transfers up to `10 GB` with rate throttling disabled). Phone → Laptop uploads stream in `4 MB` chunks (`POST /api/upload-chunk`) with up to 5 automatic retries, live `MB/s` speed, and `ETA`. Laptop → Phone transfers include `ETag`, `Last-Modified`, and HTTP `206` range resume—plus `?view=1` inline streaming.  
`4 MB Chunked Upload` · `HTTP 206 Resume` · `Live Speed & ETA`

**Offline QR codes on both sides**  
Built-in ISO/IEC 18004 QR encoders (`OfflineQrCodeGenerator` in C# and `OfflineQr` in JavaScript) render crisp Black-on-Cream scannable codes on both the Windows app and the mobile web client so any device can join with one camera scan.  
`ISO/IEC 18004` · `Desktop & Mobile QR` · `Zero External Libs`

**Smart network detection**  
`NetworkHelper` automatically scores active `Wi-Fi`, `Mobile Hotspot` (`192.168.137.1`), and `USB Tethering` (`Ethernet`) adapters while filtering out loopback and virtual adapters, auto-refreshing the connection URL and QR code on `NetworkChange.NetworkAddressChanged`.  
`Auto IPv4` · `Hotspot Ready` · `USB Tethering`

**Installable across every device**  
Includes PWA endpoints (`/manifest.webmanifest`, `/icon.svg`) for installing on Android, iOS, macOS, and Linux, plus an accompanying Windows setup builder in `../LanShareInstaller`.  
`Windows Setup` · `Mobile PWA` · `Cross-Device`

**A quieter Black & Cream aesthetic**  
A matte `#0B0B0C` obsidian canvas, `#141416` charcoal cards, `#F5EFE6` warm cream accents, and a double-buffered desktop file table showing live `Mobile` and `Laptop` transfers with minimal, purposeful controls.  
`Black & Cream Palette` · `Double-Buffered Grid` · `Minimal UI`

---

## Architecture 🧭

```text
LanShareApp/
├── LanShareApp.csproj          # net8.0-windows + Microsoft.AspNetCore.App + embedded fallback UI
├── Program.cs                  # STA entry point wiring SharedFolderService, LanServerHost, MainForm
├── Forms/
│   ├── MainForm.cs             # Desktop logic, drag-and-drop, QR dialog, auto network refresh
│   └── MainForm.Designer.cs    # Minimal Black & Cream WinForms layout
├── Server/
│   ├── LanServerHost.cs        # Kestrel lifecycle (0.0.0.0:5050, 4 MB buffers, 10 GB limit)
│   ├── FileTransferRoutes.cs   # Minimal API routes, Range/ETag resume, PWA manifest & icon
│   └── NetworkHelper.cs        # Local IPv4 interface scorer + offline ISO/IEC 18004 QR encoder
├── Services/
│   └── SharedFolderService.cs  # Zero-copy file linking, 1 MB chunked/streaming I/O, path safety
└── WebClient/
    └── mobile-ui.html          # Self-contained mobile PWA with chunked upload, speed & ETA, QR
```

---

## Tech Stack 🛠️

| Layer | Technology |
| :--- | :--- |
| **Language & Runtime** | C# / `.NET 8` (`net8.0-windows`) |
| **Desktop UI** | Windows Forms (`UseWindowsForms`) |
| **Embedded Server** | ASP.NET Core Kestrel (`Microsoft.AspNetCore.App`) |
| **HTTP & Streaming** | Minimal APIs, `MultipartReader`, `Results.File` (`Range` + `ETag`) |
| **Storage & Watching** | `FileStream` (`1 MB`, `SequentialScan`), `FileSystemWatcher`, `ConcurrentDictionary` |
| **Networking & QR** | `System.Net.NetworkInformation`, custom ISO/IEC 18004 QR encoders (C# & JS) |
| **Mobile Client** | Vanilla HTML5, CSS3, ES6 (`XMLHttpRequest`, `fetch`, `<canvas>`, Web App Manifest) |

---

## Building & Running 🔨

**Prerequisites:** Windows 10/11 and [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (or newer compatible .NET SDK).

```powershell
# Build and run from LanShareApp/
dotnet build --no-restore
dotnet run --no-restore
```

Publish a Release build:

```powershell
dotnet publish -c Release -o ..\LanShareRelease
```

---

## Transfer Workflow 📦

1. Connect both devices over **5 GHz Hotspot/Wi-Fi** (`20–45 MB/s`), **USB Tethering** (`30–45+ MB/s`), or **2.4 GHz Wi-Fi** (`4–9 MB/s`).
2. Launch **LAN Share** on Windows and scan the **QR code** (or open `http://<LAN-IP>:5050`) on your phone.
3. **Laptop → Phone**: Drag and drop files into the **SHARE TO MOBILE** box (or click it to browse). On your phone, tap **Save** to download to device storage or tap the **file name** to stream inline.
4. **Phone → Laptop**: Tap **Tap to select files** → **Send Files**. Incoming files save to `%USERPROFILE%\Downloads\LanShare` (changeable via **Change Folder**) and appear live in the **FILES** table.

---

## Privacy & Offline Security 🛡️

- **Zero analytics or tracking** — no external scripts, CDNs, or telemetry calls anywhere in the codebase.
- **No account or internet required** — works completely offline over Wi-Fi, Hotspot, or USB Tethering.
- **Path traversal protection** — `SharedFolderService.TryResolveSafePath` blocks `..`, directory separators, invalid filename characters, and Windows reserved device names (`CON`, `NUL`, `COM1`, etc.), and enforces root containment via `Path.GetFullPath`.
- **Non-destructive sharing** — unsharing a linked laptop file removes only the share reference and leaves your original file untouched; incoming mobile uploads automatically avoid overwriting existing files (`name (1).ext`).

> [!TIP]
> If your phone shows **Offline** or cannot reach `http://<LAN-IP>:5050`, allow TCP port `5050` in Windows Defender Firewall from an elevated PowerShell prompt:
> ```powershell
> New-NetFirewallRule -DisplayName "LAN Share (TCP 5050)" -Direction Inbound -Protocol TCP -LocalPort 5050 -Action Allow -Profile Any
> ```

---

## Contributing 🤝

Issues and pull requests are welcome. For larger changes or new features, open an issue first to discuss the design before submitting a PR.
