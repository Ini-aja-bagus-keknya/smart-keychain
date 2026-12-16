/*
 * Smart Keychain - firmware ESP32 (Cyber-Pet Robot Eye & Music Companion)
 *
 * Perangkat : ESP32 DevKit V1 + OLED SSD1306 0.96" 128x64 (I2C) + 1 tombol + buzzer pasif
 * Library   : U8g2 (oleh olikraus) - install lewat Library Manager
 * Board     : "ESP32 Dev Module" (core Arduino-ESP32 2.x atau 3.x)
 *
 * Protokol (TEAM_CONVENTIONS.md bagian 3), tiap pesan diakhiri '\n', 115200 baud:
 *   PC -> ESP32 : MEDIA:<Artist>|<Title>|<DurSec>|<PosSec>|<PLAY/PAUSE>
 *                 FACE:<NORMAL|HAPPY|SLEEPY|BLINK|WINK|DIZZY|JAMMING>
 *                 MODE:<FACE|MUSIC|CLOCK>
 *                 EQ:<b1>,<b2>,<b3>,<b4>
 *                 TIME:<YYYY-MM-DD>|<HH:MM:SS>        (tambahan, belum disepakati tim)
 *   ESP32 -> PC : EVT:DEVICE:READY | EVT:BTN:CLICK | EVT:BTN:HOLD
 *
 * Semua pengaturan (pin, timing, flag) ada di Config.h.
 */
#include <Wire.h>
#include <U8g2lib.h>

#include "Config.h"
#include "Protocol.h"
#include "Peripherals.h"
#include "EyeRenderer.h"
#include "MusicScreenRenderer.h"
#include "ClockScreenRenderer.h"

#if KC_USE_BT_SERIAL
#include <BluetoothSerial.h>
#if !defined(CONFIG_BT_ENABLED) || !defined(CONFIG_BLUEDROID_ENABLED)
#error "Bluetooth Classic tidak tersedia di board ini. Set KC_USE_BT_SERIAL ke 0 di Config.h."
#endif
BluetoothSerial g_bt;
LineReader g_btReader;
#endif

#if KC_DEBUG_LOG
#define KC_LOG(...)              \
  do {                           \
    Serial.print("LOG:");        \
    Serial.printf(__VA_ARGS__);  \
    Serial.print('\n');          \
  } while (0)
#else
#define KC_LOG(...) \
  do {              \
  } while (0)
#endif

constexpr uint8_t kMaxLinesPerLoop = 8;  // batasi agar render tidak ikut tertahan saat ada banjir data

U8G2_SSD1306_128X64_NONAME_F_HW_I2C g_display(U8G2_R0, U8X8_PIN_NONE);

EyeRenderer g_eyes;
MusicScreenRenderer g_music;
ClockScreenRenderer g_clock;
Buzzer g_buzzer;
Button g_button;
LineReader g_usbReader;

ScreenMode g_mode = ScreenMode::Face;
bool g_hostSeen = false;       // sudah pernah menerima perintah valid dari PC
uint32_t g_nextFrameMs = 0;
uint32_t g_lastReadyMs = 0;

// ---------------------------------------------------------------------
//  Kirim event ke PC (USB dan, bila aktif, Bluetooth)
// ---------------------------------------------------------------------
void sendEvent(const char* event) {
  char buf[40];
  const int n = snprintf(buf, sizeof(buf), "EVT:%s\n", event);
  Serial.write(reinterpret_cast<const uint8_t*>(buf), n);
#if KC_USE_BT_SERIAL
  if (g_bt.hasClient()) g_bt.write(reinterpret_cast<const uint8_t*>(buf), n);
#endif
}

void requestRedraw(uint32_t now) { g_nextFrameMs = now; }

void setMode(ScreenMode mode, uint32_t now) {
  if (mode == g_mode) return;
  g_mode = mode;
  if (mode == ScreenMode::Music) g_music.restartMarquee(now);
  requestRedraw(now);
  KC_LOG("mode=%d", static_cast<int>(mode));
}

// Urutan tombol: Wajah -> Musik (dilewati bila belum ada lagu) -> Jam -> Wajah
ScreenMode nextMode() {
  switch (g_mode) {
    case ScreenMode::Face:
      return g_music.hasTrack() ? ScreenMode::Music : ScreenMode::Clock;
    case ScreenMode::Music:
      return ScreenMode::Clock;
    default:
      return ScreenMode::Face;
  }
}

// ---------------------------------------------------------------------
//  Perintah dari PC
// ---------------------------------------------------------------------
void handleCommand(const Command& cmd, uint32_t now) {
  switch (cmd.type) {
    case CmdType::Media: {
      const bool isNewTrack = g_music.setTrack(cmd.media, now);
      if (isNewTrack && kAutoSwitchToMusic) setMode(ScreenMode::Music, now);
      break;
    }
    case CmdType::Face: {
      // FACE memaksa layar ke animasi mata. Animasi hanya diulang dari awal bila emosinya berubah,
      // jadi PC boleh mengirim FACE yang sama berulang tanpa membuat mata terus berkedip dari nol.
      if (cmd.emotion != g_eyes.emotion()) {
        g_eyes.setEmotion(cmd.emotion, now);
        if (kChirpOnFaceChange) g_buzzer.play(Chirp::Face);
      }
      setMode(ScreenMode::Face, now);
      requestRedraw(now);
      break;
    }
    case CmdType::Mode:
      setMode(cmd.mode, now);
      break;
    case CmdType::Eq:
      g_music.setEq(cmd.eq, now);
      break;
    case CmdType::Time:
      g_clock.setTime(cmd.time, now);
      if (g_mode == ScreenMode::Clock) requestRedraw(now);
      break;
    case CmdType::None:
      break;
  }
}

void pollStream(Stream& stream, LineReader& reader, uint32_t now) {
  static Command cmd;
  for (uint8_t i = 0; i < kMaxLinesPerLoop && reader.feed(stream); i++) {
    cmd = Command();
    if (parseLine(reader.line(), cmd)) {
      g_hostSeen = true;
      handleCommand(cmd, now);
    } else {
      KC_LOG("baris tidak valid");
    }
  }
}

void pollButton(uint32_t now) {
  switch (g_button.poll(now)) {
    case ButtonEvent::Click:
      sendEvent("BTN:CLICK");
      g_buzzer.play(Chirp::Click);
      // Mode berganti langsung di perangkat (tetap responsif walau PC tidak membalas).
      // Aplikasi C# mengirim MODE:<...> absolut sebagai balasan, jadi hasil akhirnya konsisten.
      setMode(nextMode(), now);
      break;
    case ButtonEvent::Hold:
      sendEvent("BTN:HOLD");  // PC yang menjalankan Play/Pause
      g_buzzer.play(Chirp::Hold);
      break;
    case ButtonEvent::None:
      break;
  }
}

// ---------------------------------------------------------------------
//  Render
// ---------------------------------------------------------------------
void renderFrame(uint32_t now) {
  uint16_t interval = kFrameMsFace;
  g_display.clearBuffer();
  switch (g_mode) {
    case ScreenMode::Face:
      g_eyes.setBounceLevel(g_music.energy(now));
      g_eyes.draw(g_display, now);
      interval = kFrameMsFace;
      break;
    case ScreenMode::Music:
      g_music.draw(g_display, now);
      interval = kFrameMsMusic;
      break;
    case ScreenMode::Clock:
      g_clock.draw(g_display, now);
      interval = kFrameMsClock;
      break;
  }
  g_display.sendBuffer();
  g_nextFrameMs = now + interval;
}

// ---------------------------------------------------------------------
//  Arduino entry points
// ---------------------------------------------------------------------
void setup() {
  Serial.setRxBufferSize(1024);  // harus sebelum begin(); MEDIA bisa panjang
  Serial.begin(kSerialBaud);
#if defined(ARDUINO_USB_CDC_ON_BOOT) && ARDUINO_USB_CDC_ON_BOOT
  Serial.setTxTimeoutMs(0);  // USB-CDC native (C3/S3): jangan macet bila tidak ada PC yang membaca
#endif

#if KC_USE_BT_SERIAL
  g_bt.begin(KC_BT_DEVICE_NAME);
#endif

  g_button.begin();
  g_buzzer.begin();

  Wire.setPins(kPinI2cSda, kPinI2cScl);
  g_display.begin();
  g_display.setBusClock(400000);
  g_display.enableUTF8Print();

  const uint32_t now = millis();
  g_eyes.setEmotion(Emotion::Normal, now);
  renderFrame(now);

  g_buzzer.play(Chirp::Startup);
  sendEvent("DEVICE:READY");
  g_lastReadyMs = now;
}

void loop() {
  const uint32_t now = millis();

  pollStream(Serial, g_usbReader, now);
#if KC_USE_BT_SERIAL
  pollStream(g_bt, g_btReader, now);
#endif
  pollButton(now);
  g_buzzer.update(now);

  // Ulangi READY sampai PC pertama kali "bicara". Penting karena membuka port serial dari PC
  // biasanya me-reset ESP32 (DTR/RTS), dan PC mungkin baru siap membaca setelah boot selesai.
  if (!g_hostSeen && static_cast<uint32_t>(now - g_lastReadyMs) >= kReadyRepeatMs) {
    sendEvent("DEVICE:READY");
    g_lastReadyMs = now;
  }

  if (static_cast<int32_t>(now - g_nextFrameMs) >= 0) {
    renderFrame(now);
  }

  delay(1);
}
