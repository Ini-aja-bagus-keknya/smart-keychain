# Panduan Wiring Hardware — Smart Keychain (ESP32-C3 SuperMini)

Panduan perakitan sirkuit resmi untuk perangkat keras **Smart Keychain: Expressive Robot Eyes** menggunakan **ESP32-C3 SuperMini**, **OLED 0.96" I2C (SSD1306)**, dan **Push Button 2 kaki**.

---

## 1. Pemetaan Pin Logis (Pinout ESP32-C3 SuperMini)

| Komponen | Pin Komponen | Pin ESP32-C3 SuperMini | Keterangan |
|---|---|---|---|
| **OLED 0.96" I2C** | `GND` | `GND` | Ground bersama |
| | `VCC` | `3V3` | Daya 3.3V (jangan colok ke `5V`) |
| | `SCL` | `GPIO 9` | Jalur clock I2C |
| | `SDA` | `GPIO 8` | Jalur data I2C |
| **Push Button (2 kaki)** | Kaki 1 | `GPIO 10` | Input tombol (`INPUT_PULLUP`) |
| | Kaki 2 | `GND` | Ground bersama |
| **Sensor Sentuh TTP223** | `VCC` | `3V3` | Daya 3.3V |
| | `GND` | `GND` | Ground bersama |
| | `I/O` (`SIG`) | `GPIO 3` | Input sentuh (`INPUT_PULLDOWN`) |
| **Passive Buzzer** *(opsional)* | `+` | `GPIO 4` | Output nada 8-bit |
| | `-` | `GND` | Ground bersama |

---

## 2. Panduan Colok Breadboard (Berdasarkan Koordinat Lubang)

### Orientasi Breadboard
Posisikan breadboard tegak dengan:
- Angka **`1`** di **bawah**, angka **`30`** di **atas**.
- Sisi kiri: kolom **`j i h g f`**.
- Sisi kanan: kolom **`e d c b a`**.

### Langkah 1: Tancapkan Komponen
1. **ESP32-C3 SuperMini:**
   - Port USB-C menghadap **ke bawah** (ke arah tepi baris `1`).
   - Tancapkan mengangkangi parit tengah di **baris `1` sampai `8`**:
     - Deretan kaki kiri (`GPIO 21, 20, 10, 9, 8, 7, 6, 5`) di kolom **`g`** atau **`h`** (**baris `1`–`8`**).
     - Deretan kaki kanan (`GPIO 0, 1, 2, 3, 4, 3V3, GND, 5V`) di kolom **`c`** atau **`d`** (**baris `1`–`8`**).
2. **Layar OLED 0.96":**
   - Posisikan di sisi kiri dengan 4 kaki menghadap ke kanan.
   - Tancapkan di **`16g`**, **`17g`**, **`18g`**, **`19g`** (sisakan kolom `f` kosong untuk kabel).
3. **Push Button (2 kaki):**
   - Tancapkan di sisi kanan atas pada **`21b`** dan **`23b`** *(atau **`21b`** dan **`22b`** jika jarak kakinya rapat)*.

### Langkah 2: Pasang 6 Kabel Jumper
1. **Kabel 1:** **`19f`** $\rightarrow$ **`7a`** *(GND OLED $\rightarrow$ GND ESP32)*
2. **Kabel 2:** **`18f`** $\rightarrow$ **`6a`** *(VCC OLED $\rightarrow$ 3V3 ESP32)*
3. **Kabel 3:** **`17f`** $\rightarrow$ **`4j`** *(SCL OLED $\rightarrow$ GPIO 9)*
4. **Kabel 4:** **`16f`** $\rightarrow$ **`5j`** *(SDA OLED $\rightarrow$ GPIO 8)*
5. **Kabel 5:** **`21a`** $\rightarrow$ **`3j`** *(Tombol Kaki 1 $\rightarrow$ GPIO 10)*
6. **Kabel 6:** **`23a`** *(atau `22a`)* $\rightarrow$ **`7b`** *(Tombol Kaki 2 $\rightarrow$ GND ESP32)*

> ⚠️ **Cek Polaritas OLED:** Pastikan baris **`19`** pada papan OLED tertulis **`GND`** dan baris **`18`** tertulis **`VCC`**. Jika di modul OLED kamu urutannya terbalik (`19` = `VCC`, `18` = `GND`), tukar Kabel 1 dan Kabel 2 menjadi **`19f` $\rightarrow$ `6a`** dan **`18f` $\rightarrow$ `7a`**.

---

## 3. Skema Diagram ASCII

```
         +-----------------------------------------+
         |          ESP32-C3 SUPERMINI             |
         |                                         |
  Baris  |  Kiri (f-j)              Kanan (a-e)    |
   [8]   |  GPIO 5                  5V             | <--- (Dari Switch/Baterai nanti)
   [7]   |  GPIO 6                  GND            | <--- 19f (OLED GND) & 23a (Tombol)
   [6]   |  GPIO 7                  3V3            | <--- 18f (OLED VCC)
   [5]   |  GPIO 8  (SDA)           GPIO 4         | <--- 16f (OLED SDA)
   [4]   |  GPIO 9  (SCL)           GPIO 3         | <--- 17f (OLED SCL)
   [3]   |  GPIO 10 (BTN)           GPIO 2         | <--- 21a (Tombol Kaki 1)
   [2]   |  GPIO 20 (RX)            GPIO 1         |
   [1]   |  GPIO 21 (TX)            GPIO 0         |
         |               [ USB-C ]                 |
         +-----------------------------------------+
```

---

## 4. Tahap Finishing: Jalur Baterai Portabel (Li-Po 3.7V + TP4056 `HW-373`)

Saat menyambungkan **Baterai Li-Po 3.7V** dan **Modul Charger TP4056 Type-C (`HW-373`)**:

1. **Baterai Li-Po Kabel Merah (`+`) $\rightarrow$ pad `B+` TP4056**
2. **Baterai Li-Po Kabel Hitam (`-`) $\rightarrow$ pad `B-` TP4056**
3. **TP4056 `OUT+` $\rightarrow$ kaki pinggir Slide Switch $\rightarrow$ kaki tengah Slide Switch $\rightarrow$ pin `5V` (baris `8` kanan) ESP32-C3** *(jika belum pakai switch, langsung ke pin `5V`, tapi lepas/matikan dulu saat colok USB ke ESP32-C3)*
4. **TP4056 `OUT-` $\rightarrow$ pin `GND` (baris `7` kanan / rel `-`) ESP32-C3**

> ⚠️ **Peringatan Keselamatan:**
> - **Jangan pernah** menyambungkan `OUT+` atau baterai ke pin **`3V3`**; wajib masuk lewat pin **`5V`** agar melewati regulator tegangan 3.3V onboard ESP32-C3.
> - **Jangan sampai terbalik** `B+`/`B-` (ke baterai) dengan `OUT+`/`OUT-` (ke ESP32).
> - Saat upload firmware lewat kabel USB-C ESP32-C3, **matikan sakelar / cabut kabel `OUT+` baterai dulu** supaya jalur daya USB dan baterai tidak bentrok.
