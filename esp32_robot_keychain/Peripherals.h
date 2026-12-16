#pragma once
// =====================================================================
//  Peripheral kecil: buzzer (non-blocking), tombol (debounce + klik/tahan),
//  dan pembaca baris serial.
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
  static constexpr uint8_t kChannel = 0;  // dipakai hanya di core Arduino-ESP32 2.x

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
//  Click dikirim saat tombol dilepas; Hold dikirim begitu lewat kHoldMs
//  (saat masih ditekan), dan pelepasan setelahnya tidak dihitung sebagai Click.
// ---------------------------------------------------------------------
enum class ButtonEvent : uint8_t { None, Click, Hold };

class Button {
 public:
  void begin() { pinMode(kPinButton, INPUT_PULLUP); }

  ButtonEvent poll(uint32_t now) {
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
//  Pembaca baris: mengumpulkan byte sampai '\n'. Baris yang melebihi buffer
//  dibuang seluruhnya (bukan dipotong) supaya payload tidak pernah setengah-setengah.
// ---------------------------------------------------------------------
class LineReader {
 public:
  // true = satu baris lengkap siap di line() (valid sampai feed() berikutnya)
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
  char _buf[384];
  size_t _len = 0;
  bool _overflow = false;
};
