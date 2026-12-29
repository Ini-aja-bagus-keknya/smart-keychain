#pragma once
// =====================================================================
//  Konfigurasi firmware Smart Keychain (ESP32 + OLED SSD1306 128x64)
//  Ubah nilai di sini saja, jangan di file lain.
// =====================================================================
#include <Arduino.h>

// ---------- Pin ----------
#if defined(CONFIG_IDF_TARGET_ESP32C3)
// ESP32-C3 SuperMini, sesuai skema wiring breadboard.
// (GPIO 18/19 di C3 dipakai USB, jadi pinout DevKit V1 tidak bisa dipakai.)
constexpr uint8_t kPinI2cSda = 8;
constexpr uint8_t kPinI2cScl = 9;
constexpr uint8_t kPinButton = 10;      // dinonaktifkan (diganti sensor sentuh)
constexpr uint8_t kPinTouch = 3;        // sensor sentuh TTP223 (I/O -> GPIO 3, Baris 5 kiri)
constexpr uint8_t kPinBatteryAdc = 1;   // pembagi tegangan baterai 2x100kOhm (GPIO 1, Baris 7 kiri)
constexpr uint8_t kPinBuzzer = 4;       // belum dipasang di skema; aman dibiarkan kosong
#else
// ESP32 DevKit V1, sesuai PROJECT_CONTEXT.md bagian 3.1
constexpr uint8_t kPinI2cSda = 21;
constexpr uint8_t kPinI2cScl = 22;
constexpr uint8_t kPinButton = 19;
constexpr uint8_t kPinTouch = 4;
constexpr uint8_t kPinBatteryAdc = 34;
constexpr uint8_t kPinBuzzer = 18;
#endif

// ---------- Komunikasi ----------
constexpr uint32_t kSerialBaud = 115200;  // samakan dengan DefaultBaudRate di C#
#define KC_USE_BT_SERIAL 0                // 1 = aktifkan Bluetooth SPP (hanya ESP32 classic, bukan C3/S3)
#define KC_BT_DEVICE_NAME "SmartKeychain"
#define KC_USE_BLE 1                      // 1 = aktifkan Bluetooth Low Energy (BLE UART untuk HP Android/iOS & ESP32-C3)
#define KC_BLE_DEVICE_NAME "SmartKeychain"
#define KC_DEBUG_LOG 0                    // 1 = kirim baris "LOG:..." ke serial (jangan aktif saat demo)

// ---------- Perilaku ----------
constexpr bool kChirpOnFaceChange = true;
constexpr bool kBuzzerEnabled = true;
constexpr uint32_t kIdleSleepyMs = 15000; // 15 detik diam di mode Wajah -> otomatis Mengantuk

// ---------- Tombol Fisik ----------
constexpr bool kButtonEnabled = false;    // dimatikan karena sudah memakai sensor sentuh TTP223
constexpr uint16_t kDebounceMs = 30;
constexpr uint16_t kHoldMs = 1500;

// ---------- Sensor Sentuh (TTP223) ----------
constexpr bool kTouchEnabled = true;
constexpr bool kTouchActiveHigh = true;     // TTP223 standar: HIGH saat disentuh, LOW saat idle
constexpr uint16_t kTouchDebounceMs = 25;
constexpr uint16_t kTouchPetMs = 450;       // disentuh >= 450 ms (elus) -> Senyum (Happy)
constexpr uint16_t kTouchTapWindowMs = 420; // jeda tunggu untuk menghitung ketukan ganda (tap-tap)

// ---------- Monitor Baterai Li-Po 3.7V (2 Resistor 100kOhm / 10kOhm) ----------
constexpr bool kBatteryEnabled = true;
constexpr float kBatteryDividerRatio = 2.0f;  // 2 resistor sama besar (mis. 100k + 100k)
constexpr uint16_t kBatteryEmptyMv = 3300;    // 0% (~3.30V)
constexpr uint16_t kBatteryFullMv = 4200;     // 100% (~4.20V)
constexpr uint16_t kBatteryPresencePulldownMv = 350;  // di bawah ini = resistor belum terpasang
constexpr uint8_t kLowBatteryPercent = 15;    // tampilkan layar LOWBAT saat <= 15%
constexpr uint8_t kLowBatteryRecoverPercent = 20;
constexpr uint32_t kBatterySampleMs = 1500;
constexpr uint32_t kBatteryReportMs = 5000;

// ---------- Handshake ----------
constexpr uint16_t kReadyRepeatMs = 3000;

// ---------- Display ----------
constexpr uint16_t kFrameMsFace = 30;
constexpr uint16_t kFrameMsClock = 250;
constexpr uint16_t kFrameMsImage = 500;
constexpr uint16_t kFrameMsLowBat = 400;
