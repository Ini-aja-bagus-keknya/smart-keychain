#pragma once
// =====================================================================
//  Peripheral kecil: buzzer (non-blocking), tombol (debounce + klik/tahan),
//  sensor sentuh TTP223 (elus vs tap-tap), dan pembaca baris serial/BLE.
// =====================================================================
#include <Arduino.h>
#include <initializer_list>
#include "Config.h"

// ---------------------------------------------------------------------
//  Buzzer pasif dengan antrian nada, tidak memakai delay()
// ---------------------------------------------------------------------
enum class Chirp : uint8_t { Startup, Click, Hold, Face };

class Buzzer {
 public:
  void begin() {
    if (!kBuzzerEnabled) return;
#if defined(ESP_ARDUINO_VERSION_MAJOR) && ESP_ARDUINO_VERSION_MAJOR >= 3
    ledcAttach(kPinBuzzer, 2000, 8);
#else
    ledcSetup(kChannel, 2000, 8);
    ledcAttachPin(kPinBuzzer, kChannel);
#endif
    silence();
  }

  void play(Chirp chirp) {
    if (!kBuzzerEnabled) return;
    switch (chirp) {
      case Chirp::Startup: load({{1000, 60}, {1500, 60}, {2200, 90}}); break;
      case Chirp::Click:   load({{1800, 25}, {0, 10}, {2500, 30}}); break;
      case Chirp::Hold:    load({{2400, 60}, {0, 30}, {2400, 60}}); break;
      case Chirp::Face:    load({{1500, 30}, {2200, 30}, {3000, 40}}); break;
    }
  }

  void update(uint32_t now) {
    if (_count == 0) return;
    if (!_active) {
      startNote(now);
      return;
    }
    if (static_cast<uint32_t>(now - _noteStartMs) >= _notes[_index].ms) {
      _index++;
      if (_index >= _count) {
        _count = 0;
        _active = false;
        silence();
      } else {
        startNote(now);
      }
    }
  }

 private:
  struct Note { uint16_t freq; uint16_t ms; };
  static constexpr uint8_t kMaxNotes = 4;
  static constexpr uint8_t kChannel = 0;

  Note _notes[kMaxNotes] = {};
  uint8_t _count = 0;
  uint8_t _index = 0;
  bool _active = false;
  uint32_t _noteStartMs = 0;

  void load(std::initializer_list<Note> list) {
    _count = 0;
    for (const Note& n : list) {
      if (_count < kMaxNotes) _notes[_count++] = n;
    }
    _index = 0;
    _active = false;
  }

  void startNote(uint32_t now) {
    _active = true;
    _noteStartMs = now;
    writeTone(_notes[_index].freq);
  }

  void silence() { writeTone(0); }

  void writeTone(uint16_t freq) {
#if defined(ESP_ARDUINO_VERSION_MAJOR) && ESP_ARDUINO_VERSION_MAJOR >= 3
    ledcWriteTone(kPinBuzzer, freq);
#else
    ledcWriteTone(kChannel, freq);
#endif
  }
};

// ---------------------------------------------------------------------
//  Tombol aktif-LOW (ke GND, INPUT_PULLUP)
// ---------------------------------------------------------------------
enum class ButtonEvent : uint8_t { None, Click, Hold };

class Button {
 public:
  void begin() {
    if (!kButtonEnabled) return;
    pinMode(kPinButton, INPUT_PULLUP);
  }

  ButtonEvent poll(uint32_t now) {
    if (!kButtonEnabled) return ButtonEvent::None;
    const bool raw = digitalRead(kPinButton) == LOW;
    if (raw != _raw) {
      _raw = raw;
      _rawChangedMs = now;
    }
    if (_raw != _pressed && static_cast<uint32_t>(now - _rawChangedMs) >= kDebounceMs) {
      _pressed = _raw;
      if (_pressed) {
        _pressedMs = now;
        _holdFired = false;
      } else if (!_holdFired) {
        return ButtonEvent::Click;
      }
    }
    if (_pressed && !_holdFired && static_cast<uint32_t>(now - _pressedMs) >= kHoldMs) {
      _holdFired = true;
      return ButtonEvent::Hold;
    }
    return ButtonEvent::None;
  }

 private:
  bool _raw = false;
  bool _pressed = false;
  bool _holdFired = false;
  uint32_t _rawChangedMs = 0;
  uint32_t _pressedMs = 0;
};

// ---------------------------------------------------------------------
//  Sensor sentuh TTP223:
//   - Disentuh lama / elus (>= kTouchPetMs) -> TouchGesture::Pet (Senyum)
//   - Ketuk 1x cepat -> TouchGesture::SingleTap (Wink)
//   - Ketuk 2x cepat -> TouchGesture::MultiTap (Pusing)
//   - Ketuk >= 3x cepat -> TouchGesture::RapidTap (Marah!)
// ---------------------------------------------------------------------
enum class TouchGesture : uint8_t { None, Pet, SingleTap, MultiTap, RapidTap };

class TouchSensor {
 public:
  void begin() {
    if (!kTouchEnabled) return;
    pinMode(kPinTouch, kTouchActiveHigh ? INPUT_PULLDOWN : INPUT_PULLUP);
  }

  void setEnabled(bool enabled) {
    if (_enabled == enabled) return;
    _enabled = enabled;
    _raw = false;
    _pressed = false;
    _petFired = false;
    _tapCount = 0;
  }

  bool isEnabled() const { return _enabled; }

  TouchGesture poll(uint32_t now) {
    if (!kTouchEnabled || !_enabled) return TouchGesture::None;

    const int activeLevel = kTouchActiveHigh ? HIGH : LOW;
    const bool raw = digitalRead(kPinTouch) == activeLevel;

    if (raw != _raw) {
      _raw = raw;
      _rawChangedMs = now;
    }

    if (_raw != _pressed && static_cast<uint32_t>(now - _rawChangedMs) >= kTouchDebounceMs) {
      _pressed = _raw;
      if (_pressed) {
        _pressedMs = now;
        _petFired = false;
      } else if (!_petFired) {
        _tapCount++;
        _lastTapReleaseMs = now;
      }
    }

    if (_pressed && !_petFired && static_cast<uint32_t>(now - _pressedMs) >= kTouchPetMs) {
      _petFired = true;
      _tapCount = 0;
      return TouchGesture::Pet;
    }

    if (!_pressed && _tapCount > 0 && static_cast<uint32_t>(now - _lastTapReleaseMs) >= kTouchTapWindowMs) {
      const uint8_t taps = _tapCount;
      _tapCount = 0;
      if (taps >= 3) return TouchGesture::RapidTap;
      return taps == 2 ? TouchGesture::MultiTap : TouchGesture::SingleTap;
    }

    return TouchGesture::None;
  }

 private:
  bool _enabled = true;
  bool _raw = false;
  bool _pressed = false;
  bool _petFired = false;
  uint8_t _tapCount = 0;
  uint32_t _rawChangedMs = 0;
  uint32_t _pressedMs = 0;
  uint32_t _lastTapReleaseMs = 0;
};

// ---------------------------------------------------------------------
//  Pembaca baris: mengumpulkan byte sampai '\n'.
// ---------------------------------------------------------------------
class LineReader {
 public:
  bool feed(Stream& stream) {
    while (stream.available() > 0) {
      const int c = stream.read();
      if (c < 0) break;
      if (c == '\n') {
        const bool ok = !_overflow;
        const size_t len = _len;
        _len = 0;
        _overflow = false;
        if (ok && len > 0) {
          _buf[len] = '\0';
          return true;
        }
        continue;
      }
      if (c == '\r' || _overflow) continue;
      if (_len < sizeof(_buf) - 1) _buf[_len++] = static_cast<char>(c);
      else _overflow = true;
    }
    return false;
  }

  char* line() { return _buf; }

 private:
  char _buf[512];
  size_t _len = 0;
  bool _overflow = false;
};

// ---------------------------------------------------------------------
//  Monitor Baterai Li-Po via pembagi tegangan 2 resistor (GPIO ADC).
//  Otomatis mendeteksi apakah resistor sudah terpasang (pakai pulldown probe)
//  supaya pin mengambang tidak pernah memicu layar LOWBAT palsu.
// ---------------------------------------------------------------------
class BatteryMonitor {
 public:
  void begin() {
    if (!kBatteryEnabled) return;
    analogReadResolution(12);
    analogSetPinAttenuation(kPinBatteryAdc, ADC_11db);
    sampleNow(millis());
  }

  // Mengembalikan true bila nilai persentase berubah atau saatnya lapor berkala
  bool update(uint32_t now) {
    if (!kBatteryEnabled) return false;
    if (static_cast<uint32_t>(now - _lastSampleMs) >= kBatterySampleMs) {
      sampleNow(now);
    }
    if (static_cast<uint32_t>(now - _lastReportMs) >= kBatteryReportMs) {
      _lastReportMs = now;
      return true;
    }
    return false;
  }

  bool isDetected() const { return _detected; }
  int percent() const { return _detected ? static_cast<int>(_percent) : -1; }
  bool isLowBattery() const { return _detected && _lowBattery; }

  void forceReportSoon() { _lastReportMs = 0; }

 private:
  bool _detected = false;
  bool _lowBattery = false;
  uint8_t _percent = 100;
  float _smoothedMv = 0.0f;
  uint32_t _lastSampleMs = 0;
  uint32_t _lastReportMs = 0;

  void sampleNow(uint32_t now) {
    _lastSampleMs = now;

    // Cek keberadaan pembagi tegangan: tarik sebentar dengan pulldown internal.
    // Jika pin kosong/mengambang -> turun mendekati 0 mV (< kBatteryPresencePulldownMv).
    pinMode(kPinBatteryAdc, INPUT_PULLDOWN);
    delayMicroseconds(250);
    const uint32_t probeMv = analogReadMilliVolts(kPinBatteryAdc);
    pinMode(kPinBatteryAdc, INPUT);
    delayMicroseconds(250);

    if (probeMv < kBatteryPresencePulldownMv) {
      _detected = false;
      _lowBattery = false;
      _smoothedMv = 0.0f;
      return;
    }

    uint32_t sumMv = 0;
    constexpr int kSamples = 16;
    for (int i = 0; i < kSamples; i++) {
      sumMv += analogReadMilliVolts(kPinBatteryAdc);
    }
    const float adcMv = static_cast<float>(sumMv) / kSamples;
    const float battMv = adcMv * kBatteryDividerRatio;

    if (!_detected || _smoothedMv <= 0.0f) {
      _smoothedMv = battMv;
    } else {
      _smoothedMv = _smoothedMv * 0.7f + battMv * 0.3f;
    }

    _detected = true;
    int pct = static_cast<int>(((_smoothedMv - kBatteryEmptyMv) * 100.0f) / (kBatteryFullMv - kBatteryEmptyMv) + 0.5f);
    if (pct < 0) pct = 0;
    if (pct > 100) pct = 100;
    _percent = static_cast<uint8_t>(pct);

    if (!_lowBattery && _percent <= kLowBatteryPercent) {
      _lowBattery = true;
    } else if (_lowBattery && _percent >= kLowBatteryRecoverPercent) {
      _lowBattery = false;
    }
  }
};
