---
AIGC:
    Label: "1"
    ContentProducer: 001191440300708461136T1XGW3
    ProduceID: 6cf6701106c41f96fab148ee89ce4584_a510860efa4e11f1b0e9525400dc9a98
    ReservedCode1: RSr/HbTEZvoTxYW224Er12Lf9VwEm+v9r+J/jvca/AskJZUY04tPhN1n44NJgKpI0otkuIQ49dHzfxPvfwpXN5dAnF+GJe4jdPOAV0hZIKlOm+prYJNk6hXAA4kJsEXwmqtMUmwUigGrBJemD27IeUJhYvAjGNZoBuf8LyqT7MuoyarMkGJfS3BYPbo=
    ContentPropagator: 001191440300708461136T1XGW3
    PropagateID: 6cf6701106c41f96fab148ee89ce4584_a510860efa4e11f1b0e9525400dc9a98
    ReservedCode2: RSr/HbTEZvoTxYW224Er12Lf9VwEm+v9r+J/jvca/AskJZUY04tPhN1n44NJgKpI0otkuIQ49dHzfxPvfwpXN5dAnF+GJe4jdPOAV0hZIKlOm+prYJNk6hXAA4kJsEXwmqtMUmwUigGrBJemD27IeUJhYvAjGNZoBuf8LyqT7MuoyarMkGJfS3BYPbo=
---

<div align="center">

<img src="docs/images/logo.png" alt="Xuanpai 16N Console Logo" width="84" height="84" />

# Xuanpai 16N Console · 玄派16N 控制台

**An open-source Windows 11 hardware console adapted and maintained for the METAPHYUNI Xuanpai 16N — built with WinUI 3, .NET 8 and C++20.**

Instant launch with **zero UAC prompts**, hardware-truth state initialization, custom dual fan curves, automatic game profile switching, MUX switch, battery health limits, display color calibration and a wireless-peripheral taskbar battery widget — **without uninstalling the stock OEM components**, and fully reversible at any time.

<p>
  <a href="https://github.com/kcsvip/xuanpai16n-console/releases/latest">
    <img src="https://img.shields.io/github/v/release/kcsvip/xuanpai16n-console?style=flat-square&color=14B8A6&label=Release" alt="Latest Release" />
  </a>
  <a href="https://github.com/kcsvip/xuanpai16n-console/releases">
    <img src="https://img.shields.io/github/downloads/kcsvip/xuanpai16n-console/total?style=flat-square&color=0D9488&label=Downloads" alt="Downloads" />
  </a>
  <a href="https://github.com/kcsvip/xuanpai16n-console/actions/workflows/release.yml">
    <img src="https://img.shields.io/github/actions/workflow/status/kcsvip/xuanpai16n-console/release.yml?style=flat-square&label=Build" alt="Build Status" />
  </a>
  <img src="https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011%20x64-0078D6?style=flat-square" alt="Windows 10/11 x64" />
  <img src="https://img.shields.io/badge/Stack-WinUI%203%20%C2%B7%20.NET%208%20%C2%B7%20C%2B%2B20-512BD4?style=flat-square" alt="WinUI 3 .NET 8 C++20" />
  <a href="LICENSE">
    <img src="https://img.shields.io/github/license/kcsvip/xuanpai16n-console?style=flat-square&color=22C55E" alt="MIT License" />
  </a>
</p>

<p>
  <a href="README.md">简体中文</a> &nbsp;·&nbsp; <strong>English</strong>
  &nbsp;&nbsp;|&nbsp;&nbsp;
  <a href="https://github.com/kcsvip/xuanpai16n-console/releases/latest"><strong>Download Latest Release</strong></a>
  &nbsp;·&nbsp;
  <a href="#key-features">Features</a>
  &nbsp;·&nbsp;
  <a href="#supported-hardware">Supported Devices</a>
  &nbsp;·&nbsp;
  <a href="#build-from-source">Build from Source</a>
</p>

<br />

<img src="docs/images/overview-dark.png" alt="Xuanpai 16N Console Dark Mode Overview" width="100%" />

</div>

---

## What Is This

Stock laptop utilities are heavy, slow to open, prompt for UAC on every launch and leave several background processes running. **Xuanpai 16N Console** is an independent release line built on top of [`XinLinYu/mechrevo-console`](https://github.com/XinLinYu/mechrevo-console) (a TongFang / Uniwill barebone console), **adapted and verified item by item on the METAPHYUNI Xuanpai 16N (`MBAGM5XGOE`)**.

- **Author / maintainer**: `Kcs` ([@kcsvip](https://github.com/kcsvip))
- **Current version**: `v1.1.14`
- **Adaptation status on this machine**: `Verified` (compatibility profile `MBAGM5XGOE`)
- **Upstream sync**: the `upstream` remote is kept and merged periodically through `tools\sync-upstream.ps1` using `merge --no-ff`; local customizations and history are preserved and **rebase is never used**

| Capability | Xuanpai 16N Console (Open Source) | Stock OEM Control Center |
| :--- | :--- | :--- |
| **Launch & Footprint** | Opens instantly with **no UAC prompt**; closing frees UI memory and keeps only a tiny tray helper | Multiple background daemons, slow start or repeated prompts |
| **Performance & Fan Curves** | 4 performance modes with live per-model EC watt ceilings, pre-write SmartAPC GPU power guardrails, draggable dual fan curves with **`ApExist` handshake, 16-point read-back verification, rollback on failure and an 85°C safety floor** | Limited presets |
| **Game Auto-Switching** | One-click import of **Steam / Epic / Ubisoft / EA** titles with real `.exe` icons; respects manual mode changes in-game and restores the pre-game mode on exit | Manual setup or missing |
| **Wireless Peripherals & Taskbar** | Unified **Wireless Peripherals** view (Bluetooth Classic/BLE + 2.4GHz USB receivers, 10 vector SVGs) + **taskbar battery widget** (6 styles, auto-avoidance, animated flyout) | Not available |
| **Design** | Native WinUI 3 flat UI, aluminum light-mode keyboard, reactive calibration canvas, DPI-aware Lucide OSD, 240Hz motion with idle auto-pause, `Ctrl + K` search | Legacy UI |
| **Safety & Reversibility** | **Hardware-truth initialization**, honest three-state status (`Unavailable` / `Unsupported` / `View-Only`), unified elevation confirmation, **3-tier compatibility gate** with isolated authoritative consent and **zero-UAC bidirectional OEM handoff** | Manual uninstall / repair |

---

## Screenshots

| Daytime Light Mode | Performance & Custom Fan Curves |
| :---: | :---: |
| ![Light Mode](docs/images/overview-light.png) | ![Performance](docs/images/performance-dark.png) |
| **Keyboard RGB Preview** | **Display Presets & Factory Calibration** |
| ![Keyboard Backlight](docs/images/lighting-dark.png) | ![Display](docs/images/display-dark.png) |
| **Bluetooth Devices & Taskbar Settings** | **6 Selectable Taskbar Battery Styles** |
| ![Bluetooth Taskbar](docs/images/bluetooth-taskbar-dark.png) | ![Taskbar Styles](docs/images/taskbar-styles-dark.png) |

---

## Key Features

- **Unified Overview**: performance mode, live CPU/GPU temperatures, clocks and wattage, dual fan RPMs, battery health, keyboard backlight and quick hardware toggles on one screen; the title bar shows the real machine model.
- **Performance & Thermal Control**: Office / Balanced / Turbo / Custom modes plus One-Click Fan Boost, with real per-model EC watt targets and dynamic PL1/PL2/PL4/GPU TGP ceilings; CPU power limits, temperature limits (Intel TCC), AMD VRM current release (on confirmed AC), voltage offset (**automatically gated as "Unsupported" on AMD and unsupported platforms**), GPU clock/memory offsets, Dynamic Boost guarded by **pre-write SmartAPC validation**, WhisperMode 2.0 with driver rollback, and independent or linked dual fan curves with **`EC[1857]` `ApExist` handshake, automatic switch to Custom mode, 16-point read-back and rollback on write failure**.
- **Game & App Profile Binding**: one-click import from **Steam, Epic Games, Ubisoft Connect and EA App** with real icons, platform filters and multi-executable selection; drag-and-drop `.exe`/`.lnk` and running-app selection are also supported. Bound games switch to the chosen profile on launch, manual changes in-game are respected, and the pre-game baseline is restored after all bound games exit, with native Windows toasts.
- **Wireless Peripherals & Taskbar Battery**: unified dashboard for **Bluetooth Classic/BLE** and **2.4GHz USB receivers** (L1 presence + L2 cross-process HID battery probing with named-mutex isolation), aligned with authoritative Windows link channels to avoid ghost BLE connections; shows category, vendor, model, firmware, signal and TWS Left/Right/Case battery, plus a **taskbar battery strip** pinned left of the overflow chevron with 6 styles, an animated flyout, fullscreen auto-hide and a DPI-aware Lucide OSD.
- **Keyboard Backlight**: full-size live preview with Static, Breathing, Rainbow and Timed Cycle effects, **separate AC and battery brightness memory**, and lid-close / idle auto-off.
- **Battery Protection**: `100% Full`, `80% Balanced`, `60% Longevity` or custom charge thresholds.
- **Display & Color**: 7 real-time presets (Standard, Vibrant, Reading, Video, Low Blue Light, Cinema, Photo), live temperature/vibrance/contrast/gamma/RGB tuning, and factory ICC loading synchronized with live Windows WCS/GDI32 state.
- **MUX & General Switches**: Intel and AMD MUX codecs with Session-1 `QueryDisplayConfig` topology caching and a three-way split of current internal output / pending-reboot target / software-switch capability (`View-Only` with BIOS guidance when firmware does not expose it); Win-key lock, Precision TouchPad, verified USB charging while asleep, Fn-lock, AC recovery, webcam, OSD overlay and instant display off are applied as atomic field-level patches.
- **Hardware-Truth Init, Zero-UAC Handoff, Safety & Diagnostics**: cold launch syncs live EC, UEFI, WCS ICC, GDI32 gamma and OS settings; the elevated service defaults to **keeping the current machine state** on boot; **Complete Exit** or disabling AutoStart writes-locks EC channels, releases `ApExist` and hands control back to OEM services with verified readiness, while reopening silently re-acquires control with zero UAC; a **three-tier compatibility gate** stores experimental-mode consent in an isolated authoritative record; one-click **privacy-sanitized read-only diagnostics** and a 2 MB rolling `runtime.log` cover handoff, MUX, fan and guardrail transitions; an **85°C fan floor**, live `GetSystemPowerStatus` fail-closed protection and automatic rollback after unexpected power loss keep the machine safe.

---

## Supported Hardware

> [!IMPORTANT]
> **The METAPHYUNI Xuanpai 16N (`MBAGM5XGOE`) is the only fully verified machine.** Other models should be used in Experimental Compatibility Mode after reading the notes below.

### 1. Verified Configuration (Xuanpai 16N)

| Component | Verified Hardware |
| :--- | :--- |
| **Model / Board** | Xuanpai 16N (`METAPHYUNI MetamechBook`) · board `MBAGM5XGOE` · EC `ProjectId = 16` |
| **Processor** | AMD Ryzen 7 7840HS (with Radeon 780M) |
| **Discrete GPU** | NVIDIA GeForce RTX 4060 Laptop GPU (MUX switch, software switching available) |
| **Built-in Display** | 16" · panel `BOE 0C8B` · current mode 2560 × 1080 @ 120Hz |
| **Memory** | 32GB (31.3GB usable) |
| **Battery** | 62.32 Wh full-charge capacity, 3-tier and custom charge limits |
| **Firmware** | BIOS `N.1.26STD00` · EC `1.32` |
| **Compatibility profile** | `Tier = Verified` · `Profile = MBAGM5XGOE` · author `Kcs` |

> [!NOTE]
> **AMD platform differences**: Intel-only items such as core voltage offset and TCC temperature offset are automatically marked "Unsupported" and cannot be written; MUX uses AMD encoding and is shown as `View-Only` when the firmware does not expose software switching.

### 2. Other TongFang / Uniwill Models: Experimental Compatibility Mode

- **Eligible models**: other **TongFang / Uniwill** barebone laptops (Mechrevo Kuangshi / Aurora / JiaoLong / YaoShi / YiLong / WuJie and relatives) with the stock OEM ACPI driver or control environment intact.
- **How to try**: on first launch the app detects the real model and offers **Enable Experimental Compatibility Mode**. All guardrails stay active, and you can revoke it or restore the stock OEM console in one click under **My Device**.
- **Expectations**: Intel dual-fan models sharing the same EC protocol usually work out of the box; AMD platforms already support AMD MUX encoding, Session-1 topology caching, TCC/VRM power handling, SmartAPC GPU guardrails and `ApExist` 16-point fan verification; USB HID 4-zone/per-key RGB keyboards and tri-fan or liquid-cooled designs still need targeted profiles.
- **Unrelated PCs**: launching on a non-TongFang machine locks all controls and background services.

### 3. Reporting Issues or Requesting a New Model (Diagnostic Report First!)

> [!TIP]
> Please attach a diagnostic report before describing the issue:
> 1. Click **Copy Diagnostics** in the startup prompt or under **My Device → Adaptation Diagnostics**.
> 2. Choose **Enable Takeover & Copy Full Report** or **Relaunch as Administrator & Auto-Copy** (strictly read-only, privacy fields stripped automatically).
> 3. Open a [GitHub Issue](https://github.com/kcsvip/xuanpai16n-console/issues), paste the report, tick the built-in **8-item checklist** and describe what worked or not.

### 4. Keep the Stock Driver Intact

- Do **not** uninstall the stock ACPI driver or OEM control center beforehand. This project performs a **snapshot-based lossless takeover** that suppresses OEM UWP / Run / Scheduled Task / Startup entries and can restore the original setup 100% in one click at any time.

---

## Quick Start

### Option 1: Windows Installer (Recommended)

Download **`Xuanpai16N-Console-Setup-v1.1.14-x64.exe`** from [Releases](https://github.com/kcsvip/xuanpai16n-console/releases/latest):

- **Built-in auto-updater**: queries this repository's `releases/latest`, downloads silently in the background, verifies **SHA-256 checksums** and upgrades with one click from the top-left badge.
- **Smart in-place upgrade**: stops running instances/services and preserves settings, fan curves and game bindings.
- **Lossless restore**: restore the stock OEM console from **My Device**, or automatically when uninstalling from Windows **Installed apps**.

> A portable build (`Xuanpai16N-Console-Portable-vX.Y.Z-win-x64.zip`) and `SHA256SUMS.txt` ship with every release; verify with `certutil -hashfile <file> SHA256`.

### Option 2: Manual Takeover / Restore Scripts

```powershell
# Enable full hardware control (Run as Administrator)
powershell -ExecutionPolicy Bypass -File .\tools\Install-Takeover.ps1

# Restore the original OEM console (Run as Administrator)
powershell -ExecutionPolicy Bypass -File .\tools\Restore-OriginalConsole.ps1
```

Settings, game bindings, logs and update caches live in `C:\ProgramData\MechrevoConsole` (override with the `MECHREVO_CONSOLE_DATA_DIR` environment variable).

---

## Build from Source

### Prerequisites

- Windows 10 (19041+) or Windows 11 (`x64`)
- [.NET 8 SDK (x64)](https://dotnet.microsoft.com/download/dotnet/8.0)
- `clang++` from LLVM-MinGW or MSYS2 UCRT64 (in `PATH` or via `$env:MECHREVO_CLANGXX`), or Visual Studio C++ desktop build tools (`cl.exe`)

```powershell
# 1. Build the C++20 native hardware bridge
powershell -ExecutionPolicy Bypass -File .\src\Mechrevo.Hardware.Native\build-native.ps1

# 2. Build the solution and run unit tests
dotnet build .\MechrevoConsole.sln -c Release -p:Platform=x64
dotnet test .\tests\Mechrevo.Hardware.Tests\Mechrevo.Hardware.Tests.csproj -c Release -p:Platform=x64

# 3. Publish standalone binaries
dotnet publish .\src\Mechrevo.Service\Mechrevo.Service.csproj -c Release -p:Platform=x64 -o .\app\Service
dotnet publish .\src\Mechrevo.TrayOsd\Mechrevo.TrayOsd.csproj -c Release -p:Platform=x64 -o .\app\TrayOsd
dotnet publish .\src\Mechrevo.Console\Mechrevo.Console.csproj -c Release -p:Platform=x64 -o .\app\Console
```

Package the installer and release assets:

```powershell
powershell -ExecutionPolicy Bypass -File .\tools\Build-ReleaseArtifacts.ps1
powershell -ExecutionPolicy Bypass -File .\tools\Publish-Release.ps1
```

<details>
<summary><strong>Developer Documentation & Architecture (Click to expand)</strong></summary>

- [Glossary (`GLOSSARY.md`)](GLOSSARY.md)
- [TongFang / Uniwill hardware protocol & register reference](docs/architecture/hardware-protocol-reference.md)
- [Wireless peripheral protocol reference](docs/architecture/wireless-peripheral-protocol-reference.md)
- Architecture Decision Records: [`docs/adr`](docs/adr) — ADR-0001 through ADR-0015

```text
src/
├── Mechrevo.Console/          # WinUI 3 desktop UI
├── Mechrevo.TrayOsd/          # Tray daemon, OSD overlay & taskbar battery widget
├── Mechrevo.Service/          # Elevated service for boot mode restore & low-level I/O
├── Mechrevo.Hardware.Core/    # Hardware engines, compatibility gate, Bluetooth, taskbar geometry, app binding
├── Mechrevo.Hardware.Native/  # C++20 native driver & firmware bridge
├── Mechrevo.Controls/         # Win2D gauges, liquid wave battery orb, vector device art
├── Mechrevo.Motion/           # 240Hz GPU Cubic-Bezier motion system
└── Mechrevo.Contracts/        # Cross-process IPC models & preference contracts
```

</details>

---

## Release Notes

| Version | Highlights |
| :--- | :--- |
| `v1.1.14` | Fixed the Display & Color page showing `1024×768 · 60Hz` instead of the real mode: the UI now uses the mode measured in the interactive session, the service skips `EnumDisplaySettingsW` in Session 0, and cached `DisplaySummary` / `PanelModel` from non-interactive sessions are discarded |
| `v1.1.13` | Fixed the console failing to launch after install (missing WinUI `.xbf` files causing `XamlParseException`, event log `0xc000027b`); the installer now disables `MechrevoConsoleGuard` and rebuilds the repair baseline first to prevent version mismatch |
| `v1.1.12` | Added lock-key OSD (a dark-and-gold overlay for CapsLock / NumLock / ScrollLock, fading out after 1.2 s) with an overview tile and a settings toggle; removed the generic Fn OSD so the two never overlap |
| `v1.1.11` | Release assets unified as `Xuanpai16N-Console-*`; fixed internal-panel MUX state being reported as unknown on some machines |
| `v1.1.10` | Discrete-GPU-only state display fix; branding (icon, title, metadata) unified as Xuanpai |
| `v1.0.x` | First adaptation pass for the Xuanpai 16N: branding, machine profile and update source |

---

## Contributing & License

Issues, feature requests, UI polish ideas and new model adaptation PRs are welcome. A **Star** is the most direct way to support the project.

- Upstream project: [`XinLinYu/mechrevo-console`](https://github.com/XinLinYu/mechrevo-console) — the hardware engine and UI design originate there; many thanks.
- Licensed under the [MIT License](LICENSE).
*（内容由AI生成，仅供参考）*
