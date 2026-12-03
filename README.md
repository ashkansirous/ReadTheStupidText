# Read The Stupid Text

A lightweight Windows 11 tray utility that reads selected or copied text aloud
at a user-chosen speed (a continuous 0.5×–2.0× slider, plus quick presets), with
a small control beside the clock to pause/resume and change speed and voice.
Built as a WinUI 3 packaged (MSIX) app for distribution through the Microsoft Store.

> Repo / package id is `ReadTheStupidText`; the product display name is **Read The Stupid Text** (Microsoft Store ID `9NGT1BN1H92V`).

## Download

[![Get it from the Microsoft Store](https://img.shields.io/badge/Microsoft%20Store-Read%20The%20Stupid%20Text-0078D4?logo=microsoft-store&logoColor=white)](https://apps.microsoft.com/detail/9NGT1BN1H92V)
[![Latest release](https://img.shields.io/github/v/release/ashkansirous/ReadTheStupidText?filter=rtst-v*&sort=semver&label=latest%20release)](https://github.com/ashkansirous/ReadTheStupidText/releases/latest)

**[Microsoft Store →](https://apps.microsoft.com/detail/9NGT1BN1H92V)** is the recommended install (the Store signs and updates it for you). The GitHub release MSIX below is for testing/sideload.

Grab the MSIX from the **[latest release](https://github.com/ashkansirous/ReadTheStupidText/releases/latest)** — `…-x64.msix` for most PCs, `…-ARM64.msix` for Arm devices. Each release is produced by CI and tagged `rtst-v<x.y.z>` (Dino Reader's are `dino-v<x.y.z>`).

> These packages are **unsigned** (the Microsoft Store signs on publish), so the **[Store install](https://apps.microsoft.com/detail/9NGT1BN1H92V)** is the recommended path. To sideload a release `.msix` instead, a trusted certificate is required — see [`STORE.md`](STORE.md). Every merge to `main` that changes app code cuts a new `rtst-v*` release automatically.

**Android and iPhone/iPad:** Android is live on [Google Play](https://play.google.com/store/apps/details?id=uk.sirous.readthestupidtext); iPhone/iPad is on TestFlight; there is no direct APK download. Windows is Store-only.

**Android first launch:** the app asks for a language and downloads the ~145 MB voice pack (Wi-Fi advised). The phone's own voice reads until it arrives, and the app works offline afterwards.

**Android features (Slices 47-54):** natural voices in fifteen languages (Supertonic, Piper for Farsi, MeloTTS for Chinese), each downloaded as a pack (Farsi offers four voices, Ganji Adabi by default, in one download of about 61 MB; a phone with the old pack updates itself on Wi-Fi); reading starts almost instantly for pasted or opened text because the first sentences are prepared while you look at it and heard sentences are cached; the interface is available in fifteen languages (en, fa, fr, es, pt, zh, ar, ru, ja), right-to-left for Farsi and Arabic; scanned text in Arabic, Farsi, Russian, Chinese and Japanese is recognised on the phone with a downloaded model; and pasted or scanned text can be translated into your language before reading ("Translate to <language>" on the reader). Nothing you read leaves the device.

**iOS:** the iOS app has the neural voice (after the pack download), camera scanning with on-device text recognition, background audio, fifteen languages of voices, the head start, per-language text recognition and localised permission prompts (translation is Android-only for now).

**Dino: Kids Books & Stories** (live on the [Microsoft Store](https://apps.microsoft.com/detail/9N9VHRLCZXN5) and the [App Store](https://apps.apple.com/gb/app/id6825053435); Android is on the Google Play production track, not public yet): a kids' story reader that reads each character in their own voice (with a narrator picker); it builds from `src/Dino/DinoReader.App`. It has a story gallery and a grown-up area (a hold, then a sum) to add stories by typing, pasting or opening a file, and to edit or delete them; a text mode and a picture mode with a highlight that follows each sentence (on scanned or PDF stories it shows the real pages); and a cast screen to pick the narrator, choose voices, preview them and merge two names that are the same character. It ships four starter stories, readable in any of the fifteen languages (your own stories translate on Android), lets grown-ups browse and download free curated stories from the in-app store (nothing about the user is sent), and saves or restores all stories as one backup file; a first run asks for the language. It works in fifteen languages, with right-to-left layout for Farsi and Arabic.

## Status

Early development. See [`plan.md`](plan.md) for the vertical-slice roadmap and
[`scope.md`](scope.md) for the high-level scope. Work is tracked as GitHub
issues (one *story* per slice, *tasks* as sub-issues) on the **ReadTheStupidText**
Projects board.

All planned slices are implemented: hotkey/auto-read at a continuous 0.5–2.0×
speed, a left-click tray control panel, launch-at-startup, local **neural voices**
(sherpa-onnx + Supertonic-3, bundled), reading an uploaded **.txt or .pdf file**
aloud (Upload button / tray "Read file…", more file types landing in later slices),
and CI packaging. The app is **published and live on the Microsoft Store**
([install it here](https://apps.microsoft.com/detail/9NGT1BN1H92V)).
The shipped MSIX bundles the .NET runtime (self-contained), so there's nothing to
install first; see [`STORE.md`](STORE.md) for the Store/deployment details. The Windows app's UI is available in 9 languages. It can also translate what it reads into your language, fully offline (fr/es/pt/zh/ar/ru, plus to English from ja). It asks you to update when your version is too old.

## Reading from the console & other apps (important)

There are three ways text reaches the reader, and which ones work depends on the
app you're reading from:

| Trigger | When it fires | Works in |
| --- | --- | --- |
| **Auto-read on selection** | You select text (no copy needed) | Apps that expose **UI Automation** text — most browsers (Chrome/Edge), Word, Notepad, many WinUI/WPF apps |
| **Auto-read on copy** | You copy text (Ctrl+C) while auto-read is on | **Any** app, including the console |
| **Global hotkey `Ctrl+Win+R`** | You press the hotkey | **Any** app — always available |

**Console / terminal limitation.** The **console** (Windows Terminal, PowerShell,
`cmd`) and some editors (e.g. Visual Studio's code editor) **do not expose a text
selection to Windows**, so *selecting* text in them triggers nothing — there is no
OS signal to react to. This is a Windows limitation, not a bug. To read from the
console, do one of:

1. **Copy** the text (Ctrl+C, or right-click → Copy) — with auto-read on, the copy
   is read aloud. **Best for reading Claude Code output in Windows Terminal.**
2. Enable **"Automatically copy selection to clipboard"** in Windows Terminal
   (Settings → Interaction, `copyOnSelect`). Then merely *selecting* text copies it,
   so it's read automatically.
3. Press the **global hotkey `Ctrl+Win+R`**, which copies the focused selection and
   reads it regardless of the app.

Notes:
- Auto-read on copy (and on selection) is gated by the **Auto-read** toggle (tray
  menu / control panel). With auto-read **on**, *any* copy is read — including text
  you copied only to paste elsewhere.
- The **activity log** (right-click tray → *Show activity log*) is the diagnostic:
  if a read produces no row, the app gave no signal (use copy or the hotkey).

## Tech stack

- **.NET 11** + **C#**
- **WinUI 3** / **Windows App SDK 1.8** (packaged, single-project MSIX)
- WinRT `Windows.Media.SpeechSynthesis` + `MediaPlayer` for text-to-speech
- `H.NotifyIcon.WinUI` for the notification-area (tray) icon *(added in a later slice)*

## Project structure

```
ReadTheStupidText.slnx
src/
  ReadTheStupidText.App/             WinUI 3 single-project MSIX app (UI, DI wiring)
  Sirous.Reading.Application/     Use cases / orchestration (net11.0)
  Sirous.Reading.Domain/          Entities, value objects, enums — no framework deps (net11.0)
  Sirous.Reading.Infrastructure/  TTS, clipboard, UIA, OS integration (net11.0-windows)
```

Dependency direction is one-way: `App → Application → Domain` and
`Infrastructure → Application/Domain`.

## Prerequisites

- Windows 11
- .NET 11 SDK
- Windows App SDK 1.8 (restored via NuGet)

The WinUI project template comes from the
`Microsoft.WindowsAppSDK.WinUI.CSharp.Templates` pack:

```bash
dotnet new install Microsoft.WindowsAppSDK.WinUI.CSharp.Templates
```

## Build & run

```bash
# Build the app (its project references pull in and build the class libraries)
dotnet build src/Rtst/ReadTheStupidText.App/ReadTheStupidText.App.csproj -p:Platform=x64

# Run the app
dotnet run --project src/Rtst/ReadTheStupidText.App/ReadTheStupidText.App.csproj -p:Platform=x64
```

> Build the **app project**, not `ReadTheStupidText.slnx`. The class libraries are
> `AnyCPU` while the WinUI app is `x86;x64;ARM64`, so a solution-level
> `-p:Platform=x64` is rejected as an invalid solution configuration. Building
> the app project builds the whole dependency graph with correct per-project
> platform mapping. Always pass `-p:Platform=x64` (or `arm64`).

The neural voice model is large and stored in **Git LFS**, so install
[Git LFS](https://git-lfs.com/) (`git lfs install`) before cloning, or run
`git lfs pull` after clone, so `src/Rtst/ReadTheStupidText.App/VoiceModel/` holds the
real model files (not pointers).

## Continuous integration

`release-rtst.yml` (Read The Stupid Text) and `release-dino.yml` (Dino Reader) run on every push to `main` that touches their files; each calls `release-shared.yml` and then a reusable workflow per
platform (`windows.yml`, `android.yml`, `ios.yml`, and Dino's `dinoreader-*.yml`); each platform workflow also runs
on its own pull requests. Only the platforms a change touches are built: shared code
builds all of them, `App`/`Infrastructure` only Windows, and `Mobile` Android and/or
iOS. Docs-only changes build nothing. PRs are compile-and-test checks only. On
`main`, the affected builds (unsigned MSIX x64 + ARM64, signed Android `.aab` + `.apk`,
signed iOS `.ipa` for TestFlight) are uploaded straight to that merge's GitHub
Release. iOS: Read The Stupid Text ships to TestFlight from CI (testers are added in
App Store Connect). Android: Scan opens Google's document scanner (multi-page) and
needs Google Play services. CI uploads **no Actions artifacts**, to stay inside the
account's Actions storage quota. See [`STORE.md`](STORE.md) for
packaging, capability justification, third-party licenses, and the Store
submission steps.

## Landing site

The landing page and privacy policy live in `site/` and are served by a Cloudflare Worker; `npm run dev` previews them, `npm run deploy` publishes. The Dino: Kids Books & Stories site is `https://elinsoft.co.uk/dino` (privacy page: `https://elinsoft.co.uk/dino/privacy`); `https://dinoreader.sirous.uk` redirects there and still serves the apps' API. See `docs/DEPLOYING.md`.

## Privacy

Read The Stupid Text has no accounts, and your text, files and scans never leave
the device. Network use is the voice pack download and small anonymous counts
(like "a French text was read": no names, no ids, nothing you read), which you can
switch off in the app's settings (the control panel on Windows). See
[`PRIVACY.md`](PRIVACY.md).

## License

[MIT](LICENSE) © Ashkan Sirous. You may use, modify, and redistribute this
software — including commercially — provided the copyright and permission
notice are kept.
