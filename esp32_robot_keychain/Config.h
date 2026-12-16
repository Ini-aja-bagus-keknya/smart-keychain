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
constexpr uint8_t kPinButton = 10;  // kaki lain ke GND, INPUT_PULLUP
constexpr uint8_t kPinBuzzer = 4;   // belum dipasang di skema; aman dibiarkan kosong
#else
// ESP32 DevKit V1, sesuai PROJECT_CONTEXT.md bagian 3.1
constexpr uint8_t kPinI2cSda = 21;
constexpr uint8_t kPinI2cScl = 22;
constexpr uint8_t kPinButton = 19;  // ke GND, INPUT_PULLUP
constexpr uint8_t kPinBuzzer = 18;  // passive buzzer
#endif

// ---------- Komunikasi ----------
constexpr uint32_t kSerialBaud = 115200;  // samakan dengan DefaultBaudRate di C#
#define KC_USE_BT_SERIAL 0                // 1 = aktifkan Bluetooth SPP (hanya ESP32 classic, bukan C3/S3)
#define KC_BT_DEVICE_NAME "SmartKeychain"
#define KC_DEBUG_LOG 0                    // 1 = kirim baris "LOG:..." ke serial (jangan aktif saat demo)

// ---------- Perilaku ----------
constexpr bool kAutoSwitchToMusic = true;   // lagu baru -> layar pindah ke Musik (sesuai spek MVP)
constexpr bool kChirpOnFaceChange = true;   // buzzer bunyi saat emosi berganti
constexpr bool kBuzzerEnabled = true;

// ---------- Tombol ----------
constexpr uint16_t kDebounceMs = 30;
constexpr uint16_t kHoldMs = 1500;          // > 1.5 detik = EVT:BTN:HOLD

// ---------- Handshake ----------
// Selama belum ada perintah valid dari PC, EVT:DEVICE:READY diulang tiap interval ini,
// supaya aplikasi C# yang membuka port belakangan tetap menerima sinyal sinkronisasi.
constexpr uint16_t kReadyRepeatMs = 3000;

// ---------- Display ----------
constexpr uint16_t kFrameMsFace = 30;
constexpr uint16_t kFrameMsMusic = 40;
constexpr uint16_t kFrameMsClock = 250;

// ---------- Layar musik ----------
constexpr uint8_t kEqMaxInput = 32;         // nilai EQ maksimum yang dianggap tinggi bar penuh
constexpr uint16_t kEqFreshMs = 600;        // EQ dari PC dianggap basi setelah ini, lalu pakai animasi sintetis
constexpr uint8_t kMarqueeSpeedPxPerSec = 28;
constexpr uint16_t kMarqueeHoldMs = 1200;   // jeda di awal sebelum teks mulai berjalan
constexpr uint8_t kMarqueeGapPx = 28;       // jarak antar-pengulangan teks