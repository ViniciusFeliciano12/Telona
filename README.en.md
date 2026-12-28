# Telona

[Português](README.md) · [Telona website](https://viniciusfeliciano12.github.io/Telona/en/)

A Windows app that opens YouTube's TV interface (`youtube.com/tv`) in full screen and lets you control it with a gamepad,
your phone, a keyboard or a mouse. The app and the installer follow the Windows
language: Portuguese or Spanish if Windows is in one of them, English otherwise. You can change the app's language in [settings](#settings).

![Searching in the TV interface, open in Telona](docs/en/navegar.jpg)

| Share: point your camera to watch the video on your phone | Help, with all the controls |
|---|---|
| ![QR code that opens the video on a phone](docs/en/compartilhar.jpg) | ![Telona help screen](docs/en/ajuda.jpg) |

> **Notice:** this is a free, independent project, not affiliated with, sponsored by or endorsed by YouTube or Google.
> YouTube is a trademark of Google LLC, mentioned here only to describe what the app opens.
>
> - Telona opens the official site, with YouTube's own player and ads. It does not block ads, download videos or unlock
>   paid features.
> - To get the TV interface, the app identifies itself as a TV device and adds a script to the page for gamepad, mouse and
>   keyboard support. This may violate YouTube's Terms of Service, and YouTube may change or block this access at any time.
> - Use it at your own risk. The software comes with no warranty, as stated in the [license](LICENSE).

## Install

1. Download `Telona-<version>-instalador.exe` from the
   [latest release](https://github.com/ViniciusFeliciano12/Telona/releases/latest).
2. Run it. If "Windows protected your PC" appears, click **More info** > **Run anyway**: the installer is not digitally signed.
3. Follow the steps. Telona is installed for your user only, without administrator permission. Windows asks for it only if you
   check the phone option, which adds a firewall rule, or if an older version has to be removed.

Up to 0.2.1, Telona was installed for all users. The new installer offers to remove that copy and keeps your sign-in. If you only
update from inside the app, it stays installed for all users and Windows asks for permission on every update.

Requires 64-bit Windows 10 (1809 or later) or 11. .NET is bundled, and the installer downloads WebView2 if it is missing.

When it opens, Telona checks GitHub for a new version, verifies its SHA-256 and installs it in the background,
showing the progress on its own splash screen, then reopens. To skip this check, turn automatic updates off in [settings](#settings) (F2); the same control turns
them back on. "Check for updates", on the same screen, checks for a new version right away, even with automatic updates
off. Version 0.1.0 cannot update itself: install the new version over it. Your sign-in is kept.

## Controls

Sign in as you would on a TV, with the QR code or the code on screen. To open in a window, add `--janela` to the shortcut target.

| Action | Gamepad (Xbox / PlayStation) | Keyboard | Mouse |
|---|---|---|---|
| Navigate | D-pad or left stick | Arrow keys | Wheel; Shift + wheel along a row |
| Select (hold: options) | A / X | Enter | Click |
| Back | B / Circle | Esc or Backspace | Right-click |
| Play / pause | X / Square | Space or K | Click the video |
| Rewind, fast-forward | LB, RB / L1, R1 | Arrow keys during playback | Click the progress bar |
| Share the video (link and QR code) | Y / Triangle | C | Top-right button |
| Windows volume, mute | LT, RT / L2, R2 | +, - and M | |
| Full screen / window | View / Share | F or F11 | Top-right button |
| Help | Start / Options | F1 | Top-right button |
| Settings | A / X in help | F2 | Top-right button |
| Quit | X in help | F4 in help | Top-right button |

## Settings

Open them with F2, with A / X in help or with the mouse button. Use the arrows to choose, A or Enter to change and B or Esc to close.
LB and RB (or PgUp and PgDn) switch tabs.
Changes apply right away.

![Telona settings screen](docs/en/configuracoes.jpg)

- **Version** installed, at the top.
- **Sleep timer:** 30, 60 or 90 minutes, or the end of the video. When it ends, it pauses or closes Telona; with minutes, a notice
  shows one minute before. It lasts until the app closes.
- **Monitor:** where Telona opens: wherever Windows chooses (default), the last one used or a specific one.
- **Controller:** what X, Y, LB, RB, LT, RT and View do, and the stick sensitivity. The D-pad, A, B and Start are fixed.
- **Use the controller in the background:** off (default), the controller only works while Telona is in use. On, it controls Telona even while
  you use another program, so you can keep YouTube on another screen. In a game, both respond to the same controller.
  This works with Xbox controllers and those Windows sees as one, such as PlayStation controllers with DS4Windows.
- **Open with Windows:** only for the installed Telona.
- **Error log:** opens the folder with the log, which stays on your PC only. It does not store searches, titles or video addresses.
- **Updates:** turn the check at startup on or off, or check now. Only the installed Telona updates itself.
- **YouTube links:** open links clicked in Windows in Telona, or go back to your browser. See
  [how it works](#opening-youtube-links-in-telona).
- **Notifications in full screen:** muted (default), because Windows turns on Do not disturb while an app is in full screen
  (only when it is in use on the main monitor), or allowed, so they keep showing while you use Telona.
- **Theme:** dark (default), light or same as Windows. It applies to Telona's own screens: splash, settings, help, sharing and
  messages. YouTube's TV interface has no light mode.
- **Language:** same as Windows (default), Portuguese, English or Spanish. It applies to Telona and to
  YouTube's interface, which reloads when you close settings; an open video resumes where it was.

## On Steam

To open Telona from Big Picture, add it in Steam under **Add a Game** > **Add a Non-Steam Game**, open it once and restart Steam.
Telona adds a cover, background and logo to the shortcut, without replacing images you have already chosen.

## Phone

1. **Automatic:** with the PC and phone on the same network, tap Cast in the YouTube app and choose "Telona (PC name)".
2. **TV code:** get the code in Telona under YouTube's Settings > Link with TV code, then enter it in the phone app under
   Cast > Link with TV code. This does not depend on the local network or the firewall.

The automatic mode needs a firewall rule, for Telona and the local network only. If you did not check the option in the installer,
open help (F1) and choose "Allow phone" (RB / R1, F7 or click). Windows asks for administrator permission once. Without the
rule, Telona does not open the ports at all.

### Ports and firewall

The installer (with the phone option checked), the "Allow phone" button in help and `scripts/liberar-firewall.ps1` create only these
two inbound rules:

| Rule | Port | Purpose |
|---|---|---|
| Telona (celular) TCP | TCP 47321 | DIAL: the phone reads the TV name and sends the pairing code |
| Telona (celular) UDP | UDP 1900 | SSDP: replies to the phone's search (multicast group 239.255.255.250) |

- They apply only to `Telona.exe` and to local network addresses (`LocalSubnet`), on all network profiles, including public.
- Telona listens on these ports only while it is open. It does not use UPnP to open ports on your router.
- DIAL has no password, as on smart TVs: any device on the local network can start or stop a video. Requests coming from
  websites are refused.
- Any existing rules for the same `Telona.exe` are removed first, because an old Windows block rule would
  override them. Uninstalling Telona also removes the rules, with administrator permission.

## Opening YouTube links in Telona

The first two ways do not change any default app.

- **From your phone:** open the link in the YouTube app, tap Cast and choose your PC.
- **From a browser bookmark:** create a bookmark with the address below. On a YouTube video page, click it and allow the browser
  to open Telona. It only opens YouTube videos, Shorts, live streams and playlists.

  ```
  javascript:void(location.href='telona:'+location.href)
  ```

- **From any link clicked in Windows (experimental, off by default):** Windows cannot assign an app to YouTube links only, so
  Telona has to become the default app for **all** HTTP/HTTPS links. It opens YouTube videos and passes everything else,
  unchanged, to your previous browser; it does not store those links or send them anywhere. Links clicked inside a browser
  stay there.
  1. In Telona, open [settings](#settings) (F2), check which browser will receive the other links and click
     "Turn on in Windows". You do not need to have checked the option in the installer.
  2. In Windows Settings, choose Telona for HTTP and HTTPS.

  To undo it, open settings (F2), choose "Restore default browser" and confirm in Windows Settings, which does not let an app make
  this change by itself. Do this before uninstalling Telona.

## Development

Built with .NET MAUI, Windows only. Requires the .NET 11 SDK with the `maui-windows` workload.

```powershell
dotnet publish -c Release -o publish
.\publish\Telona.exe --janela
```

This copy does not update itself or offer to open links. To let the phone reach it through the firewall, run
`scripts/liberar-firewall.ps1` as administrator.

### Releasing a version

1. Increase `ApplicationDisplayVersion` in `Telona.csproj`.
2. To test it first, build `instalador\saida\Telona-<version>-instalador.exe`:

   ```powershell
   powershell -ExecutionPolicy Bypass -File .\scripts\gerar-instalador.ps1
   ```

   On the first run, the script downloads the Inno Setup compiler to `obj`, without installing it.
3. Push the tag `v<version>` (e.g. `v0.6.0`). GitHub builds the installer and leaves a draft release with it; review and publish it.
   To skip that, create the release by hand and attach the installer without renaming it.
   Installed copies will then offer that version. Drafts and pre-releases are ignored.

### Code

The app follows MVVM, with XAML views, [CommunityToolkit.Mvvm](https://learn.microsoft.com/dotnet/communitytoolkit/mvvm/) and
dependency injection. Code comments and some folder names are in Portuguese. To follow the flow, start with
`ViewModels/MainViewModel.cs`: it decides the startup order and what to do with each request from the TV.

The TV is a web page inside WebView2, so requests go through these steps:

- **From the app to the page:** service or view model → `ITvPlayer` → `TvView` → `TvViewHandler` → `PageMessages` → `inject.js`
- **From the page to the app:** `inject.js` → `PageMessages` → `TvView` command → `MainViewModel`. `PageMessages` handles on its
  own whatever does not depend on the rest of the app, such as keys, volume and the QR code.

The page reads the gamepad, so it always keeps the focus. While help, settings or the no-connection notice is open, it passes the
keys on to `MainViewModel`, which hands them to the view in front.

| Folder | Contents |
|---|---|
| Root | `App.xaml` (view colors and styles), `MauiProgram` (app setup) and `MauiProgramExtensions` (dependency injection registrations) |
| `Views` | `MainWindow` (window), `MainPage`, `LauncherView` (splash), `HelpView`, `SettingsView` and `OfflineView` (XAML views), `SettingRow`, `OptionGroup`, `SettingOption` and `ButtonActionMenu` (settings rows and options), `KeyText` (text with controller buttons as icons), `TextExtension` (the app's text in XAML), `OverlayView` (base for the views shown over the TV) and `TvView` (the control that shows the TV) |
| `ViewModels` | `MainViewModel` (startup order and requests from the TV), `LauncherViewModel` (splash screen state), `HelpViewModel` (help), `SettingsViewModel` (settings), `OfflineViewModel` (no connection) and `OverlayViewModel` (base for those last three) |
| `Handlers` | `TvViewHandler` (`TvView` on Windows: WebView2 and navigation restricted to YouTube), `PageMessages` (messages exchanged with the page) and `TvKeys` (sending keys) |
| `Web` | `inject.js` (gamepad, mouse, shortcuts, share panel, notices and video state) |
| `Resources/Strings` | The app's text, one `.resx` per language: `Texts.resx` (English, also used for languages without a translation), `Texts.pt.resx` and `Texts.es.resx`. The `Texts` class is generated at build time; `PageTexts`, in `Handlers`, hands the page the text it shows. Controller buttons are written in the text as `[A]` or `[LB]` |
| `Resources/Images/Controle` | Controller button icons, one `btn_<name>.svg` per button |
| `Resources/Steam` | Steam library artwork: the SVGs and the PNGs made from them |
| `Celular` (phone) | `DialServer` (discovery and pairing, DIAL), `Firewall` (rules created on request) and `PhoneControl` (starts the server and handles requests from the phone) |
| `Links` | `Links` (parsing YouTube links), `Browser` (passing other links to the browser) and `ShareCode` (link and QR code for sharing) |
| `Sistema` (system) | `Updater`, `Release` and `UpdateFlow` (updating from GitHub and its steps), `ITvPlayer` / `TvPlayer` (requests from the app to the TV), `IAppWindow` / `AppWindow` (full screen, notifications in it and bringing the window to the front), `AppSettings` (the user's choices), `ControllerMap` (controller buttons), `BackgroundPad` and `PadState` (controller while another program is in use), `SleepTimer` (sleep timer), `Monitors` (connected monitors), `Startup` (open with Windows), `Steam` and `SteamArt` (cover, background and logo on Steam), `CrashGuard` (limits reopening when WebView2 crashes), `Log` (error log), `Lang` (language of the text), `MediaCard` / `AudioIdentity` (Windows media card and volume mixer), `AppPaths` (data folder) and `Native` (Windows functions) |
| `Platforms/Windows` | App entry point, incoming links and single instance |
| `instalador` (installer), `scripts` | Inno Setup script, installer build and firewall rules |
| `testes` (tests) | Tests for what does not depend on the window, and a check of the text in the three languages: `dotnet test testes` |
| `docs` | Telona website (GitHub Pages), in Portuguese, `en` and `es`, and the screenshots used there and in this file |
| `.github/workflows` | Tests and builds on every push. A `v<version>` tag builds the installer and leaves a draft release to review and publish |

Sign-in data and cookies are stored in `%LOCALAPPDATA%\Telona`.

## License

[MIT](LICENSE). It covers Telona's code, not YouTube or the content shown in it.
