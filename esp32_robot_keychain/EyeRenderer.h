#pragma once
// =====================================================================
//  Menggambar mata robot di OLED 128x64 (1-bit).
//  Bentuk, ukuran, dan timing mengikuti Preview di dasbor web
//  (SmartKeychain.Web/wwwroot/js/keychain-preview.js) supaya layar fisik
//  sama dengan preview. Emosi Jamming tidak ada di preview, jadi dibuat
//  mengikuti PROJECT_CONTEXT.md 6.1 (mata memantul mengikuti ketukan).
// =====================================================================
#include <U8g2lib.h>
#include <math.h>
#include "Protocol.h"

class EyeRenderer {
 public:
  void setEmotion(Emotion emotion, uint32_t nowMs) {
    _emotion = emotion;
    _startMs = nowMs;
  }

  Emotion emotion() const { return _emotion; }

  // 0.0 - 1.0, makin besar makin tinggi pantulan mata saat Jamming
  void setBounceLevel(float level) { _bounceLevel = level < 0 ? 0 : (level > 1 ? 1 : level); }

  void draw(U8G2& d, uint32_t nowMs) const {
    const uint32_t t = nowMs - _startMs;
    const Eye eL = eyeLeft();
    const Eye eR = eyeRight();
    d.setDrawColor(1);
    int dy = 0;

    switch (_emotion) {
      case Emotion::Normal:
        drawEye(d, eL, blinkFactor(t, 3200), 0);
        drawEye(d, eR, blinkFactor(t, 3200), 0);
        break;
      case Emotion::Happy: {
        const float f = blinkFactor(t, 3200);
        drawHappyEye(d, eL, f, 0);
        drawHappyEye(d, eR, f, 0);
        break;
      }
      case Emotion::Sleepy: {
        drawEye(d, eL, 1.0f, 0);
        drawEye(d, eR, 1.0f, 0);
        // Kelopak turun-naik pelan
        const int lid = lroundf(eL.y + eL.h * 0.45f + sinf(t / 700.0f) * 2.0f);
        d.setDrawColor(0);
        d.drawBox(0, 0, 128, lid);
        d.setDrawColor(1);
        break;
      }
      case Emotion::Blink:
        drawEye(d, eL, blinkFactor(t, 900), 0);
        drawEye(d, eR, blinkFactor(t, 900), 0);
        break;
      case Emotion::Wink: {
        drawEye(d, eL, blinkFactor(t, 3200), 0);
        const float cx = eR.x + eR.w / 2.0f;
        const float cy = eR.y + eR.h / 2.0f;
        strokeCurve(d, eR.x + 3, cy + 2, cx, cy - 8, eR.x + eR.w - 3, cy + 2, 4);
        break;
      }
      case Emotion::Dizzy: {
        const float turn = t / 450.0f;
        drawSpiral(d, eL.x + eL.w / 2.0f, eL.y + eL.h / 2.0f, turn);
        drawSpiral(d, eR.x + eR.w / 2.0f, eR.y + eR.h / 2.0f, turn + 3.14159265f);
        break;
      }
      case Emotion::Jamming: {
        // Pantulan naik-turun tiap ketukan (120 BPM). Tinggi pantulan mengikuti energi EQ.
        const float phase = (t % kBeatMs) / static_cast<float>(kBeatMs);
        const float amp = 2.0f + 4.0f * _bounceLevel;
        dy = -static_cast<int>(lroundf(amp * fabsf(sinf(3.14159265f * phase))));
        drawHappyEye(d, eL, 1.0f, dy);
        drawHappyEye(d, eR, 1.0f, dy);
        break;
      }
    }

    // Mulut digambar setelah mata supaya tidak ikut terhapus kelopak/lengkungan
    drawMouth(d, t, dy / 2);
  }

 private:
  struct Eye { int16_t x, y, w, h; };
  // Fungsi (bukan static constexpr) agar aman di core Arduino-ESP32 2.x yang memakai C++11
  static Eye eyeLeft() { return Eye{24, 6, 30, 32}; }
  static Eye eyeRight() { return Eye{74, 6, 30, 32}; }
  static constexpr int kMouthX = 64;
  static constexpr int kMouthY = 51;
  static constexpr uint32_t kBeatMs = 500;

  Emotion _emotion = Emotion::Normal;
  uint32_t _startMs = 0;
  float _bounceLevel = 0.6f;

  // Tinggi mata relatif per 24 ms selama satu kedipan (total 120 ms): 48 -> 24 -> 4 -> 24 -> 48
  static float blinkFactor(uint32_t t, uint32_t period) {
    static const float kFrames[] = {1.0f, 0.5f, 0.1f, 0.5f, 1.0f};
    const uint32_t phase = t % period;
    if (phase >= 120) return 1.0f;
    return kFrames[phase / 24];
  }

  static void fillRound(U8G2& d, int x, int y, int w, int h, int r) {
    const int maxR = (w < h ? w : h) / 2 - 1;  // drawRBox butuh w,h >= 2*(r+1)
    if (r > maxR) r = maxR;
    if (r <= 0) d.drawBox(x, y, w, h);
    else d.drawRBox(x, y, w, h, r);
  }

  static void drawEye(U8G2& d, const Eye& e, float factor, int dy) {
    int h = lroundf(e.h * factor);
    if (h < 3) h = 3;
    const int y = e.y + (e.h - h) / 2 + dy;
    fillRound(d, e.x, y, e.w, h, h < 8 ? 2 : 7);
  }

  // Mata dengan bagian bawah dipotong lengkung: bulan sabit terbalik (senyum)
  static void drawHappyEye(U8G2& d, const Eye& e, float factor, int dy) {
    drawEye(d, e, factor, dy);
    if (factor <= 0.55f) return;  // sedang kedip: lewati lengkungan agar tampak memejam
    const float h = e.h * factor;
    const float top = e.y + (e.h - h) / 2.0f + dy;
    d.setDrawColor(0);
    d.drawFilledEllipse(e.x + e.w / 2, lroundf(top + h + 4), lroundf(e.w * 0.75f), lroundf(h * 0.62f));
    d.setDrawColor(1);
  }

  // Kurva bezier kuadrat dengan ketebalan garis (dicap dengan kotak kecil di tiap titik)
  static void strokeCurve(U8G2& d, float x1, float y1, float cx, float cy, float x2, float y2, int width) {
    const int half = width / 2;
    const int steps = 28;
    for (int i = 0; i <= steps; i++) {
      const float t = i / static_cast<float>(steps);
      const float m = 1.0f - t;
      const int x = lroundf(m * m * x1 + 2 * m * t * cx + t * t * x2);
      const int y = lroundf(m * m * y1 + 2 * m * t * cy + t * t * y2);
      // Kotak width x width: lebih tebal dan rata dibanding cakram kecil di layar 1-bit
      d.drawBox(x - half, y - half, width, width);
    }
  }

  // Garis tebal 2 px antar dua titik (tebal ke arah sumbu-X atau sumbu-Y)
  static void thickLine(U8G2& d, int x0, int y0, int x1, int y1, bool thickY = false) {
    d.drawLine(x0, y0, x1, y1);
    if (thickY) d.drawLine(x0, y0 + 1, x1, y1 + 1);
    else d.drawLine(x0 + 1, y0, x1 + 1, y1);
  }

  static void drawSpiral(U8G2& d, float cx, float cy, float turn) {
    bool first = true;
    int px = 0, py = 0;
    for (float a = 0; a <= 3.14159265f * 5; a += 0.2f) {
      const float r = 1.2f + a * 0.85f;
      const int x = lroundf(cx + cosf(a + turn) * r);
      const int y = lroundf(cy + sinf(a + turn) * r);
      if (!first) thickLine(d, px, py, x, y);
      px = x;
      py = y;
      first = false;
    }
  }

  void drawMouth(U8G2& d, uint32_t t, int dy) const {
    const int mx = kMouthX;
    const int my = kMouthY + dy;
    switch (_emotion) {
      case Emotion::Normal:  // senyum kecil
        strokeCurve(d, mx - 7, my - 2, mx, my + 4, mx + 7, my - 2, 3);
        break;
      case Emotion::Happy:
      case Emotion::Jamming: {  // tertawa lebar, mulut terbuka (isi area di bawah garis y = my-5)
        for (int x = mx - 12; x <= mx + 12; x++) {
          const float u = (mx + 12 - x) / 24.0f;
          const int bottom = lroundf((my - 5) + 38.0f * u * (1.0f - u));
          d.drawVLine(x, my - 5, bottom - (my - 5) + 1);
        }
        break;
      }
      case Emotion::Sleepy: {  // menguap pelan: mulut bulat membesar-mengecil
        const int ry = lroundf(3.5f + sinf(t / 700.0f) * 1.5f);
        d.drawFilledEllipse(mx, my + 1, 4, ry);
        break;
      }
      case Emotion::Blink:  // datar
        d.drawBox(mx - 6, my - 1, 13, 3);
        break;
      case Emotion::Wink:  // senyum miring
        strokeCurve(d, mx - 8, my, mx + 2, my + 3, mx + 9, my - 4, 3);
        break;
      case Emotion::Dizzy: {  // bergelombang, ikut goyang
        int px = 0, py = 0;
        for (int x = -12; x <= 12; x++) {
          const int y = lroundf(my + sinf((x + 12) / 24.0f * 3.14159265f * 3 + t / 200.0f) * 2.5f);
          if (x > -12) thickLine(d, px, py, mx + x, y, true);
          px = mx + x;
          py = y;
        }
        break;
      }
    }
  }
};
