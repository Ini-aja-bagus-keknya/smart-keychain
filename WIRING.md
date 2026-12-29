# Panduan Wiring Hardware — Mimo Smart Keychain (ESP32-C3 SuperMini)

Panduan perakitan sirkuit resmi untuk perangkat keras **Mimo — Smart Keychain** menggunakan **ESP32-C3 SuperMini**, **OLED 0.96" I2C (SSD1306)**, **Sensor Sentuh TTP223 (HW-763)**, **Baterai Li-Po 3.7V 300 mAh + Modul Charger TP4056 Type-C (HW-373)**, **Slide Switch ON/OFF 3 kaki**, dan **Pembagi Tegangan Baterai (opsional)**.

> Lihat diagram visual lengkap di **[wiring_diagram_mimo.png](wiring_diagram_mimo.png)**.

---

## 1. Pemetaan Pin Logis (Pinout ESP32-C3 SuperMini)

| Komponen | Pin Komponen | Pin ESP32-C3 SuperMini | Keterangan |
|---|---|---|---|
| **OLED 0.96" I2C** | `GND` | `GND` | Ground bersama |
| | `VCC` | `3V3` | Daya 3.3V (jangan colok ke `5V`) |
| | `SCL` | `GPIO 9` | Jalur clock I2C |
| | `SDA` | `GPIO 8` | Jalur data I2C |
| **Sensor Sentuh TTP223** | `VCC` | `3V3` | Daya 3.3V |
| | `GND` | `GND` (Rel `-`) | Ground bersama |
| | `I/O` (`SIG`) | `GPIO 3` | Input sentuh (`INPUT_PULLDOWN`) |
| **Daya Baterai + Switch** | `OUT+` TP4056 → Switch tengah → Switch pinggir | `5V` | Jalur positif daya baterai melalui sakelar ON/OFF |
| | `OUT-` TP4056 | `GND` (Rel `-`) | Ground bersama |
| **Monitor Baterai** *(opsional)* | `R1` (`100 kΩ` / `10 kΩ`) | `5V` → `GPIO 1` | Pembagi tegangan atas (setelah switch agar 0 µA saat OFF) |
| | `R2` (`100 kΩ` / `10 kΩ`, nilai sama persis dengan `R1`) | `GPIO 1` → `GND` (Rel `-`) | Pembagi tegangan bawah (aman maks. 2.1V di `GPIO 1`) |
| **Passive Buzzer** *(opsional)* | `+` / `-` | `GPIO 4` / `GND` | Output nada 8-bit |
| **Push Button** *(opsional / nonaktif default)* | Kaki 1 / Kaki 2 | `GPIO 10` / `GND` | Dinonaktifkan di `Config.h` (`kButtonEnabled = false`) karena diganti TTP223 |

---

## 2. Panduan Colok Breadboard (Orientasi Tegak, Baris 1 di Bawah)

### Orientasi Breadboard
- Angka **`1`** di **bawah**, angka **`30`** di **atas**.
- Sisi kiri: kolom **`j i h g f`** + rel daya kiri **`(-)` biru**.
- Sisi kanan: kolom **`e d c b a`**.

### Langkah 1: Tancapkan Komponen Utama
1. **ESP32-C3 SuperMini (Baris `1`–`8`, USB-C di bawah):**
   - Kaki kiri di kolom **`g`** (`1g = 5V`, `2g = GND`, `3g = 3V3`, `4g = GPIO 4`, `5g = GPIO 3`, `6g = GPIO 2`, `7g = GPIO 1`, `8g = GPIO 0`).
   - Kaki kanan di kolom **`c`** (`1c = 21`, `2c = 20`, `3c = 10`, `4c = 9/SCL`, `5c = 8/SDA`, `6c = 7`, `7c = 6`, `8c = 5`).
2. **Layar OLED 0.96" (Baris `16`–`19` sisi kiri, kolom `g`):**
   - `19g = GND`, `18g = VCC`, `17g = SCL`, `16g = SDA`.
3. **Slide Switch ON/OFF 3 kaki (Baris `25`–`27` sisi kanan):**
   - Tancapkan **vertikal melintang 3 baris berbeda** di **`25c`**, **`26c`**, **`27c`** *(jangan sejajar di 1 baris!)*.

### Langkah 2: Pasang Kabel Jumper
1. **Common Ground (Wajib):** **`2h`** (`GND` ESP32) → **Rel Biru Kiri `(-)`**
2. **OLED 0.96":**
   - `19` (`GND`) → **`2j`** (`GND` ESP32)
   - `18` (`VCC`) → **`3i`** (`3V3` ESP32)
   - `17` (`SCL`) → **`4b`** (`GPIO 9` ESP32)
   - `16` (`SDA`) → **`5a`** (`GPIO 8` ESP32)
3. **Sensor Sentuh TTP223 (`HW-763`):**
   - `VCC` → **`3j`** (`3V3` ESP32)
   - `I/O` → **`5j`** (`GPIO 3` ESP32)
   - `GND` → **Rel Biru Kiri `(-)`**
4. **Baterai Li-Po 3.7V + TP4056 Type-C (`HW-373`) + Slide Switch:**
   - Baterai Merah (`+`) → solder ke pad **`B+`** TP4056
   - Baterai Hitam (`-`) → solder ke pad **`B-`** TP4056
   - TP4056 **`OUT-`** → **Rel Biru Kiri `(-)`**
   - TP4056 **`OUT+`** → **`26a`** *(kaki tengah Slide Switch)*
   - Kabel Male-to-Male dari **`25a`** *(kaki pinggir Slide Switch)* → **`1j`** (`5V` ESP32)
   - Baris **`27`** dibiarkan kosong (posisi **OFF**).
5. **Monitor Persentase Baterai (Opsional — 2× Resistor Sama Besar `100 kΩ` atau `10 kΩ`):**
   - **Resistor 1 (`R1`):** **`1i`** (`5V`) → **`7i`** (`GPIO 1`)
   - **Resistor 2 (`R2`):** **`7j`** (`GPIO 1`) → **Rel Biru Kiri `(-)`**
   - *(Jika resistor belum dipasang, biarkan `GPIO 1` kosong. Firmware mendeteksi otomatis dan mengirim `EVT:BAT:-1` tanpa memicu layar LOWBAT palsu.)*

---

## 3. Aturan Keselamatan Pengoperasian

> ⚠️ **Wajib Diperhatikan:**
> - **Upload Firmware (USB-C ESP32-C3):** Geser Slide Switch ke **OFF** (arah baris 27) terlebih dahulu. Selesai upload, cabut kabel USB-C dari ESP32 sebelum menggeser switch ke **ON**.
> - **Mengisi Daya Baterai (USB-C TP4056):** Geser Slide Switch ke **OFF** agar TP4056 mengisi baterai murni dan otomatis berhenti saat penuh (lampu indikator biru/hijau).
> - **Jangan pernah** menyambungkan `OUT+` baterai ke pin **`3V3`** ESP32-C3, dan **jangan pernah** menyambungkan `5V` langsung ke `GPIO 1` tanpa 2 resistor pembagi tegangan.
> - **Jangan mencolok** kabel USB ke ESP32-C3 dan TP4056 secara bersamaan.
