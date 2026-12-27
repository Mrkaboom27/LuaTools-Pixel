# LuaPixel → LuaTools Pixel: Windows feature port

This document tracks feature parity against the LuaPixel source archive supplied for this project. The Windows app keeps LuaTools' existing C#/WPF services wherever they already provide the same capability; Linux-specific installers and process management are not copied into Windows code.

## Windows feature map

| LuaPixel area | Windows implementation / status |
|---|---|
| Store search, featured titles, game details and source availability | Existing DownloadView, DownloadViewModel, LuaToolsApiClient, Steam app-list/details caches. |
| Library scan, game cards, filtering and bulk actions | Existing ManageView, ManageViewModel, LuaGameList, SteamAppInfoCache. |
| Build variants, depot/DLC inspection and manifest history | Existing BuildsView, BuildsViewModel, SteamDepotInfo, manifest and depot services. |
| Download queue, progress, cancellation, retry and history | Existing shared DownloadQueue, DownloadsViewModel and download job services. |
| Fix catalogue and applying/reverting supported fixes | Existing FixesView, FixesViewModel, AppliedFixIndexService, SteamLibraryService. |
| LuaTools account, Discord sign-in and login-code flow | Existing AuthService, SettingsViewModel and account settings. |
| Steam setup, plugin install/repair and onboarding | Existing SteamService, PluginInstallerService, UnlockerService, OnboardingView and dashboard. Uses Windows registry/path detection. |
| SteamVault / local Lua storage | Existing LuaVault, LuaInstaller and Builds workflow. |
| Achievements and game statistics | Existing GameData services and the vendored SAM API integration. |
| Cloud provider hand-off | Existing CloudRedirectService and LuaCloudSetup configure/launch CloudRedirect and LuaCloud credentials. |
| Full LuaPixel cloud-save engine | STILL TO PORT. LuaPixel embeds Ludusavi and adds backup/restore, provider transports (local folder, Google Drive, OneDrive and LuaCloud), sync state, conflict handling and background sync. The current Windows helper configures CloudRedirect; that is not equivalent to the full save-sync engine. |
| Theme, desktop shell and app navigation | Pixel-inspired desktop shell, persisted palette selector, movable Store/Workspace windows, taskbar and feature launcher. |

## Linux-only features intentionally excluded

- SLSsteam installation and Linux LD_AUDIT configuration.
- systemd user service/daemon management and Linux Steam process control.
- AppImage packaging/launching, Flatpak-specific paths and NixOS setup.
- Decky Loader / Steam Deck Big Picture plugin.
- Linux-only shell scripts and filesystem paths.

## Current desktop navigation

The launcher exposes the existing functional Windows pages: Home, Store, Library, Downloads, Builds, Fixes, Mode, Plugin Manager and Settings. The Workspace window title follows the selected page. Store remains a separate window; other pages share the Workspace window.

## Porting rules

1. Reuse existing Windows services before adding another implementation of the same behavior.
2. Keep platform-specific code behind Windows-native services; never run Linux shell commands on Windows.
3. No demo data or inert controls. A control is exposed only when it calls a real service or clearly reports that the capability is not implemented.
4. Preserve user data and existing configuration. Back up files before changing Steam or CloudRedirect configuration.
5. Keep downloads cancellable and avoid blocking the UI thread.
6. Preserve GPL-3.0 notices for LuaPixel-derived work and third-party notices for bundled components. Do not remove upstream license files.