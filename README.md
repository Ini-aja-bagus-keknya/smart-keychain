# Mimo — Smart Keychain (ESP32 Cyber-Pet Companion)

Gantungan kunci pintar interaktif berbasis **ESP32-C3 SuperMini** dan layar **OLED 0.96" SSD1306 (128×64)** dengan animasi mata robot ekspresif, sensor sentuh kapasitif **TTP223**, mode jam digital, tampilan gambar custom 1-bit, pemantauan baterai Li-Po, aplikasi **Mobile (.NET MAUI via Bluetooth LE)**, **Web Dashboard (ASP.NET Core via USB Serial)**, serta **casing 3D parametrik siap cetak**.

Proyek ini dikembangkan menggunakan **C# (.NET 10)** dan **C++ (Arduino-ESP32)** untuk mata kuliah **Pemrograman II**.

<p align="center">
  <img src="casing_3d/mimo_casing_showcase_views.png" alt="Desain Casing 3D Mimo Smart Keychain" width="760">
</p>

---

## Fitur Utama

### Firmware ESP32 (`esp32_robot_keychain`)
- **7 Ekspresi Mata Robot:** `Normal`, `Happy`, `Sleepy`, `Blink`, `Wink`, `Dizzy`, dan `Angry` dengan animasi halus 30 ms/frame.
- **3 Mode Layar:**
  - `FACE` — animasi mata robot interaktif (otomatis mengantuk setelah 15 detik idle).
  - `CLOCK` — jam & tanggal digital tersinkronisasi dari HP/PC.
  - `IMAGE` — menampilkan foto/gambar 128×64 1-bit yang dikirim langsung dari aplikasi.
- **Interaksi Sensor Sentuh TTP223 (2-Arah):**
  - **Elus (tahan ≥ 450 ms):** `Happy` (`EVT:TOUCH:PET`)
  - **Tap 1×:** `Blink` (`EVT:TOUCH:TAP1`)
  - **Tap 2×:** `Dizzy` (`EVT:TOUCH:MULTITAP`)
  - **Tap cepat beruntun:** `Angry` (`EVT:TOUCH:ANGRY`)
  - Sensor sentuh dan animasi dapat dinyalakan/dimatikan dari aplikasi (`TOUCH:ON/OFF`, `ANIM:PLAY/PAUSE`).
- **Pemantauan Baterai Li-Po 3.7V:** Membaca tegangan melalui voltage divider ADC (`GPIO 1` pada ESP32-C3), mengirim persentase secara berkala (`EVT:BAT:<0..100>`), dan menampilkan peringatan layar low-battery saat ≤ 15%.
- **Konektivitas Ganda:** **Bluetooth Low Energy (BLE UART)** untuk HP Android/iOS dan **USB Serial (115200 baud)** untuk PC.

### Aplikasi Mobile "Mimo" (`src/SmartKeychain.Mobile`)
- Dibangun dengan **.NET 10 MAUI Blazor Hybrid** (`com.smartkeychain.mimo`, target Android & iOS/MacCatalyst).
- Scan dan konek langsung ke perangkat `SmartKeychain` via **Bluetooth LE** (`Plugin.BLE`).
- **Simulator Virtual (Mock Mode):** Preview layar OLED 128×64 langsung di HP lengkap dengan tombol uji gestur sentuh & status baterai tanpa hardware fisik.
- **Konversi Gambar ke OLED (`OledImageConverter`):** Pilih foto dari galeri HP, konversi otomatis ke bitmap 128×64 1-bit, lalu kirim ke ESP32 per potongan (*chunk*).
- Kontrol mode, ekspresi, sinkronisasi waktu otomatis, jeda/putar animasi, dan toggle sensor sentuh.

### Web Dashboard (`src/SmartKeychain.Web`)
- Aplikasi **ASP.NET Core MVC (.NET 10)** dengan **Virtual OLED Preview** berbasis HTML5 Canvas.
- Koneksi langsung ke ESP32 melalui **USB Serial (`System.IO.Ports`)** atau **Mock Mode**.
- Pengaturan ganti ekspresi secara manual maupun acak berkala (*random expression service*).

### Casing 3D Parametrik (`casing_3d`)
- Didesain dengan **Build123d** (`mimo_casing_build.py`) berukuran **64 × 44 × 22 mm**, terdiri dari 2 bagian (*front shell* & *back cover*) dengan pengunci *interlocking lip* dan 4 boss sekrup M2.
- Dilengkapi cutout presisi untuk OLED 0.96", USB-C bawah (ESP32-C3), USB-C kanan + lubang LED (TP4056), ruang baterai Li-Po 300 mAh, slot *slide switch* kiri, area dinding atas tipis 1.3 mm untuk sensor sentuh TTP223, serta *lug* gantungan kunci.
- File siap cetak tersedia dalam format **STL** (`mimo_front_shell.stl`, `mimo_back_cover.stl`), **STEP**, **GLB**, dan gambar potongan melintang.

---

## Struktur Repositori

```text
smart-keychain/
├── SmartKeychain.sln              # Solution .NET 10 (Core, Hardware, Web, Mobile)
├── src/
│   ├── SmartKeychain.Core/        # Domain models, interface, protokol & KeychainController
│   ├── SmartKeychain.Hardware/    # Implementasi Serial Port & Mock Channel
│   ├── SmartKeychain.Web/         # Web Dashboard (ASP.NET Core MVC + Virtual OLED)
│   └── SmartKeychain.Mobile/      # Aplikasi Mobile Mimo (.NET MAUI Blazor Hybrid + BLE)
├── esp32_robot_keychain/          # Firmware Arduino C++ (ESP32-C3 / ESP32 DevKit V1)
├── casing_3d/                     # Skrip CAD Build123d, STL siap cetak, STEP, GLB & render
├── WIRING.md                      # Panduan perakitan breadboard & wiring baterai
├── wiring_diagram_mimo.png        # Diagram wiring terbaru (ESP32-C3 + TTP223 + TP4056)
├── PROJECT_CONTEXT.md             # Spesifikasi teknis & konsep proyek
└── TEAM_CONVENTIONS.md            # Standar penamaan C# dan aturan arsitektur tim
```

---

## Kebutuhan Hardware & Wiring

| Komponen | Spesifikasi | Pin ESP32-C3 SuperMini |
|---|---|---|
| **Mikrokontroler** | ESP32-C3 SuperMini *(atau ESP32 DevKit V1)* | — |
| **Layar** | OLED 0.96" I2C SSD1306 (128×64) | `SDA → GPIO 8`, `SCL → GPIO 9`, `VCC → 3V3`, `GND → GND` |
| **Sensor Sentuh** | Modul TTP223 (HW-763) | `I/O → GPIO 3`, `VCC → 3V3`, `GND → GND` |
| **Monitor Baterai** *(opsional)* | Pembagi tegangan 2× Resistor 100 kΩ | `ADC → GPIO 1` |
| **Buzzer** *(opsional)* | Passive Buzzer 3.3V | `+ → GPIO 4`, `- → GND` |
| **Daya Portabel** | Li-Po 3.7V 300 mAh + TP4056 USB-C + Slide Switch | `OUT+ → Switch → 5V`, `OUT- → GND` |

<p align="center">
  <img src="wiring_diagram_mimo.png" alt="Diagram Wiring Mimo Smart Keychain" width="760">
</p>

Panduan pemasangan lengkap (termasuk koordinat lubang breadboard dan keselamatan jalur daya baterai) tersedia di **[WIRING.md](WIRING.md)**.

---

## Protokol Komunikasi (BLE UART & USB Serial)

Komunikasi menggunakan format baris teks diakhiri `\n` (baud rate Serial: `115200`, BLE Nordic UART Service `6E400001-B5A3-F393-E0A9-E50E24DCCA9E`).

| Arah | Format Perintah / Event | Keterangan |
|---|---|---|
| App → ESP32 | `FACE:<NORMAL\|HAPPY\|SLEEPY\|BLINK\|WINK\|DIZZY\|ANGRY>` | Mengubah ekspresi mata robot |
| App → ESP32 | `MODE:<FACE\|CLOCK\|IMAGE>` | Mengganti mode tampilan layar |
| App → ESP32 | `TIME:<YYYY-MM-DD>\|<HH:MM:SS>` | Sinkronisasi tanggal & jam |
| App → ESP32 | `IMG:<offset>:<hex_bytes>` | Mengirim potongan bitmap 128×64 1-bit (maks. 128 byte/baris) |
| App → ESP32 | `TOUCH:<ON\|OFF>` | Mengaktifkan/menonaktifkan respon sensor sentuh |
| App → ESP32 | `ANIM:<PLAY\|PAUSE>` | Menjalankan atau menjeda animasi layar |
| ESP32 → App | `EVT:DEVICE:READY` | Perangkat siap menerima perintah |
| ESP32 → App | `EVT:TOUCH:<PET\|TAP1\|MULTITAP\|ANGRY>` | Event gestur dari sensor sentuh TTP223 |
| ESP32 → App | `EVT:BTN:<CLICK\|HOLD>` | Event tombol fisik (jika diaktifkan) |
| ESP32 → App | `EVT:IDLE:SLEEPY` | Perangkat masuk status mengantuk karena idle |
| ESP32 → App | `EVT:BAT:<-1..100>` | Persentase baterai (`-1` jika sensor divider tidak terpasang) |

---

## Cara Menjalankan Proyek

### 1. Upload Firmware ke ESP32
1. Buka `esp32_robot_keychain/esp32_robot_keychain.ino` di **Arduino IDE**.
2. Install board **esp32** (Espressif) dan library **U8g2** (oleh *olikraus*) melalui Library Manager.
3. Pilih board **ESP32C3 Dev Module** (aktifkan *USB CDC On Boot* jika memakai ESP32-C3 SuperMini) atau **ESP32 Dev Module**.
4. Sesuaikan pin atau flag di `esp32_robot_keychain/Config.h` bila perlu, lalu klik **Upload**.

### 2. Menjalankan Web Dashboard (.NET 10)
Pastikan **.NET 10 SDK** sudah terpasang, lalu jalankan:

```bash
dotnet run --project src/SmartKeychain.Web/SmartKeychain.Web.csproj
```

Buka browser di `http://localhost:5080`. Kamu bisa memilih **Mock Mode** (tanpa hardware) atau menghubungkan ESP32 lewat port COM/Serial.

### 3. Build & Run Aplikasi Mobile Mimo (.NET MAUI Android)
Pastikan workload `maui-android`, Android SDK, dan JDK sudah terpasang:

```bash
dotnet workload install maui-android
dotnet build src/SmartKeychain.Mobile/SmartKeychain.Mobile.csproj -f net10.0-android
```

Untuk build APK Release yang siap dipasang ke HP Android:

```bash
dotnet publish src/SmartKeychain.Mobile/SmartKeychain.Mobile.csproj -f net10.0-android -c Release
```

### 4. Mencetak Casing 3D
File siap slice untuk printer FDM tersedia langsung di folder `casing_3d/`:
- `casing_3d/mimo_front_shell.stl` — cangkang depan + bezel OLED + lug gantungan kunci
- `casing_3d/mimo_back_cover.stl` — penutup belakang + dudukan TP4056 & ruang baterai

Untuk memodifikasi dimensi casing, edit parameter di `casing_3d/mimo_casing_build.py` (membutuhkan Python + `build123d`).

---

## Dokumentasi Lainnya

- **[WIRING.md](WIRING.md)** — Pinout detail, panduan breadboard, dan wiring baterai TP4056.
- **[PROJECT_CONTEXT.md](PROJECT_CONTEXT.md)** — Spesifikasi konsep, BOM, dan arsitektur sistem.
- **[TEAM_CONVENTIONS.md](TEAM_CONVENTIONS.md)** — Standar penamaan C#, aturan layer, dan alur kerja tim.

---

## Lisensi

Proyek ini dirilis di bawah lisensi yang tercantum pada file [LICENSE](LICENSE).
