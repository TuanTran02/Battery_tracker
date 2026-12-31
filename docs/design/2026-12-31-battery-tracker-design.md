# Battery Tracker — Tài liệu thiết kế (v1)

- Ngày: 2026-12-31
- Trạng thái: CHỜ DUYỆT
- Cách tiếp cận đã chọn: **Cách 1 — chuẩn trước, lớn dần theo driver**

---

## 1. Mục đích & lý do (intent / why)

App chạy nền trên Windows, theo dõi **mức pin của thiết bị không dây** (chuột, bàn phím, tai
nghe, loa, tay cầm) kết nối với máy qua **Bluetooth** hoặc **dongle 2.4 GHz/USB**. Thông tin pin
hiển thị gọn ở **góc dưới-trái màn hình**, đổi màu khi pin yếu, và **tự ẩn khi chơi game/xem
video toàn màn hình**.

Lý do: liếc một cái là biết thiết bị nào sắp hết pin để sạc/thay, không phải mở app riêng của
từng hãng.

## 2. Goals / Non-goals / Anti-goals

**Goals (v1):**
- Đọc pin **mọi thiết bị Bluetooth báo pin chuẩn** qua Windows Bluetooth battery property
  (đã xác minh: M76 70%, AULA-F75 khi BT 92%, L90 40%...).
- Đọc pin **dongle AULA/Compx `3554:FA09`** (đã xác minh đọc được feature report).
- Overlay góc dưới-trái: mỗi thiết bị một **icon theo loại** + **% pin**, **xanh ≥ ngưỡng /
  đỏ < ngưỡng** (mặc định 20%).
- **Icon ở khay hệ thống** (vùng hidden icons) để bật/ẩn overlay + menu.
- **Tự khởi động** cùng Windows.
- **Tự ẩn overlay khi foreground ở chế độ toàn màn hình** (game/video); hiện lại khi thoát/Alt-Tab.
- Kiến trúc **driver cắm thêm** để thêm thiết bị về sau.

**Non-goals (v1 — làm ở bản sau):**
- Driver Razer Viper V3 Pro; Attack Shark X11 / L90 / RK G68 khi chạy qua dongle 2.4G.
- Lịch sử pin, ước tính thời gian dùng, thông báo toast, đa ngôn ngữ, bộ cài đặt (installer).
- Đa màn hình nâng cao (v1 chỉ bám màn hình chính).
- UI cài đặt đồ hoạ (v1 chỉnh qua file JSON).

**Anti-goals:**
- **Không** truy vấn dongle dồn dập làm rớt/đánh thức thiết bị (có ghi nhận bàn phím `3554:FA09`
  bị ảnh hưởng nếu hỏi liên tục) → polling thưa, chỉ đọc, không gửi lệnh ghi khi chưa cần.
- **Không** chép code GPL của dự án tham khảo; chỉ đọc *tài liệu protocol* và tự probe lại.
- **Không** yêu cầu quyền admin.

## 3. Ràng buộc (constraints)
- Windows 11; **.NET 8**, **WPF**; đóng gói **1 file .exe self-contained**.
- Chạy ở quyền user thường (registry HKCU, HID user-mode).
- Overlay **không chiếm focus**, **không hiện trong Alt-Tab**.

## 4. Các cách đã cân nhắc (approaches)
- **Cách 1 (CHỌN):** chuẩn trước, lớn dần theo driver. Có app xài sớm, rủi ro thấp, sạch pháp lý.
- **Cách 2:** phủ rộng ngay bằng tài liệu protocol — loại vì lâu có bản chạy + rủi ro GPL + nhiều
  code cho thiết bị chưa kiểm chứng.
- **Cách 3:** tool tối giản — loại vì thiếu tính năng và khó mở rộng.
- **Nền tảng C#/.NET WPF** thay vì C++ (năng suất, WinRT BLE dễ) hay Python (đóng gói/HID/overlay kém).

## 5. Kiến trúc
- **Core model:** `BatterySample { DeviceId, Name, Category, Percent, Charging?, LastUpdated, Source }`;
  `DeviceRegistry` giữ danh sách hiện tại.
- **Driver:** `IBatteryReader` — `IReadOnlyList<BatterySample> Read(devices)`. v1 có 2 reader:
  `BluetoothPropertyReader`, `AulaCompxDongleReader`.
- **Device discovery:** liệt kê PnP/HID + BLE lúc khởi động; lắng nghe `WM_DEVICECHANGE` để
  thêm/bớt thiết bị khi cắm/rút.
- **Poller:** timer (mặc định **10s**) gọi các reader, gộp kết quả, phát sự kiện cập nhật.
- **UI:** `OverlayWindow` (WPF), `TrayIcon` (NotifyIcon), `SettingsStore` (JSON).
- **System:** `AutoStart` (registry Run), `FullscreenWatcher`, định vị theo work area.

## 6. Đọc pin (v1)
- **BluetoothPropertyReader:** đọc `DEVPKEY_Bluetooth_Battery` (`{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2`)
  cho thiết bị BLE + Bluetooth classic (HFP). Phủ toàn bộ nhóm Bluetooth.
- **AulaCompxDongleReader:** mở HID collection `VID 3554 / PID FA09`, usage page `FF04`,
  `HidD_GetFeature` report id 6 (8 byte). Quan sát: `06 04 02 64 64 64 A9 53` → `0x64 = 100%`.
  - *Cần builder xác minh* byte nào là pin khi pin ≠ 100% (probe lại khi pin tụt, hoặc đối chiếu
    tài liệu protocol "BY keyboard receiver"). Dùng check hợp lệ 0–100.
  - Đọc mỗi 10s, chỉ đọc (không gửi lệnh ghi). *Lưu ý:* mỗi lần đọc có thể đánh thức bàn phím
    `3554:FA09`, nên nếu 10s khiến bàn phím không vào ngủ, sẽ cho phép đặt riêng chu kỳ dongle
    dài hơn trong cấu hình.

## 7. Phân loại thiết bị & icon
- **Category:** Mouse / Keyboard / Headset / Speaker / Controller / Unknown — suy từ HID usage
  page·usage, device class, và tên (ví dụ chứa "mouse", "keyboard", "headset", "speaker"/"loa").
- Mỗi category một **icon vector** dựng sẵn.
- **Màu:** xanh lá khi `% ≥ ngưỡng`, đỏ khi `% < ngưỡng` (mặc định 20%).
- **Override** tên/icon/ẩn từng thiết bị qua settings JSON (UI chỉnh để bản sau).

## 8. Overlay
- WPF `Window`: `WindowStyle=None`, `AllowsTransparency=True`, `Topmost=True`,
  `ShowInTaskbar=False`; thêm `WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE` để không vào Alt-Tab và
  không cướp focus.
- **Vị trí:** góc dưới-trái của `WorkArea` màn hình chính, cách mép vài px; tự định vị lại khi
  đổi độ phân giải/DPI/taskbar.
- **Nội dung:** hàng ngang các "chip" `[icon][%]`, màu theo pin; tooltip hiện tên đầy đủ.
- Click vào overlay v1 không làm gì (tránh cướp focus game).

## 9. Khay hệ thống (hidden icons)
- Một `NotifyIcon`. Windows 11 mặc định xếp icon mới vào vùng overflow (hidden icons) → đúng ý bạn.
- **Trái-click:** bật/ẩn overlay. **Phải-click (menu):** Hiện/Ẩn overlay · danh sách thiết bị + % ·
  Tự khởi động (toggle) · Làm mới ngay · Mở file cài đặt · Thoát.

## 10. Tự khởi động
- `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` trỏ tới exe. Bật mặc định; toggle ở menu;
  không cần admin.

## 11. Ẩn khi toàn màn hình
- `FullscreenWatcher` kiểm tra mỗi ~1s. **Ẩn** overlay khi `SHQueryUserNotificationState()` trả
  `QUNS_RUNNING_D3D_FULL_SCREEN` / `QUNS_PRESENTATION_MODE` / `QUNS_BUSY`; **HOẶC** khi cửa sổ
  foreground phủ kín một màn hình và không phải desktop/shell (bắt YouTube fullscreen trong trình
  duyệt). **Hiện lại** khi thoát/Alt-Tab.

## 12. Lưu cấu hình
- JSON tại `%APPDATA%\BatteryTracker\settings.json`: ngưỡng, chu kỳ poll, autostart, override từng
  thiết bị (tên/icon/ẩn), offset vị trí overlay.

## 13. Việc để cho builder quyết
- Thư viện HID: **raw P/Invoke** (như spike, không phụ thuộc) — đề xuất dùng; hoặc HidSharp.
- Dựng bộ icon vector cho từng category.
- Xác minh byte pin AULA khi pin ≠ 100%.
- Cấu trúc solution/project.

## 14. Lộ trình sau v1
Driver Razer (protocol HyperSpeed: class `07`, cmd `80` pin / `84` sạc), Attack Shark & các dongle
khác (probe thật trên máy), UI cài đặt, toast cảnh báo pin thấp, lịch sử pin.
