# AGENTS.md — RIoT2.Mobile

Applies to: this repository. Read the platform guide first:
[.github/AGENTS.md](https://github.com/Revolutionized-IoT2/.github/blob/main/AGENTS.md). It covers the
workspace map, platform-wide rules and the documentation rules. In the local workspace, every
`https://github.com/Revolutionized-IoT2/<Repo>/blob/main/<path>` link is the file
`C:\Src\RIoT2\<Repo>\<path>`; read the local file instead of fetching the URL.

## What this is

A .NET 10 MAUI app for Android and Windows. It hosts the RIoT2 UI dashboard in a `WebView`,
manages Firebase Cloud Messaging topic subscriptions, and contains a BLE beacon implementation
that is supported on Android/iOS service classes and explicitly unsupported elsewhere.

## Commands

Run from the repository root (`C:\Src\RIoT2\RIoT2.Mobile`), in PowerShell:

```powershell
dotnet restore .\RIoT2.Mobile.sln
dotnet test .\Tests\RIoT2.Mobile.Tests.csproj
dotnet build .\RIoT2.Mobile.csproj -f net10.0-windows10.0.19041.0
dotnet build .\RIoT2.Mobile.csproj -f net10.0-android
```

- `RIoT2.Mobile.csproj` targets `net10.0-android` and `net10.0-windows10.0.19041.0`.
- `Tests/RIoT2.Mobile.Tests.csproj` targets `net10.0` with `MSTest.Sdk` 4.4.1 and link-compiles
  dashboard and beacon code for offline tests.
- Android builds require Android SDK platform API 36.
- `.github/workflows/ci.yml` runs the unit tests on every push and builds the Android APK weekly
  and on demand (`android.yml`, on Linux with `EnableWindowsTargeting`). A `x.y.z` tag runs
  `release.yml`, which attaches `RIoT2.Mobile_<tag>.apk` and its `.sha256` to a GitHub release
  ([CI guide](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/guides/ci.md)). Without a keystore the APK is signed with the build's debug key.

`Directory.Build.repo.props`, imported by the shared `Directory.Build.props`, sets intermediates to
`<repo>\obj\<ProjectName>\` and outputs to `<repo>\bin\<ProjectName>\`. Keep the explicit excludes
for local `bin`, `obj` and `.vs` folders.

## Layout

| Path | Contents |
|---|---|
| `RIoT2.Mobile.csproj` | MAUI target frameworks, app id, package references and Firebase config items |
| `MauiProgram.cs` | DI registrations, Firebase lifecycle initialization, platform beacon service selection |
| `App.xaml.cs` | Starts push initialization and resumes the beacon when enabled |
| `AppShell.xaml`, `AppShell.xaml.cs` | Shell host and Settings route registration |
| `ViewModels/DashboardViewModel.cs` | WebView source, refresh, connectivity and lifecycle state |
| `Views/DashboardPage.xaml.cs` | WebView navigation events, reload, local error page and 30-second timeout |
| `ViewModels/SettingsViewModel.cs` | Settings persistence, FCM subscription updates and beacon restart |
| `Services/SettingsService.cs` | `Preferences` keys and defaults |
| `Services/BeaconKeyStore.cs` | Beacon key in `SecureStorage`, migration from legacy `Preferences` |
| `Services/PushNotificationService.cs` | Firebase initialization, topic subscriptions, notification permission and notification deep links |
| `Platforms/Android/MainApplication.cs` | Notification channel and status bar icon for pushes |
| `Platforms/Android/MainActivity.cs` | Forwards notification-tap intents to the Firebase plugin |
| `Services/*Beacon*`, `Platforms/*/Services/BeaconService.cs` | Cross-platform and platform BLE beacon logic |
| `Tests/RIoT2.Mobile.Tests.csproj` | Offline dashboard and beacon regression tests |

## Contracts consumed here

RIoT2.Mobile is not an MQTT participant and does not call the orchestrator HTTP API directly. It
loads a dashboard URL in a `WebView`; the loaded UI handles MQTT and REST. Link to the hub docs
instead of copying their contracts:

- [mqtt-topics.md](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/contracts/mqtt-topics.md):
  states that Mobile does not use MQTT and that push notifications use Firebase topics.
- [http-api.md](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/contracts/http-api.md):
  relevant to whatever RIoT2.UI instance is loaded in the `WebView`.
- [env-vars.md](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/contracts/env-vars.md):
  relevant to the dashboard/orchestrator deployment; this app reads no RIoT2 environment variables.

Firebase topics are implemented in `Services/PushNotificationService.cs`: `alerts` and
`notifications`. Notification tap deep links read optional `route` and `url` keys from the FCM data
payload.

## Rules

- Do not copy platform MQTT, REST or environment-variable tables into this repository. Link to the
  hub contract docs.
- Do not commit production Firebase project files. `Platforms/Android/google-services.json` is
  included by the project when present, but the API key must be restricted by package and signing
  certificate before publishing.
- Keep legacy `Preferences` keys in `Services/SettingsService.cs` unless a migration is written, so
  existing users keep their settings.
- `beaconKey` is a secret: read and write it only through `IBeaconKeyStore` (`SecureStorage`).
  Never put it back in `ISettingsService` or `Preferences`, and never log it.
- Never log the FCM registration token or other device identifiers at any level.
- Keep push subscription changes in `SettingsViewModel.SaveAsync`: settings are saved, then
  `IPushNotificationService.UpdateChannelSubscriptionsAsync()` updates FCM topics.
- Keep Firebase failures logged, not thrown through app startup. `App.xaml.cs` intentionally
  fire-and-forgets initialization because `PushNotificationService` handles/logs failures.
- `PushNotificationService.UpdateChannelSubscriptionsAsync` must ask for
  `Permissions.PostNotifications` whenever a topic is enabled. Keep the topics subscribed when the
  permission is denied, so allowing notifications later in the system settings is enough.
- The notification channel id lives in `Platforms/Android/Resources/values/notifications.xml`.
  `MainApplication` and the `default_notification_channel_id` meta-data in `AndroidManifest.xml`
  must both read it from there.
- Windows and other unsupported beacon platforms must fail explicitly through
  `UnsupportedBeaconService`; don't report successful advertising without platform confirmation.
- Android beacon startup must wait for the platform advertise callback before setting active state.

## Pitfalls

- The WebView accepts any URL the user stores in Settings. The default URL is HTTP, and there is no
  host allowlist (optional hardening item S11).
- Android blocks cleartext HTTP for apps targeting API 28 or later. The
  `android:networkSecurityConfig` in `Platforms/Android/AndroidManifest.xml` points to
  `Platforms/Android/Resources/xml/network_security_config.xml`, which allows cleartext for every
  host. Don't remove it unless HTTPS dashboards are required; without it, every HTTP URL fails with
  `ERR_CLEARTEXT_NOT_PERMITTED`.
- The dashboard URL, notification toggles, beacon message and interval are in `Preferences`, not
  encrypted storage. Only the beacon key is in `SecureStorage`.
- `SettingsViewModel` loads the beacon key asynchronously in `LoadAsync` (called from
  `SettingsPage.OnAppearing`). `SaveAsync` doesn't write the key until it has been loaded or typed,
  so a fast save can't erase the stored key.
- `Views/DashboardPage.xaml.cs` stops loading indicators after a 30-second timeout; it does not
  cancel an eventual WebView load.
- Returning from Settings refreshes the dashboard when `Services/SettingsService.cs` has a new URL;
  same-URL refresh uses `Web.Reload()`.
- Android BLE legacy advertising is size-limited. `LegacyBeaconPayload.Validate` can reject even an
  empty encrypted message as too large for non-connectable manufacturer-data advertising.
- `Plugin.Firebase.CloudMessaging` has no `net10.0-android` build; the app intentionally consumes
  its `net9.0-android` assets from `net10.0-android`.
- On Android, `CheckIfValidAsync()` only checks Google Play services and fetches the token; it
  does not ask for the notification permission. Android 13+ hides every push, foreground or
  background, until `POST_NOTIFICATIONS` is granted, and FCM still reports the message as sent.
- The plugin shows foreground pushes itself on `FirebaseCloudMessagingImplementation.ChannelId`;
  without a created channel Android 8+ drops them silently.
- Android `targetSdkVersion` is 36 by default for `net10.0-android`; `minSdk` remains 21.

## Related work

- Optional hardening item [S11](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/backlog/optional-hardening.md):
  WebView any URL and HTTP default remain; the beacon key moved to `SecureStorage` and the FCM
  token is no longer logged ([I44](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-3-4.md#i44-mobile-quick-hardening-s)).
- Maintainer action [MA1](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/backlog/README.md#ma1-rotate-the-leaked-credentials-and-scrub-them-from-git-history)
  (done 2026-10-12): the Firebase client key is restricted to the Android package and signing
  certificate. Keep it restricted when the signing key changes.
- [M8](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/plans/m08-dotnet10-migration.md):
  completed the MAUI/.NET 10 migration and portable build-output paths; nullable reference types
  (I32) and the threading analyzers (I31) fail CI on a warning.
