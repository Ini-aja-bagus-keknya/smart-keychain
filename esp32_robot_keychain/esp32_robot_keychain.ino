/*
 * Smart Keychain - firmware ESP32 (Cyber-Pet Robot Eye, Touch & Custom Image Companion)
 *
 * Perangkat : ESP32-C3 SuperMini / ESP32 DevKit V1 + OLED SSD1306 0.96" 128x64 (I2C)
 *             + 1 tombol + sensor sentuh TTP223 (opsional) + buzzer pasif (opsional)
 * Library   : U8g2 (oleh olikraus) - install lewat Library Manager
 * Board     : "ESP32C3 Dev Module" / "ESP32 Dev Module" (core Arduino-ESP32 2.x, 3.x, atau 4.x)
 *
 * Protokol, tiap pesan diakhiri '\n':
 *   Host -> ESP32 : FACE:<NORMAL|HAPPY|SLEEPY|BLINK|WINK|DIZZY|ANGRY>
 *                   MODE:<FACE|CLOCK|IMAGE>
 *                   TIME:<YYYY-MM-DD>|<HH:MM:SS>
 *                   IMG:<offset>:<hex_bytes>
 *                   TOUCH:<ON|OFF>
 *                   ANIM:<PLAY|PAUSE>
 *   ESP32 -> Host : EVT:DEVICE:READY | EVT:BTN:CLICK | EVT:BTN:HOLD
 *                   EVT:TOUCH:PET | EVT:TOUCH:TAP1 | EVT:TOUCH:MULTITAP | EVT:TOUCH:ANGRY
 *                   EVT:IDLE:SLEEPY | EVT:BAT:<-1..100>
 *
 * Semua pengaturan (pin, timing, flag) ada di Config.h.
 */
#include <Wire.h>
#include <U8g2lib.h>

#include "Config.h"
#include "Protocol.h"
#include "Peripherals.h"
#include "EyeRenderer.h"
#include "ClockScreenRenderer.h"
#include "ImageScreenRenderer.h"
#include "BatteryScreenRenderer.h"

#if KC_USE_BT_SERIAL
#include <BluetoothSerial.h>
#if !defined(CONFIG_BT_ENABLED) || !defined(CONFIG_BLUEDROID_ENABLED)
#error "Bluetooth Classic tidak tersedia di board ini. Set KC_USE_BT_SERIAL ke 0 di Config.h."
#endif
BluetoothSerial g_bt;
LineReader g_btReader;
#endif

#if KC_USE_BLE
#if defined(ESP_ARDUINO_VERSION_MAJOR) && ESP_ARDUINO_VERSION_MAJOR >= 4
#include <BLE.h>
BLEStream g_bleSerial(2048);
LineReader g_bleReader;
#else
#include <BLEDevice.h>
#include <BLEServer.h>
#include <BLEUtils.h>
#include <BLE2902.h>

constexpr const char* kBleServiceUuid = "6E400001-B5A3-F393-E0A9-E50E24DCCA9E";
constexpr const char* kBleRxUuid = "6E400002-B5A3-F393-E0A9-E50E24DCCA9E";
constexpr const char* kBleTxUuid = "6E400003-B5A3-F393-E0A9-E50E24DCCA9E";
constexpr size_t kBleRxRingSize = 2048;

BLECharacteristic* g_bleTxChar = nullptr;
volatile bool g_bleConnected = false;
volatile bool g_bleNeedAdvertisingRestart = false;
portMUX_TYPE g_bleMux = portMUX_INITIALIZER_UNLOCKED;
uint8_t g_bleRxRing[kBleRxRingSize] = {};
volatile size_t g_bleRxHead = 0;
volatile size_t g_bleRxTail = 0;
LineReader g_bleReader;

class BleRingStream : public Stream {
 public:
  int available() override {
    portENTER_CRITICAL(&g_bleMux);
    const size_t diff = (g_bleRxHead + kBleRxRingSize - g_bleRxTail) % kBleRxRingSize;
    portEXIT_CRITICAL(&g_bleMux);
    return static_cast<int>(diff);
  }
  int read() override {
    int c = -1;
    portENTER_CRITICAL(&g_bleMux);
    if (g_bleRxHead != g_bleRxTail) {
      c = g_bleRxRing[g_bleRxTail];
      g_bleRxTail = (g_bleRxTail + 1) % kBleRxRingSize;
    }
    portEXIT_CRITICAL(&g_bleMux);
    return c;
  }
  int peek() override {
    int c = -1;
    portENTER_CRITICAL(&g_bleMux);
    if (g_bleRxHead != g_bleRxTail) c = g_bleRxRing[g_bleRxTail];
    portEXIT_CRITICAL(&g_bleMux);
    return c;
  }
  size_t write(uint8_t) override { return 0; }
};

BleRingStream g_bleStream;
#endif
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

constexpr uint8_t kMaxLinesPerLoop = 12;

U8G2_SSD1306_128X64_NONAME_F_HW_I2C g_display(U8G2_R0, U8X8_PIN_NONE);

EyeRenderer g_eyes;
ClockScreenRenderer g_clock;
ImageScreenRenderer g_image;
BatteryScreenRenderer g_batteryScreen;
Buzzer g_buzzer;
Button g_button;
TouchSensor g_touch;
BatteryMonitor g_battery;
LineReader g_usbReader;

ScreenMode g_mode = ScreenMode::Face;
bool g_animPlaying = true;
bool g_hostSeen = false;
uint32_t g_nextFrameMs = 0;
uint32_t g_lastReadyMs = 0;
uint32_t g_lastActivityMs = 0;

// ---------------------------------------------------------------------
//  Kirim event ke PC / HP (USB, Bluetooth Classic, dan BLE)
// ---------------------------------------------------------------------
void sendEvent(const char* event) {
  char buf[40];
  const int n = snprintf(buf, sizeof(buf), "EVT:%s\n", event);
  Serial.write(reinterpret_cast<const uint8_t*>(buf), n);
#if KC_USE_BT_SERIAL
  if (g_bt.hasClient()) g_bt.write(reinterpret_cast<const uint8_t*>(buf), n);
#endif
#if KC_USE_BLE
#if defined(ESP_ARDUINO_VERSION_MAJOR) && ESP_ARDUINO_VERSION_MAJOR >= 4
  if (g_bleSerial.isConnected()) {
    g_bleSerial.write(reinterpret_cast<const uint8_t*>(buf), static_cast<size_t>(n));
  }
#else
  if (g_bleConnected && g_bleTxChar != nullptr) {
    g_bleTxChar->setValue(reinterpret_cast<uint8_t*>(buf), static_cast<size_t>(n));
    g_bleTxChar->notify();
  }
#endif
#endif
}

#if KC_USE_BLE
#if defined(ESP_ARDUINO_VERSION_MAJOR) && ESP_ARDUINO_VERSION_MAJOR >= 4
void setupBle() {
  g_bleSerial.onConnect([](const BLEConnInfo& connInfo) {
    (void)connInfo;
    g_hostSeen = false;
    g_lastReadyMs = 0;
    g_battery.forceReportSoon();
  });
  g_bleSerial.begin(KC_BLE_DEVICE_NAME);
}
#else
class BleServerCallbacks : public BLEServerCallbacks {
  void onConnect(BLEServer* pServer) override {
    (void)pServer;
    g_bleConnected = true;
    g_hostSeen = false;
    g_lastReadyMs = 0;
  }
  void onDisconnect(BLEServer* pServer) override {
    (void)pServer;
    g_bleConnected = false;
    g_bleNeedAdvertisingRestart = true;
  }
};

class BleRxCallbacks : public BLECharacteristicCallbacks {
  void onWrite(BLECharacteristic* pCharacteristic) override {
    const uint8_t* data = pCharacteristic->getData();
    const size_t len = pCharacteristic->getLength();
    if (data == nullptr || len == 0) return;

    portENTER_CRITICAL(&g_bleMux);
    for (size_t i = 0; i < len; i++) {
      const size_t next = (g_bleRxHead + 1) % kBleRxRingSize;
      if (next != g_bleRxTail) {
        g_bleRxRing[g_bleRxHead] = data[i];
        g_bleRxHead = next;
      }
    }
    portEXIT_CRITICAL(&g_bleMux);
  }
};

void setupBle() {
  BLEDevice::init(KC_BLE_DEVICE_NAME);
  BLEServer* server = BLEDevice::createServer();
  server->setCallbacks(new BleServerCallbacks());

  BLEService* service = server->createService(kBleServiceUuid);
  g_bleTxChar = service->createCharacteristic(kBleTxUuid, BLECharacteristic::PROPERTY_NOTIFY);
  g_bleTxChar->addDescriptor(new BLE2902());

  BLECharacteristic* rxChar = service->createCharacteristic(
      kBleRxUuid,
      BLECharacteristic::PROPERTY_WRITE | BLECharacteristic::PROPERTY_WRITE_NR);
  rxChar->setCallbacks(new BleRxCallbacks());

  service->start();
  BLEAdvertising* advertising = BLEDevice::getAdvertising();
  advertising->addServiceUUID(kBleServiceUuid);
  advertising->setScanResponse(true);
  BLEDevice::startAdvertising();
}
#endif
#endif

void requestRedraw(uint32_t now) { g_nextFrameMs = now; }

void markActivity(uint32_t now) { g_lastActivityMs = now; }

void setMode(ScreenMode mode, uint32_t now) {
  if (mode == g_mode) return;
  g_mode = mode;
  if (mode == ScreenMode::Face) {
    markActivity(now);
  }
  requestRedraw(now);
  KC_LOG("mode=%d", static_cast<int>(mode));
}

// Tombol menukar tampilan Wajah <-> Jam (bila sedang di Image, kembali ke Wajah)
ScreenMode nextMode() {
  return g_mode == ScreenMode::Face ? ScreenMode::Clock : ScreenMode::Face;
}

// ---------------------------------------------------------------------
//  Perintah dari Host (PC / HP)
// ---------------------------------------------------------------------
void handleCommand(const Command& cmd, uint32_t now) {
  switch (cmd.type) {
    case CmdType::Face: {
      if (cmd.emotion != g_eyes.emotion()) {
        g_eyes.setEmotion(cmd.emotion, now);
        if (kChirpOnFaceChange) g_buzzer.play(Chirp::Face);
      }
      markActivity(now);
      setMode(ScreenMode::Face, now);
      requestRedraw(now);
      break;
    }
    case CmdType::Mode:
      setMode(cmd.mode, now);
      break;
    case CmdType::Time:
      g_clock.setTime(cmd.time, now);
      if (g_mode == ScreenMode::Clock) requestRedraw(now);
      break;
    case CmdType::ImageChunk:
      g_image.setChunk(cmd.imageChunk.offset, cmd.imageChunk.bytes, cmd.imageChunk.length);
      if (g_mode == ScreenMode::Image) requestRedraw(now);
      break;
    case CmdType::TouchConfig:
      g_touch.setEnabled(cmd.touchEnabled);
      break;
    case CmdType::AnimConfig:
      g_animPlaying = cmd.animPlaying;
      if (g_animPlaying) markActivity(now);
      requestRedraw(now);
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
      setMode(nextMode(), now);
      break;
    case ButtonEvent::Hold:
      sendEvent("BTN:HOLD");
      g_buzzer.play(Chirp::Hold);
      break;
    case ButtonEvent::None:
      break;
  }
}

void pollTouch(uint32_t now) {
  switch (g_touch.poll(now)) {
    case TouchGesture::Pet:
      markActivity(now);
      g_eyes.setEmotion(Emotion::Happy, now);
      setMode(ScreenMode::Face, now);
      requestRedraw(now);
      g_buzzer.play(Chirp::Face);
      sendEvent("TOUCH:PET");
      break;
    case TouchGesture::SingleTap:
      markActivity(now);
      g_eyes.setEmotion(Emotion::Wink, now);
      setMode(ScreenMode::Face, now);
      requestRedraw(now);
      g_buzzer.play(Chirp::Click);
      sendEvent("TOUCH:TAP1");
      break;
    case TouchGesture::MultiTap:
      markActivity(now);
      g_eyes.setEmotion(Emotion::Dizzy, now);
      setMode(ScreenMode::Face, now);
      requestRedraw(now);
      g_buzzer.play(Chirp::Hold);
      sendEvent("TOUCH:MULTITAP");
      break;
    case TouchGesture::RapidTap:
      markActivity(now);
      g_eyes.setEmotion(Emotion::Angry, now);
      setMode(ScreenMode::Face, now);
      requestRedraw(now);
      g_buzzer.play(Chirp::Hold);
      sendEvent("TOUCH:ANGRY");
      break;
    case TouchGesture::None:
      break;
  }
}

void pollIdleSleepy(uint32_t now) {
  // Otomatis mengantuk setelah diam > 15 detik, KHUSUS di mode Wajah (tidak berlaku di Jam / Gambar)
  if (g_mode != ScreenMode::Face || !g_animPlaying || g_battery.isLowBattery()) {
    return;
  }
  if (g_eyes.emotion() == Emotion::Sleepy) {
    return;
  }
  if (static_cast<uint32_t>(now - g_lastActivityMs) >= kIdleSleepyMs) {
    g_eyes.setEmotion(Emotion::Sleepy, now);
    requestRedraw(now);
    sendEvent("IDLE:SLEEPY");
  }
}

void sendBatteryEvent() {
  char evt[20];
  snprintf(evt, sizeof(evt), "BAT:%d", g_battery.percent());
  sendEvent(evt);
}

// ---------------------------------------------------------------------
//  Render
// ---------------------------------------------------------------------
void renderFrame(uint32_t now) {
  uint16_t interval = kFrameMsFace;
  g_display.clearBuffer();
  if (g_battery.isLowBattery()) {
    g_batteryScreen.draw(g_display, g_battery.percent(), now);
    interval = kFrameMsLowBat;
  } else {
    switch (g_mode) {
      case ScreenMode::Face:
        g_eyes.draw(g_display, now, g_animPlaying);
        interval = g_animPlaying ? kFrameMsFace : 250;
        break;
      case ScreenMode::Clock:
        g_clock.draw(g_display, now, g_animPlaying);
        interval = kFrameMsClock;
        break;
      case ScreenMode::Image:
        g_image.draw(g_display);
        interval = kFrameMsImage;
        break;
    }
  }
  g_display.sendBuffer();
  g_nextFrameMs = now + interval;
}

// ---------------------------------------------------------------------
//  Arduino entry points
// ---------------------------------------------------------------------
void setup() {
  Serial.setRxBufferSize(2048);
  Serial.begin(kSerialBaud);
#if defined(ARDUINO_USB_CDC_ON_BOOT) && ARDUINO_USB_CDC_ON_BOOT
  Serial.setTxTimeoutMs(0);
#endif

#if KC_USE_BT_SERIAL
  g_bt.begin(KC_BT_DEVICE_NAME);
#endif

#if KC_USE_BLE
  setupBle();
#endif

  g_button.begin();
  g_touch.begin();
  g_battery.begin();
  g_buzzer.begin();

  Wire.setPins(kPinI2cSda, kPinI2cScl);
  g_display.begin();
  g_display.setBusClock(400000);
  g_display.enableUTF8Print();

  const uint32_t now = millis();
  g_lastActivityMs = now;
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
#if KC_USE_BLE
#if defined(ESP_ARDUINO_VERSION_MAJOR) && ESP_ARDUINO_VERSION_MAJOR >= 4
  pollStream(g_bleSerial, g_bleReader, now);
#else
  if (g_bleNeedAdvertisingRestart) {
    g_bleNeedAdvertisingRestart = false;
    BLEDevice::startAdvertising();
  }
  pollStream(g_bleStream, g_bleReader, now);
#endif
#endif
  pollButton(now);
  pollTouch(now);
  pollIdleSleepy(now);
  if (g_battery.update(now)) {
    sendBatteryEvent();
  }
  g_buzzer.update(now);

  if (!g_hostSeen && static_cast<uint32_t>(now - g_lastReadyMs) >= kReadyRepeatMs) {
    sendEvent("DEVICE:READY");
    g_lastReadyMs = now;
  }

  if (static_cast<int32_t>(now - g_nextFrameMs) >= 0) {
    renderFrame(now);
  }

  delay(1);
}
