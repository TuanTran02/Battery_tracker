# Battery Tracker Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A background Windows 11 app that shows the battery level of wireless devices (Bluetooth + the AULA/Compx 2.4G dongle) as colored chips docked bottom-left, with a tray toggle, auto-start, and auto-hide during fullscreen apps.

**Architecture:** C#/.NET 8 WPF app. Pure, testable core (models, device classifier, battery-state, AULA report parser, settings, poller orchestration, fullscreen/position evaluators) is separated from thin Win32/WPF shells (HID interop, Bluetooth property read, overlay window, tray, fullscreen watcher, autostart). Battery readers implement a common `IBatteryReader` so new devices are added as new drivers without touching the rest.

**Tech Stack:** .NET 8 (`net8.0-windows`), WPF, xUnit, `System.Text.Json`, Win32 P/Invoke (hid.dll, setupapi.dll, shell32.dll, user32.dll), WinRT for Bluetooth battery property.

**Spec:** `docs/design/2026-12-31-battery-tracker-design.md`

## Global Constraints
- Target framework `net8.0-windows`; C# nullable enabled. No admin rights required.
- Packaged as a single self-contained `.exe` (`win-x64`, `PublishSingleFile=true`, `SelfContained=true`).
- Default settings (verbatim): threshold `20`%, poll interval `10`s, dongle poll interval `10`s, auto-start `true`, colors green `#2ECC71` / red `#E74C3C`.
- No GPL code is copied from any reference project; only documented protocol facts are used.
- Battery reads are read-only; never send write/output reports to the dongle in v1.
- Every git commit message ends with the line: `Co-Authored-By: Claude Opus 4.8 <noreply@anthropic.com>`.

## Review Focus
- **Dongle returns a junk/out-of-range battery byte** (sleeping device sends `0x00`/`0xFF`) → must not display a false value or crash; show nothing for that device. → test in Task 4.
- **A reader throws / device unplugged mid-poll** → other readers still report; the device drops off the overlay cleanly. → test in Task 7.
- **`settings.json` missing or corrupt** → load defaults, never crash. → test in Task 5.
- **Fullscreen app on a different monitor than the overlay** → overlay still hides. → test in Task 6.
- **Resolution/DPI change moves the work area** → overlay repositions inside the visible work area, never off-screen. → test in Task 12 (`OverlayPositioner`).

---

### Task 1: Solution scaffolding + build/test harness

**Files:**
- Create: `BatteryTracker.sln`, `src/BatteryTracker.Core/BatteryTracker.Core.csproj`, `src/BatteryTracker.App/BatteryTracker.App.csproj`, `tests/BatteryTracker.Tests/BatteryTracker.Tests.csproj`
- Create: `.gitignore` (dotnet template)

**Interfaces:**
- Produces: a solution where Core is referenced by App and Tests; `dotnet test` runs.

- [ ] **Step 1:** `git init`; add dotnet `.gitignore`.
- [ ] **Step 2:** Create the three projects. Core = classlib `net8.0-windows`; App = WPF (`OutputType=WinExe`, `UseWPF=true`) `net8.0-windows`; Tests = xUnit referencing Core. Add all to the solution. App references Core.
- [ ] **Step 3:** Add a trivial `tests` smoke test `Smoke_True()` asserting `true`.
- [ ] **Step 4:** Run `dotnet test`. Expected: PASS (1 test).
- [ ] **Step 5:** Commit.

---

### Task 2: Core models + `DeviceClassifier`

**Files:**
- Create: `src/BatteryTracker.Core/Model/DeviceCategory.cs`, `src/BatteryTracker.Core/Model/BatterySample.cs`, `src/BatteryTracker.Core/Devices/DeviceClassifier.cs`
- Test: `tests/BatteryTracker.Tests/DeviceClassifierTests.cs`

**Interfaces:**
- Produces: `enum DeviceCategory { Mouse, Keyboard, Headset, Speaker, Controller, Unknown }`;
  `record BatterySample(string DeviceId, string Name, DeviceCategory Category, int Percent, bool? Charging, DateTimeOffset LastUpdated, string Source)`;
  `static DeviceCategory DeviceClassifier.Classify(string name, ushort usagePage, ushort usage)`.

- [ ] **Step 1: Write failing tests.**

```csharp
[Theory]
[InlineData("HAVIT M76", DeviceCategory.Speaker)]
[InlineData("AULA-F75 5.0 KB", DeviceCategory.Keyboard)]
[InlineData("L90", DeviceCategory.Headset)]       // name heuristic fallback uses usage too
[InlineData("Razer Viper V3 Pro", DeviceCategory.Mouse)]
public void Classify_by_name(string name, DeviceCategory expected)
    => Assert.Equal(expected, DeviceClassifier.Classify(name, 0, 0));

[Theory]
[InlineData(0x01, 0x02, DeviceCategory.Mouse)]     // Generic Desktop / Mouse
[InlineData(0x01, 0x06, DeviceCategory.Keyboard)]  // Generic Desktop / Keyboard
public void Classify_by_usage(ushort page, ushort usage, DeviceCategory expected)
    => Assert.Equal(expected, DeviceClassifier.Classify("2.4G Wireless Device", page, usage));
```

- [ ] **Step 2:** Run tests → FAIL (type/method missing).
- [ ] **Step 3:** Implement the model types and `Classify`. Approach: match HID usage (page `0x01` usage `0x02`→Mouse, `0x06`→Keyboard) first; else keyword match on lowercased name (`mouse`/`chuột`→Mouse, `keyboard`/`kb`→Keyboard, `headset`/`headphone`/`tai nghe`→Headset, `speaker`/`loa`→Speaker, `controller`/`gamepad`/`xbox`→Controller); else `Unknown`.
- [ ] **Step 4:** Run tests → PASS.
- [ ] **Step 5:** Commit.

---

### Task 3: Battery state (threshold → color)

**Files:**
- Create: `src/BatteryTracker.Core/Model/BatteryState.cs`, `src/BatteryTracker.Core/Model/BatteryStatus.cs`
- Test: `tests/BatteryTracker.Tests/BatteryStatusTests.cs`

**Interfaces:**
- Produces: `enum BatteryState { Normal, Low }`; `static BatteryState BatteryStatus.Evaluate(int percent, int thresholdPercent)`.

- [ ] **Step 1: Write failing tests.**

```csharp
[Theory]
[InlineData(20, 20, BatteryState.Normal)]  // at threshold = Normal
[InlineData(19, 20, BatteryState.Low)]
[InlineData(100, 20, BatteryState.Normal)]
public void Evaluate(int pct, int thr, BatteryState s)
    => Assert.Equal(s, BatteryStatus.Evaluate(pct, thr));
```

- [ ] **Step 2:** Run → FAIL.
- [ ] **Step 3:** Implement: `Low` when `percent < thresholdPercent`, else `Normal`.
- [ ] **Step 4:** Run → PASS.
- [ ] **Step 5:** Commit.

---

### Task 4: `AulaReportParser` (dongle feature report → percent)

**Files:**
- Create: `src/BatteryTracker.Core/Devices/AulaReportParser.cs`
- Test: `tests/BatteryTracker.Tests/AulaReportParserTests.cs`

**Interfaces:**
- Produces: `static bool AulaReportParser.TryParse(ReadOnlySpan<byte> report, out int percent)`.

- [ ] **Step 1: Write failing tests.** (Observed real frame `06 04 02 64 64 64 A9 53` = 100%.)

```csharp
[Fact] public void Parses_observed_full_charge() {
    var r = new byte[]{0x06,0x04,0x02,0x64,0x64,0x64,0xA9,0x53};
    Assert.True(AulaReportParser.TryParse(r, out var p)); Assert.Equal(100, p);
}
[Theory]
[InlineData(new byte[]{0x06,0x04,0x02,0x32,0x32,0x32,0,0}, true, 50)]
[InlineData(new byte[]{0x06,0x04,0x02,0xFF,0xFF,0xFF,0,0}, false, 0)]  // junk/asleep
[InlineData(new byte[]{0x06,0x04,0x02,0x00,0x00,0x00,0,0}, false, 0)]  // 0 = not linked
[InlineData(new byte[]{0x06}, false, 0)]                                // too short
public void Rejects_out_of_range(byte[] r, bool ok, int exp) {
    Assert.Equal(ok, AulaReportParser.TryParse(r, out var p)); if (ok) Assert.Equal(exp, p);
}
```

- [ ] **Step 2:** Run → FAIL.
- [ ] **Step 3:** Implement: require length ≥ 4 and report id `0x06`; read battery from byte index 3; valid only when `1 ≤ value ≤ 100`; else return false. (Byte index confirmed at 100%; `docs` note flags re-verifying when battery ≠ 100.)
- [ ] **Step 4:** Run → PASS.
- [ ] **Step 5:** Commit.

---

### Task 5: `Settings` + `SettingsStore` (JSON load/save, defaults, corrupt-safe)

**Files:**
- Create: `src/BatteryTracker.Core/Config/Settings.cs`, `src/BatteryTracker.Core/Config/SettingsStore.cs`
- Test: `tests/BatteryTracker.Tests/SettingsStoreTests.cs`

**Interfaces:**
- Produces: `class Settings { int ThresholdPercent=20; int PollIntervalSeconds=10; int DonglePollIntervalSeconds=10; bool AutoStart=true; int OverlayMargin=6; Dictionary<string,DeviceOverride> Overrides=new(); }`; `record DeviceOverride(string? Name, string? Icon, bool Hidden)`; `static Settings SettingsStore.Load(string path)`; `static void SettingsStore.Save(string path, Settings s)`.

- [ ] **Step 1: Write failing tests** (use a temp file path):

```csharp
[Fact] public void Missing_file_returns_defaults() {
    var s = SettingsStore.Load(Path.Combine(Path.GetTempPath(), Guid.NewGuid()+".json"));
    Assert.Equal(20, s.ThresholdPercent); Assert.Equal(10, s.PollIntervalSeconds); Assert.True(s.AutoStart);
}
[Fact] public void Corrupt_file_returns_defaults() {
    var p = Path.GetTempFileName(); File.WriteAllText(p, "{ not json ");
    var s = SettingsStore.Load(p); Assert.Equal(20, s.ThresholdPercent);
}
[Fact] public void Roundtrips() {
    var p = Path.GetTempFileName(); var s = new Settings{ThresholdPercent=15};
    SettingsStore.Save(p, s); Assert.Equal(15, SettingsStore.Load(p).ThresholdPercent);
}
```

- [ ] **Step 2:** Run → FAIL.
- [ ] **Step 3:** Implement with `System.Text.Json`; `Load` wraps read+deserialize in try/catch and returns `new Settings()` on any failure; `Save` writes indented, creating the directory.
- [ ] **Step 4:** Run → PASS.
- [ ] **Step 5:** Commit.

---

### Task 6: `FullscreenEvaluator` (decide hide from state)

**Files:**
- Create: `src/BatteryTracker.Core/Fullscreen/FullscreenEvaluator.cs`
- Test: `tests/BatteryTracker.Tests/FullscreenEvaluatorTests.cs`

**Interfaces:**
- Produces: `enum UserNotificationState { Unknown, NotPresent, Busy, RunningD3DFullScreen, PresentationMode, AcceptsNotifications, QuietTime, App }` (mirrors `QUERY_USER_NOTIFICATION_STATE`); `static bool FullscreenEvaluator.ShouldHide(UserNotificationState state, bool foregroundCoversAnyMonitor)`.

- [ ] **Step 1: Write failing tests.**

```csharp
[Theory]
[InlineData(UserNotificationState.RunningD3DFullScreen, false, true)]
[InlineData(UserNotificationState.PresentationMode, false, true)]
[InlineData(UserNotificationState.Busy, false, true)]
[InlineData(UserNotificationState.AcceptsNotifications, true, true)]  // e.g. browser YouTube fullscreen
[InlineData(UserNotificationState.AcceptsNotifications, false, false)]
public void ShouldHide(UserNotificationState s, bool covers, bool expected)
    => Assert.Equal(expected, FullscreenEvaluator.ShouldHide(s, covers));
```

- [ ] **Step 2:** Run → FAIL.
- [ ] **Step 3:** Implement: hide when state is `RunningD3DFullScreen`/`PresentationMode`/`Busy`, OR when `foregroundCoversAnyMonitor` is true.
- [ ] **Step 4:** Run → PASS.
- [ ] **Step 5:** Commit.

---

### Task 7: `IBatteryReader` + `Poller` (collect, dedupe, fault-isolate)

**Files:**
- Create: `src/BatteryTracker.Core/Devices/IBatteryReader.cs`, `src/BatteryTracker.Core/Devices/Poller.cs`
- Test: `tests/BatteryTracker.Tests/PollerTests.cs`

**Interfaces:**
- Produces: `interface IBatteryReader { string Source { get; } IReadOnlyList<BatterySample> Read(); }`;
  `static IReadOnlyList<BatterySample> Poller.Collect(IEnumerable<IBatteryReader> readers)` (dedupe by `DeviceId`, keep first; skip readers that throw).

- [ ] **Step 1: Write failing tests** with fake readers (one normal, one throwing, one duplicate DeviceId).

```csharp
[Fact] public void Skips_throwing_reader_keeps_others() {
    var ok = new FakeReader("bt", new[]{ Sample("a") });
    var bad = new ThrowingReader("dongle");
    var r = Poller.Collect(new IBatteryReader[]{ ok, bad });
    Assert.Single(r); Assert.Equal("a", r[0].DeviceId);
}
[Fact] public void Dedupes_by_device_id() {
    var r = Poller.Collect(new IBatteryReader[]{
        new FakeReader("bt", new[]{ Sample("a") }),
        new FakeReader("dongle", new[]{ Sample("a") }) });
    Assert.Single(r);
}
```

- [ ] **Step 2:** Run → FAIL.
- [ ] **Step 3:** Implement `Collect`: iterate readers in try/catch, concatenate, dedupe by `DeviceId` (first wins). Add instance members for the UI: `Poller(IReadOnlyList<IBatteryReader> readers, TimeSpan interval)`, `event Action<IReadOnlyList<BatterySample>> Updated`, `Start()/Stop()/RefreshNow()` using a `System.Threading.Timer` that calls `Collect` and raises `Updated` (not unit-tested; logic lives in `Collect`).
- [ ] **Step 4:** Run → PASS.
- [ ] **Step 5:** Commit.

---

### Task 8: HID interop + `AulaCompxDongleReader`

**Files:**
- Create: `src/BatteryTracker.App/Interop/HidInterop.cs`, `src/BatteryTracker.App/Readers/AulaCompxDongleReader.cs`

**Interfaces:**
- Consumes: `IBatteryReader`, `AulaReportParser.TryParse`, `BatterySample`, `DeviceClassifier`.
- Produces: `class AulaCompxDongleReader : IBatteryReader` (`Source = "dongle:aula"`). `HidInterop` exposes enumeration of HID collections (path, VID, PID, usagePage, usage, featureLen) and `GetFeature(path, reportId, length) -> byte[]?` via the P/Invoke validated in the spike.

- [ ] **Step 1:** Implement `HidInterop` (reuse the spike's SetupAPI/hid.dll signatures) and `AulaCompxDongleReader.Read()`: find collection `VID 0x3554 / PID 0xFA09`, usagePage `0xFF04`; `GetFeature(reportId:6, length:8)`; `AulaReportParser.TryParse` → one `BatterySample` named "AULA F75" (overridable), `Source="dongle:aula"`, `DeviceId="3554:FA09"`. Return empty list if absent/unreadable.
- [ ] **Step 2:** Add a temporary console/debug entry (or a `--dump` switch) that prints `Read()` output.
- [ ] **Step 3: Verify on hardware.** Run with the AULA dongle connected. Expected: one line, percent within 1–100 (≈ real battery). Disconnect dongle → empty, no exception.
- [ ] **Step 4:** Remove the temporary entry.
- [ ] **Step 5:** Commit.

---

### Task 9: `BluetoothPropertyReader`

**Files:**
- Create: `src/BatteryTracker.App/Readers/BluetoothPropertyReader.cs`

**Interfaces:**
- Consumes: `IBatteryReader`, `BatterySample`, `DeviceClassifier`.
- Produces: `class BluetoothPropertyReader : IBatteryReader` (`Source="bluetooth"`).

- [ ] **Step 1:** Implement `Read()`: enumerate PnP devices and read `DEVPKEY_Bluetooth_Battery` (`{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2`) via `CM_Get_DevNode_PropertyW` / SetupAPI; for each device with a value, emit a `BatterySample` (`DeviceId` = instance id, `Name` = friendly name, `Category` = `DeviceClassifier.Classify`, `Source="bluetooth"`). Skip devices without the property.
- [ ] **Step 2:** Temporary dump entry prints `Read()`.
- [ ] **Step 3: Verify on hardware.** Expected: includes HAVIT M76 and any connected BT device with the known percents (M76 ≈ 70). 
- [ ] **Step 4:** Remove temporary entry.
- [ ] **Step 5:** Commit.

---

### Task 10: `AutoStart` (HKCU Run)

**Files:**
- Create: `src/BatteryTracker.App/System/AutoStart.cs`
- Test: `tests/BatteryTracker.Tests/AutoStartTests.cs` (uses a disposable test value name under the real Run key)

**Interfaces:**
- Produces: `static class AutoStart { void Enable(string valueName, string exePath); void Disable(string valueName); bool IsEnabled(string valueName); }`.

- [ ] **Step 1: Write failing test** that `Enable`→`IsEnabled` true→`Disable`→`IsEnabled` false, using value name `BatteryTracker.Test`.
- [ ] **Step 2:** Run → FAIL.
- [ ] **Step 3:** Implement with `Microsoft.Win32.Registry` on `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, exe path quoted.
- [ ] **Step 4:** Run → PASS (test cleans up its value).
- [ ] **Step 5:** Commit.

---

### Task 11: `FullscreenWatcher` (Win32 → `FullscreenEvaluator`)

**Files:**
- Create: `src/BatteryTracker.App/Fullscreen/FullscreenWatcher.cs`

**Interfaces:**
- Consumes: `FullscreenEvaluator.ShouldHide`, `UserNotificationState`.
- Produces: `class FullscreenWatcher { event Action<bool> HiddenChanged; void Start(); void Stop(); }` (raises `true` = should hide).

- [ ] **Step 1:** Implement: ~1s DispatcherTimer; map `SHQueryUserNotificationState()` → `UserNotificationState`; compute `foregroundCoversAnyMonitor` by comparing `GetForegroundWindow` rect to each monitor's bounds (excluding the shell/desktop window); call `ShouldHide`; raise `HiddenChanged` on transitions only.
- [ ] **Step 2: Verify on hardware.** Fullscreen a game/YouTube → event fires `true`; Alt-Tab out → `false`.
- [ ] **Step 3:** Commit.

---

### Task 12: `OverlayWindow` + `OverlayPositioner`

**Files:**
- Create: `src/BatteryTracker.Core/Ui/OverlayPositioner.cs`, `src/BatteryTracker.App/Ui/OverlayWindow.xaml`(+`.cs`)
- Test: `tests/BatteryTracker.Tests/OverlayPositionerTests.cs`

**Interfaces:**
- Consumes: `BatterySample`, `BatteryStatus.Evaluate`, `DeviceCategory`, `Settings`.
- Produces: `static System.Windows.Point OverlayPositioner.Compute(System.Windows.Rect workArea, System.Windows.Size overlay, int margin)` (bottom-left, clamped into `workArea`); `OverlayWindow.Update(IReadOnlyList<BatterySample>)`.

- [ ] **Step 1: Write failing tests** for `Compute`:

```csharp
[Fact] public void Bottom_left_with_margin() {
    var p = OverlayPositioner.Compute(new Rect(0,0,1920,1040), new Size(200,36), 6);
    Assert.Equal(6, p.X); Assert.Equal(1040-36-6, p.Y);
}
[Fact] public void Clamps_when_overlay_bigger_than_workarea() {
    var p = OverlayPositioner.Compute(new Rect(0,0,100,50), new Size(200,80), 6);
    Assert.True(p.X >= 0 && p.Y >= 0);
}
```

- [ ] **Step 2:** Run → FAIL.
- [ ] **Step 3:** Implement `Compute` (X=`workArea.Left+margin`, Y=`workArea.Bottom-overlay.Height-margin`, clamped so the overlay stays within `workArea`).
- [ ] **Step 4:** Run → PASS.
- [ ] **Step 5:** Implement `OverlayWindow`: borderless, `AllowsTransparency`, `Topmost`, `ShowInTaskbar=false`, add `WS_EX_TOOLWINDOW|WS_EX_NOACTIVATE` in `OnSourceInitialized`. `Update()` renders a horizontal list of chips `[category icon][percent%]`, color by `BatteryStatus.Evaluate` (green/red from Global Constraints), tooltip = full name; reposition via `OverlayPositioner` on load and on `SystemEvents.DisplaySettingsChanged`. Use simple vector `Path` icons per category.
- [ ] **Step 6: Verify on hardware.** Window sits bottom-left, no Alt-Tab entry, does not steal focus; chips show and go red under 20%; survives a resolution change.
- [ ] **Step 7:** Commit.

---

### Task 13: Tray icon + menu

**Files:**
- Create: `src/BatteryTracker.App/Ui/TrayIcon.cs`
- Modify: `src/BatteryTracker.App/BatteryTracker.App.csproj` (WinForms interop for `NotifyIcon`: `<UseWindowsForms>true</UseWindowsForms>`)

**Interfaces:**
- Consumes: `OverlayWindow`, `Poller.RefreshNow`, `AutoStart`, `Settings`, latest `IReadOnlyList<BatterySample>`.
- Produces: `class TrayIcon : IDisposable { event Action ToggleOverlay, RefreshNow, OpenSettings, Exit; void SetDevices(IReadOnlyList<BatterySample>); }`.

- [ ] **Step 1:** Implement a `NotifyIcon`: left-click raises `ToggleOverlay`; context menu = Show/Hide overlay, device list (name + %), Auto-start (checkable, toggles `AutoStart`), Refresh now, Open settings file, Exit.
- [ ] **Step 2: Verify on hardware.** Icon appears (in the hidden-icons overflow by default); each menu item works; auto-start check reflects registry state.
- [ ] **Step 3:** Commit.

---

### Task 14: App composition (end-to-end v1)

**Files:**
- Modify: `src/BatteryTracker.App/App.xaml`(+`.cs`)
- Create: `src/BatteryTracker.App/AppHost.cs`

**Interfaces:**
- Consumes: every prior component.

- [ ] **Step 1:** In `AppHost`: load `Settings` from `%APPDATA%\BatteryTracker\settings.json`; apply `AutoStart` default on first run (`Environment.ProcessPath`); build readers `[BluetoothPropertyReader, AulaCompxDongleReader]`; start `Poller` (interval from settings) → `OverlayWindow.Update` + `TrayIcon.SetDevices`; wire `FullscreenWatcher.HiddenChanged` to show/hide the overlay (respecting the tray toggle); wire tray events. No main window; app lives in tray. Single-instance guard (named mutex).
- [ ] **Step 2: Verify on hardware.** Launch: overlay shows real devices with correct colors, updates ~10s, hides on fullscreen and returns on Alt-Tab, tray toggle works, survives unplugging a device.
- [ ] **Step 3:** Commit.

---

### Task 15: Single-file packaging + first-run auto-start

**Files:**
- Modify: `src/BatteryTracker.App/BatteryTracker.App.csproj`

- [ ] **Step 1:** Add publish properties (`PublishSingleFile`, `SelfContained`, `RuntimeIdentifier=win-x64`, `IncludeNativeLibrariesForSelfExtract`).
- [ ] **Step 2:** Run `dotnet publish -c Release`. Expected: one `.exe` under `publish/`.
- [ ] **Step 3: Verify:** run the published exe from a clean folder; confirm it registers auto-start and behaves as in Task 14.
- [ ] **Step 4:** Commit.
