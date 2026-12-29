# Mimo — Smart Keychain (ESP32 Cyber-Pet Companion)

Gantungan kunci pintar interaktif berbasis **ESP32-C3 SuperMini** dan layar **OLED 0.96" SSD1306 (128×64)** dengan animasi mata robot ekspresif & dinamis, sensor sentuh kapasitif **TTP223**, mode jam digital, tampilan gambar custom 1-bit dari galeri/kamera, pemantauan baterai Li-Po, aplikasi **Mobile Android "Mimo" (.NET MAUI via Bluetooth LE)**, **Web Dashboard (ASP.NET Core via USB Serial)**, serta **casing 3D parametrik siap cetak**.

Proyek ini dikembangkan menggunakan **C# (.NET 10)** dan **C++ (Arduino-ESP32)** untuk mata kuliah **Pemrograman II**.

<p align="center">
  <img src="casing_3d/mimo_casing_showcase_views.png" alt="Desain Casing 3D Mimo Smart Keychain" width="760">
</p>

---

## Fitur Utama

### Firmware ESP32 (`esp32_robot_keychain`)
- **7 Ekspresi Mata Robot Dinamis:** `Normal` (lirik kanan-kiri-atas alami + kedip ganda), `Happy` (pantul ceria + kilau pipi), `Sleepy` (mengangguk + menguap + animasi `zZ` mengambang), `Blink`, `Wink`, `Dizzy` (spiral berlawanan + goyang orbit), dan `Angry` (alis V tajam + getar marah + simbol urat marah berkedip).
- **Auto-Ngantuk Otomatis (15 Detik — Khusus Mode Wajah):** Jika Mimo didiamkan > 15 detik di mode `FACE`, layar otomatis berubah ke ekspresi `Sleepy` (`EVT:IDLE:SLEEPY`) dan langsung bangun saat disentuh atau diberi perintah baru. Aturan ini **tidak berlaku** saat mode `CLOCK` (Jam) atau `IMAGE` (Gambar Custom) aktif.
- **3 Mode Layar:**
  - `FACE` — animasi mata robot interaktif.
  - `CLOCK` — jam & tanggal digital tersinkronisasi dari HP/PC.
  - `IMAGE` — menampilkan foto/gambar 128×64 1-bit yang dikirim langsung dari aplikasi.
- **Interaksi Sensor Sentuh TTP223 (2-Arah):**
  - **Elus (tahan ≥ 450 ms):** `Happy` / Senang (`EVT:TOUCH:PET`)
  - **Tap 1×:** `Wink` / Kedip sebelah (`EVT:TOUCH:TAP1`)
  - **Tap 2×:** `Dizzy` / Pusing (`EVT:TOUCH:MULTITAP`)
  - **Tap 3×+ cepat:** `Angry` / Marah (`EVT:TOUCH:ANGRY`)
  - Sensor sentuh (`TOUCH:ON/OFF`) dan jeda/putar animasi (`ANIM:PLAY/PAUSE`) dapat dikendalikan langsung dari aplikasi dan tersinkron ke layar OLED fisik.
- **Pemantauan Baterai Li-Po 3.7V:** Membaca tegangan melalui pembagi tegangan 2× resistor sama besar (`GPIO 1` pada ESP32-C3), mengirim persentase berkala (`EVT:BAT:<0..100>`), menampilkan layar peringatan **LOWBAT** saat ≤ 15%, serta aman tanpa peringatan palsu (`EVT:BAT:-1`) bila resistor belum terpasang.
- **Konektivitas Ganda:** **Bluetooth Low Energy (BLE UART)** untuk HP Android/iOS (kompatibel Arduino-ESP32 core v2.x, v3.x, dan v4.x) dan **USB Serial (115200 baud)** untuk PC.

### Aplikasi Mobile "Mimo" (`src/SmartKeychain.Mobile`)
- Dibangun dengan **.NET 10 MAUI Blazor Hybrid** (`com.smartkeychain.mimo`, target Android & iOS/MacCatalyst) lengkap dengan ikon & splash screen kustom Mimo.
- Scan dan sambung langsung ke perangkat `SmartKeychain` via **Bluetooth LE** (`Plugin.BLE`).
- **Gambar Custom (Galeri & Kamera Langsung):** Pilih foto dari galeri atau jepret langsung dari kamera HP, konversi otomatis ke OLED 128×64 1-bit dengan pilihan **Halftone (Floyd-Steinberg)** / **Tegas (Threshold)**, *crop*, *invert*, dan slider kecerahan, lalu kirim ke ESP32.
- **Indikator Baterai Real-Time** di header aplikasi + kontrol **Mode Layar** (`Wajah` / `Jam` / `Gambar`), **Toggle Sensor Sentuh** (`Aktif` / `Mati (Manual)`), **Jeda/Putar Animasi** tersinkron ke OLED fisik, dan **Mode Acak Otomatis**.
- **Mode Simulasi (Virtual Emulator):** Uji seluruh ekspresi, 4 gestur sentuh TTP223, auto-ngantuk 15 detik, dan simulasi persentase baterai (100% / 45% / 12% Lowbat) langsung di HP tanpa alat fisik.

### Web Dashboard (`src/SmartKeychain.Web`)
- Aplikasi **ASP.NET Core MVC (.NET 10)** dengan **Virtual OLED Preview** berbasis HTML5 Canvas.
- Koneksi langsung ke ESP32 melalui **USB Serial (`System.IO.Ports`)** atau **Mock Mode**.
- Pengaturan ganti ekspresi secara manual maupun acak berkala (*random expression service*).

### Casing 3D Parametrik (`casing_3d`)
- Didesain dengan **Build123d** (`mimo_casing_build.py`) berukuran **64 × 44 × 22 mm**, terdiri dari 2 bagian (*front shell* & *back cover*) dengan pengunci *interlocking lip* dan 4 boss sekrup M2 — telah lolos audit CAD (*0 interference*, *0 floating solid*, dan mesh *watertight*).
- Dilengkapi cutout presisi untuk OLED 0.96", USB-C bawah (service firmware ESP32-C3), USB-C kanan + lubang intip LED (charger TP4056), ruang baterai Li-Po 300 mAh bersekat pelindung, slot *slide switch* ON/OFF kiri, zona sentuh atas kanan berdinding tipis 1,3 mm di samping *lug* gantungan kunci untuk TTP223.
- File tersedia lengkap: siap cetak 3D print (**`mimo_front_shell.stl`**, **`mimo_back_cover.stl`**), showcase 3D full-color (**`mimo_casing_showcase.glb`**, **`mimo_casing_showcase.step`**), dan gambar potongan melintang.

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
├── WIRING.md                      # Panduan perakitan breadboard, switch & wiring baterai
├── wiring_diagram_mimo.png        # Diagram wiring terbaru (ESP32-C3 + TTP223 + TP4056 + Switch)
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
| **Monitor Baterai** *(opsional)* | Pembagi tegangan 2× Resistor sama besar (`100 kΩ` / `10 kΩ`) | `5V → R1 → GPIO 1 → R2 → GND` |
| **Daya Portabel** | Li-Po 3.7V 300 mAh + TP4056 USB-C + Slide Switch 3 kaki | `OUT+ → Switch → 5V`, `OUT- → GND` |
| **Buzzer** *(opsional)* | Passive Buzzer 3.3V | `+ → GPIO 4`, `- → GND` |

<p align="center">
  <img src="wiring_diagram_mimo.png" alt="Diagram Wiring Mimo Smart Keychain" width="760">
</p>

> ⚠️ **Keselamatan Baterai & Switch:** Selalu geser **Slide Switch ke posisi OFF** sebelum mencolok kabel USB-C ke ESP32-C3 (upload kode) maupun saat mengisi daya lewat modul TP4056. Jangan pernah menghubungkan baterai/TP4056 ke pin `3V3`, dan jangan menghubungkan `5V` langsung ke `GPIO 1` tanpa 2 resistor pembagi tegangan.

Panduan pemasangan lengkap tersedia di **[WIRING.md](WIRING.md)**.

---

## Protokol Komunikasi (BLE UART & USB Serial)

Komunikasi menggunakan format baris teks diakhiri `\n` (baud rate Serial: `115200`, BLE Nordic UART Service `6E400001-B5A3-F393-E0A9-E50E24DCCA9E`).

| Arah | Format Perintah / Event | Keterangan |
|---|---|---|
| App → ESP32 | `FACE:<NORMAL\|HAPPY\|SLEEPY\|BLINK\|WINK\|DIZZY\|ANGRY>` | Mengubah ekspresi mata robot |
| App → ESP32 | `MODE:<FACE\|CLOCK\|IMAGE>` | Mengganti mode tampilan layar |
| App → ESP32 | `TIME:<YYYY-MM-DD>\|<HH:MM:SS>` | Sinkronisasi tanggal & jam |
| App → ESP32 | `IMG:<offset>:<hex_bytes>` | Mengirim potongan bitmap 128×64 1-bit (maks. 128 byte/baris) |
| App → ESP32 | `TOUCH:<ON\|OFF>` | Mengaktifkan/menonaktifkan respon sensor sentuh fisik |
| App → ESP32 | `ANIM:<PLAY\|PAUSE>` | Menjalankan atau menjeda animasi layar OLED |
| ESP32 → App | `EVT:DEVICE:READY` | Perangkat siap menerima perintah |
| ESP32 → App | `EVT:TOUCH:<PET\|TAP1\|MULTITAP\|ANGRY>` | Event gestur dari sensor sentuh TTP223 |
| ESP32 → App | `EVT:BTN:<CLICK\|HOLD>` | Event tombol fisik (jika diaktifkan di `Config.h`) |
| ESP32 → App | `EVT:IDLE:SLEEPY` | Perangkat otomatis mengantuk setelah 15 detik diam di mode Wajah |
| ESP32 → App | `EVT:BAT:<-1..100>` | Persentase baterai (`-1` jika resistor divider belum terpasang) |

---

## Cara Menjalankan Proyek

### 1. Upload Firmware ke ESP32
1. Geser **Slide Switch baterai ke OFF** terlebih dahulu.
2. Buka `esp32_robot_keychain/esp32_robot_keychain.ino` di **Arduino IDE**.
3. Install board **esp32** (Espressif) dan library **U8g2** (oleh *olikraus*) melalui Library Manager.
4. Pilih board **ESP32C3 Dev Module** (aktifkan *USB CDC On Boot* jika memakai ESP32-C3 SuperMini) atau **ESP32 Dev Module**.
5. Klik **Upload**, lalu cabut USB sebelum menggeser switch ke **ON**.

### 2. Menjalankan Web Dashboard (.NET 10)
Pastikan **.NET 10 SDK** sudah terpasang, lalu jalankan:

```bash
dotnet run --project src/SmartKeychain.Web/SmartKeychain.Web.csproj
```

Buka browser di `http://localhost:5080`. Tersedia **Mock Mode** (tanpa hardware) dan koneksi langsung via port COM/Serial.

### 3. Build & Publish Aplikasi Mobile Mimo (.NET MAUI Android)
Pastikan workload `maui-android`, Android SDK, dan JDK sudah terpasang:

```bash
dotnet workload install maui-android
dotnet build src/SmartKeychain.Mobile/SmartKeychain.Mobile.csproj -f net10.0-android
```

Untuk menghasilkan file **APK Release** siap pasang di HP Android:

```bash
dotnet publish src/SmartKeychain.Mobile/SmartKeychain.Mobile.csproj -f net10.0-android -c Release -p:AndroidPackageFormat=apk
```

*(File `.apk` tidak di-commit ke Git dan otomatis diabaikan oleh `.gitignore`; hasil build berada di `src/SmartKeychain.Mobile/bin/Release/net10.0-android/publish/`.)*

### 4. Melihat & Mencetak Casing 3D
- **Presentasi / Preview 3D Warna:** Buka `casing_3d/mimo_casing_showcase.glb` langsung di Windows 3D Viewer, PowerPoint, atau browser.
- **Siap Cetak 3D Print (FDM):** Slice `casing_3d/mimo_front_shell.stl` dan `casing_3d/mimo_back_cover.stl` di Cura / Bambu Studio / PrusaSlicer.
- **Edit Dimensi Parametrik:** Ubah parameter di `casing_3d/mimo_casing_build.py` (membutuhkan Python + `build123d`).

---

## Dokumentasi Lainnya

- **[WIRING.md](WIRING.md)** — Pinout detail, koordinat breadboard, pemasangan slide switch, resistor baterai, dan TP4056.
- **[PROJECT_CONTEXT.md](PROJECT_CONTEXT.md)** — Spesifikasi konsep, BOM, dan arsitektur sistem.
- **[TEAM_CONVENTIONS.md](TEAM_CONVENTIONS.md)** — Standar penamaan C#, aturan layer, dan alur kerja tim.

---

## Lisensi

Proyek ini dirilis di bawah lisensi yang tercantum pada file [LICENSE](LICENSE).
