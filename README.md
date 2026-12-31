# Battery Tracker

Theo dõi pin của các thiết bị không dây (chuột, bàn phím, tai nghe, loa, tay cầm)
kết nối qua **Bluetooth**, **dongle** hoặc **USB 2.4GHz**, hiển thị ngay ở **góc trái
thanh taskbar**.

- Mỗi thiết bị là một "chip" gồm **icon theo loại** + phần trăm pin.
- **≥ 20% → xanh lá**, **< 20% → đỏ** (ngưỡng đổi được trong cấu hình).
- **Icon ở khu "hidden icons"** của khay hệ thống: click trái để **ẩn/hiện** thanh pin,
  chuột phải mở menu (danh sách thiết bị, tự khởi động, làm mới, mở cấu hình, thoát).
- **Tự khởi động cùng Windows** (bật sẵn).
- Tự **ẩn khi xem video/chơi game toàn màn hình**, hiện lại khi thoát toàn màn hình
  hoặc Alt-Tab ra ngoài.

## Thiết bị được hỗ trợ

- **Bluetooth** (BLE và classic/HFP): đọc pin qua `DEVPKEY_Bluetooth_Battery`, không cần
  mã riêng từng hãng. Thiết bị **classic** chỉ hiện khi **đang kết nối thật** (kiểm tra qua
  `BluetoothFindFirstDevice`), nên loa/tai nghe tắt nguồn sẽ tự ẩn và bật lên là tự hiện lại —
  không hiện pin cũ Windows còn giữ.
- **Dongle AULA F75** (bàn phím, VID 3554 / PID FA09) — feature report.
- **Dongle Attack Shark X11** (chuột, VID 1D57 / PID FA60) — đọc input report
  (`03 xx 40 xx PP` trên usage page 0x000A), nhớ giá trị cũ khi lỡ nhịp.

Mỗi dòng dongle/2.4G cần một driver (`IBatteryReader`) riêng vì giao thức khác nhau. Dongle
chưa có driver (vd RK G68, Razer Viper) sẽ chưa hiện pin cho tới khi thêm driver.

### Ẩn/hiện thiết bị thủ công

Chuột phải icon pin trong khay → mỗi thiết bị có dấu tick. **Bỏ tick để ẩn** vĩnh viễn một
thiết bị bạn không muốn thấy (lưu vào `settings.json`), tick lại để hiện. Dùng cho thiết bị
vẫn kết nối nhưng bạn không muốn theo dõi.

## Yêu cầu

- Windows 10/11 x64.
- Để **build**: .NET SDK 8. Bản phát hành là **1 file `.exe` self-contained**, máy người
  dùng **không cần** cài .NET.

## Build & test

```powershell
dotnet build
dotnet test
```

## Chạy thử (cần .NET SDK)

```powershell
dotnet run --project src/BatteryTracker.App
```

## Đóng gói 1 file exe

```powershell
dotnet publish src/BatteryTracker.App -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none
```

Kết quả: `src/BatteryTracker.App/bin/Release/net8.0-windows/win-x64/publish/BatteryTracker.App.exe`.
Chép file này tới nơi cố định (vd `C:\Tools\BatteryTracker\`) rồi chạy — lần chạy đầu nó tự
ghi mục tự-khởi-động trỏ đúng vị trí exe.

## Cấu hình

`%APPDATA%\BatteryTracker\settings.json` (mở nhanh từ menu khay). Các khoá:

| Khoá | Mặc định | Ý nghĩa |
|------|----------|---------|
| `ThresholdPercent` | 20 | Dưới mức này → đỏ |
| `PollIntervalSeconds` | 10 | Chu kỳ cập nhật |
| `DonglePollIntervalSeconds` | 10 | Chu kỳ riêng cho dongle |
| `AutoStart` | true | Tự khởi động cùng Windows |
| `OverlayMargin` | 6 | Lề của thanh pin so với mép màn hình |
| `Overrides` | `{}` | Theo từng thiết bị (DeviceId): đổi `Name`, `Icon`, hoặc `Hidden: true` để ẩn |

## Kiến trúc

- `BatteryTracker.Core` — model, phân loại thiết bị, đánh giá mức pin, đọc cấu hình,
  phát hiện toàn màn hình, định vị overlay, các reader (`IBatteryReader`) và HID interop.
- `BatteryTracker.App` — WPF: overlay, tray (WinForms NotifyIcon), watcher toàn màn hình,
  `AppHost` ghép tất cả.
- `BatteryTracker.Probe` — console chỉ để dev kiểm chứng phần cứng.
- `BatteryTracker.Tests` — xUnit.
