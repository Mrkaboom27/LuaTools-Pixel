# LuaPixel Windows recreation — implementation tracker

This branch targets a Windows-native recreation of LuaPixel's user experience and its non-Linux functionality, using the existing LuaTools C# services wherever they already provide equivalent behavior.

## Product requirements

- A true desktop-first shell: desktop canvas, shortcut icons, Start menu, taskbar, system tray, and resizable/movable application windows.
- A cohesive LuaPixel visual system across every page, dialog, menu, notification, and settings surface—not only the outer window.
- Working navigation and actions. No decorative buttons that silently do nothing.
- Windows-native paths, registry detection, process handling, startup, background work, and notifications.
- Preserve existing LuaTools features and user data.
- Keep the compact floating-window layout as an optional mode, not the default.
- Keep effects lightweight for integrated graphics and low-memory systems.

## Feature parity

| LuaPixel capability | Windows target | Current assessment |
|---|---|---|
| Store and game discovery | Existing Store and API/cache services | Existing |
| Library, metadata, filtering and bulk actions | Existing library views/services | Existing |
| Builds, depots, DLC and manifests | Existing build/depot services | Existing |
| Download queue and history | Existing cancellable queue | Existing |
| Fix catalogue and apply/revert | Existing fix services | Existing |
| Account and authentication | Existing LuaTools auth | Existing |
| Setup, plugin installation and repair | Existing Windows installer/services | Existing; desktop shortcut now opens onboarding |
| SteamVault / local Lua management | Existing LuaVault workflows | Existing |
| Achievements and game statistics | Existing SAM integration | Existing |
| Cloud saves: backup/restore, provider sync, conflict handling and scheduled sync | Windows-native integration with the LuaPixel/Ludusavi save engine | Not implemented yet |
| Local, Google Drive, OneDrive and LuaCloud providers | Windows provider adapters and secure credential storage | Not implemented yet |
| Pixel desktop shell and full visual system | WPF desktop shell, reusable styles and controls | In progress |

## Platform exclusions

Do not port Linux-only SLSsteam/LD_AUDIT, systemd, AppImage, Flatpak/NixOS, Decky/Steam Deck, or Linux shell/process-management code. Replace platform-specific behavior with Windows implementations where an equivalent user-facing capability exists.

## Porting and quality rules

1. Reuse existing Windows services instead of duplicating them.
2. Every visible action must invoke a real command/service or clearly identify an unavailable capability.
3. Never report an action as successful before the underlying operation succeeds.
4. Preserve configuration and user data; make backups before modifying Steam or provider configuration.
5. Keep I/O off the UI thread and retain cancellation/progress reporting.
6. Preserve upstream GPL-3.0 notices for any LuaPixel-derived code and third-party notices for bundled components. Prefer clean Windows-native reimplementations where practical.
7. Build and test on Windows before calling a change complete.
