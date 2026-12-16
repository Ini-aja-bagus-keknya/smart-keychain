#pragma once
// =====================================================================
//  Layar "Now Playing" (PROJECT_CONTEXT.md 6.2):
//    baris 1  ikon play/pause + judul (marquee bila kepanjangan)
//    baris 2  nama artis (marquee bila kepanjangan)
//    baris 3  progress bar
//    baris 4  timer mm:ss / mm:ss + equalizer 4 bar
//  Posisi lagu dijalankan sendiri oleh ESP32 di antara paket MEDIA,
//  jadi PC tidak perlu mengirim tiap detik.
// =====================================================================
#include <U8g2lib.h>
#include <math.h>
#include <stdio.h>
#include <string.h>
#include "Config.h"
#include "Protocol.h"

class MusicScreenRenderer {
 public:
  bool hasTrack() const { return _hasTrack; }

  // Mengembalikan true bila ini lagu BARU (artis/judul/durasi berbeda dari sebelumnya).
  // Paket MEDIA untuk lagu yang sama hanya menyinkronkan posisi dan status play/pause.
  bool setTrack(const MediaData& m, uint32_t nowMs) {
    const bool isNew = !_hasTrack || strcmp(_artist, m.artist) != 0 || strcmp(_title, m.title) != 0 ||
                       _durationSec != m.durationSec;
    if (isNew) {
      strncpy(_artist, m.artist, sizeof(_artist) - 1);
      _artist[sizeof(_artist) - 1] = '\0';
      strncpy(_title, m.title, sizeof(_title) - 1);
      _title[sizeof(_title) - 1] = '\0';
      _durationSec = m.durationSec;
      restartMarquee(nowMs);
    }
    _hasTrack = true;
    _playing = m.playing;
    _basePosSec = m.positionSec;
    _basePosMs = nowMs;
    return isNew;
  }

  void restartMarquee(uint32_t nowMs) { _marqueeStartMs = nowMs; }

  void setEq(const uint8_t bars[4], uint32_t nowMs) {
    for (int i = 0; i < 4; i++) _eq[i] = bars[i];
    _eqMs = nowMs;
    _eqEver = true;
  }

  // Energi 0..1 untuk menggerakkan mata Jamming
  float energy(uint32_t nowMs) const {
    if (!_playing) return 0.3f;
    if (!eqFresh(nowMs)) return 0.6f;
    float sum = 0;
    for (int i = 0; i < 4; i++) sum += _eq[i];
    float e = sum / (4.0f * kEqMaxInput);
    return e > 1.0f ? 1.0f : e;
  }

  void draw(U8G2& d, uint32_t nowMs) const {
    d.setDrawColor(1);
    if (!_hasTrack) {
      d.setFont(u8g2_font_6x12_tf);
      centered(d, "Belum ada lagu", 30);
      centered(d, "Putar musik di PC", 46);
      return;
    }

    drawPlayIcon(d);
    drawMarquee(d, _title, u8g2_font_7x13B_tf, 12, 12, 116, nowMs);
    drawMarquee(d, _artist, u8g2_font_6x12_tf, 0, 28, 128, nowMs);

    const uint32_t pos = position(nowMs);
    drawProgress(d, pos);
    drawTimer(d, pos);
    drawEqualizer(d, nowMs);
  }

 private:
  char _artist[kArtistMax] = "";
  char _title[kTitleMax] = "";
  uint32_t _durationSec = 0;
  uint32_t _basePosSec = 0;
  uint32_t _basePosMs = 0;
  uint32_t _marqueeStartMs = 0;
  uint32_t _eqMs = 0;
  uint8_t _eq[4] = {0, 0, 0, 0};
  bool _eqEver = false;
  bool _hasTrack = false;
  bool _playing = false;

  bool eqFresh(uint32_t nowMs) const { return _eqEver && static_cast<uint32_t>(nowMs - _eqMs) < kEqFreshMs; }

  uint32_t position(uint32_t nowMs) const {
    uint32_t pos = _basePosSec;
    if (_playing) pos += static_cast<uint32_t>(nowMs - _basePosMs) / 1000;
    return pos > _durationSec ? _durationSec : pos;
  }

  static void centered(U8G2& d, const char* text, int baseline) {
    d.drawUTF8((128 - d.getUTF8Width(text)) / 2, baseline, text);
  }

  void drawPlayIcon(U8G2& d) const {
    if (_playing) {
      d.drawTriangle(0, 3, 0, 11, 7, 7);
    } else {
      d.drawBox(0, 3, 3, 9);
      d.drawBox(5, 3, 3, 9);
    }
  }

  // Teks statis bila muat; kalau tidak, ditahan sebentar lalu berjalan ke kiri berulang
  void drawMarquee(U8G2& d, const char* text, const uint8_t* font, int x, int baseline, int areaW,
                   uint32_t nowMs) const {
    d.setFont(font);
    const int w = d.getUTF8Width(text);
    if (w <= areaW) {
      d.drawUTF8(x, baseline, text);
      return;
    }
    const uint32_t elapsed = static_cast<uint32_t>(nowMs - _marqueeStartMs);
    int offset = 0;
    const int cycle = w + kMarqueeGapPx;
    if (elapsed > kMarqueeHoldMs) {
      offset = static_cast<int>(((elapsed - kMarqueeHoldMs) * static_cast<uint32_t>(kMarqueeSpeedPxPerSec) / 1000) %
                                static_cast<uint32_t>(cycle));
    }
    d.setClipWindow(x, 0, x + areaW, 64);
    d.drawUTF8(x - offset, baseline, text);
    d.drawUTF8(x - offset + cycle, baseline, text);
    d.setMaxClipWindow();
  }

  void drawProgress(U8G2& d, uint32_t pos) const {
    d.drawFrame(0, 36, 128, 7);
    if (_durationSec > 0) {
      const int fill = static_cast<int>((124UL * pos) / _durationSec);
      if (fill > 0) d.drawBox(2, 38, fill, 3);
    }
  }

  void drawTimer(U8G2& d, uint32_t pos) const {
    char buf[40];
    snprintf(buf, sizeof(buf), "%02lu:%02lu / %02lu:%02lu", static_cast<unsigned long>(pos / 60),
             static_cast<unsigned long>(pos % 60), static_cast<unsigned long>(_durationSec / 60),
             static_cast<unsigned long>(_durationSec % 60));
    d.setFont(u8g2_font_5x8_tr);
    d.drawStr(0, 61, buf);
  }

  // 4 bar di kanan bawah. Pakai data EQ dari PC bila masih baru; kalau tidak, animasi sintetis
  // saat lagu diputar, dan bar datar saat jeda.
  void drawEqualizer(U8G2& d, uint32_t nowMs) const {
    const int barW = 10, gap = 3, maxH = 16, bottom = 63;
    const int x0 = 128 - (4 * barW + 3 * gap) - 1;
    for (int i = 0; i < 4; i++) {
      float level;  // 0..1
      if (!_playing) {
        level = 0;
      } else if (eqFresh(nowMs)) {
        level = _eq[i] / static_cast<float>(kEqMaxInput);
      } else {
        level = 0.5f + 0.4f * sinf(nowMs / (150.0f + i * 47.0f) + i * 1.7f);
      }
      if (level > 1.0f) level = 1.0f;
      int h = static_cast<int>(lroundf(level * maxH));
      if (h < 1) h = 1;
      d.drawBox(x0 + i * (barW + gap), bottom - h + 1, barW, h);
    }
  }
};
