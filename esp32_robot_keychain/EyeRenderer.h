#pragma once
// =====================================================================
//  Menggambar mata robot yang hidup & dinamis di OLED 128x64 (1-bit).
//  Mendukung lirikan alami, pantulan ceria, Zzz mengambang saat ngantuk,
//  orbit pusing, dan ekspresi marah (alis V tajam + getar + urat marah).
//  Bentuk, ukuran, dan timing sinkron dengan preview JS di aplikasi Mimo.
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

  void draw(U8G2& d, uint32_t nowMs, bool animate = true) const {
    const uint32_t t = animate ? (nowMs - _startMs) : 0;
    const Eye eL = eyeLeft();
    const Eye eR = eyeRight();
    d.setDrawColor(1);

    int dx = 0;
    int dy = 0;

    switch (_emotion) {
      case Emotion::Normal: {
        // Lirikan mata alami (kanan-kiri-atas) + napas halus + kedip ganda sesekali
        computeNormalGaze(t, animate, dx, dy);
        const float f = doubleBlinkFactor(t, 3400);
        drawEye(d, eL, f, dx, dy);
        drawEye(d, eR, f, dx, dy);
        break;
      }
      case Emotion::Happy: {
        // Pantulan ceria naik-turun + kilau kecil di pipi
        dy = animate ? -lroundf(fabsf(sinf(t / 280.0f)) * 3.0f) : 0;
        dx = animate ? lroundf(sinf(t / 560.0f) * 2.0f) : 0;
        const float f = blinkFactor(t, 3400);
        drawHappyEye(d, eL, f, dx, dy);
        drawHappyEye(d, eR, f, dx, dy);
        drawHappySparkles(d, t, animate, dx, dy);
        break;
      }
      case Emotion::Sleepy: {
        // Kepala mengangguk pelan + kelopak berat + huruf "zZ" mengambang
        dy = animate ? lroundf(sinf(t / 900.0f) * 1.8f + 1.0f) : 1;
        dx = animate ? lroundf(sinf(t / 1400.0f) * 1.5f) : 0;
        drawEye(d, eL, 1.0f, dx, dy);
        drawEye(d, eR, 1.0f, dx, dy);
        const int lid = lroundf(eL.y + dy + eL.h * 0.48f + (animate ? sinf(t / 700.0f) * 2.4f : 0.0f));
        d.setDrawColor(0);
        d.drawBox(0, 0, 128, lid);
        d.setDrawColor(1);
        drawSleepyZzz(d, t, animate);
        break;
      }
      case Emotion::Blink: {
        dx = animate ? lroundf(sinf(t / 450.0f) * 3.0f) : 0;
        const float f = blinkFactor(t, 900);
        drawEye(d, eL, f, dx, 0);
        drawEye(d, eR, f, dx, 0);
        break;
      }
      case Emotion::Wink: {
        dy = animate ? lroundf(sinf(t / 420.0f) * 1.5f) : 0;
        dx = animate ? lroundf(sinf(t / 840.0f) * 2.0f) : 0;
        drawEye(d, eL, blinkFactor(t, 3200), dx, dy);
        const float cx = eR.x + dx + eR.w / 2.0f;
        const float cy = eR.y + dy + eR.h / 2.0f;
        strokeCurve(d, eR.x + dx + 3, cy + 2, cx, cy - 8, eR.x + dx + eR.w - 3, cy + 2, 4);
        break;
      }
      case Emotion::Dizzy: {
        // Orbit goyang + spiral berlawanan arah
        dx = animate ? lroundf(cosf(t / 220.0f) * 3.0f) : 0;
        dy = animate ? lroundf(sinf(t / 220.0f) * 2.0f) : 0;
        const float turn = t / 420.0f;
        drawSpiral(d, eL.x + dx + eL.w / 2.0f, eL.y + dy + eL.h / 2.0f, turn);
        drawSpiral(d, eR.x + dx + eR.w / 2.0f, eR.y + dy + eR.h / 2.0f, -turn + 3.14159265f);
        break;
      }
      case Emotion::Angry: {
        // Getaran marah cepat + mata menyipit tajam dengan alis V menukik + urat marah berkedip
        dx = animate ? lroundf(sinf(t / 45.0f) * 1.8f) : 0;
        dy = animate ? lroundf(cosf(t / 60.0f) * 1.2f) : 0;
        const float f = blinkFactor(t, 2800);
        drawAngryEye(d, eL, true, f, dx, dy);
        drawAngryEye(d, eR, false, f, dx, dy);
        drawAngerVein(d, t, animate);
        break;
      }
    }

    // Mulut ikut parallax ringan dari posisi mata supaya wajah terasa hidup
    drawMouth(d, t, animate, dx / 2, dy / 2);
  }

 private:
  struct Eye { int16_t x, y, w, h; };
  static Eye eyeLeft() { return Eye{24, 6, 30, 32}; }
  static Eye eyeRight() { return Eye{74, 6, 30, 32}; }
  static constexpr int kMouthX = 64;
  static constexpr int kMouthY = 51;

  Emotion _emotion = Emotion::Normal;
  uint32_t _startMs = 0;

  static float smoothstep(float u) {
    if (u <= 0.0f) return 0.0f;
    if (u >= 1.0f) return 1.0f;
    return u * u * (3.0f - 2.0f * u);
  }

  // Siklus lirikan alami berdurasi 7.2 detik: tengah -> kanan -> kiri -> atas-kanan -> tengah
  static void computeNormalGaze(uint32_t t, bool animate, int& dx, int& dy) {
    if (!animate) {
      dx = 0;
      dy = 0;
      return;
    }
    static const float kWayX[] = {0.0f, 6.0f, 0.0f, -6.0f, 4.0f, 0.0f};
    static const float kWayY[] = {0.0f, -1.0f, 0.0f, 1.0f, -2.5f, 0.0f};
    constexpr uint32_t kStepMs = 1200;
    constexpr uint32_t kMoveMs = 260;
    const uint32_t total = kStepMs * 6;
    const uint32_t phase = t % total;
    const uint32_t idx = phase / kStepMs;
    const uint32_t prev = (idx + 5) % 6;
    const uint32_t inStep = phase % kStepMs;
    const float u = smoothstep(static_cast<float>(inStep) / static_cast<float>(kMoveMs));

    const float gx = kWayX[prev] + (kWayX[idx] - kWayX[prev]) * u;
    const float gy = kWayY[prev] + (kWayY[idx] - kWayY[prev]) * u + sinf(t / 1100.0f) * 0.8f;
    dx = lroundf(gx);
    dy = lroundf(gy);
  }

  static float blinkFactor(uint32_t t, uint32_t period) {
    static const float kFrames[] = {1.0f, 0.5f, 0.1f, 0.5f, 1.0f};
    const uint32_t phase = t % period;
    if (phase >= 120) return 1.0f;
    return kFrames[phase / 24];
  }

  // Kedip tunggal biasa, dan tiap 2 siklus sekali melakukan kedip ganda cepat
  static float doubleBlinkFactor(uint32_t t, uint32_t period) {
    const uint32_t cycle = t / period;
    const uint32_t phase = t % period;
    if (phase < 120) return blinkFactor(phase, period);
    if ((cycle % 2 == 1) && phase >= 210 && phase < 330) {
      return blinkFactor(phase - 210, period);
    }
    return 1.0f;
  }

  static void fillRound(U8G2& d, int x, int y, int w, int h, int r) {
    const int maxR = (w < h ? w : h) / 2 - 1;
    if (r > maxR) r = maxR;
    if (r <= 0) d.drawBox(x, y, w, h);
    else d.drawRBox(x, y, w, h, r);
  }

  static void drawEye(U8G2& d, const Eye& e, float factor, int dx, int dy) {
    int h = lroundf(e.h * factor);
    if (h < 3) h = 3;
    const int y = e.y + (e.h - h) / 2 + dy;
    fillRound(d, e.x + dx, y, e.w, h, h < 8 ? 2 : 7);
  }

  // Mata dengan bagian bawah dipotong lengkung: bulan sabit terbalik (senyum)
  static void drawHappyEye(U8G2& d, const Eye& e, float factor, int dx, int dy) {
    drawEye(d, e, factor, dx, dy);
    if (factor <= 0.55f) return;
    const float h = e.h * factor;
    const float top = e.y + (e.h - h) / 2.0f + dy;
    d.setDrawColor(0);
    d.drawFilledEllipse(e.x + dx + e.w / 2, lroundf(top + h + 4), lroundf(e.w * 0.75f), lroundf(h * 0.62f));
    d.setDrawColor(1);
  }

  // Mata marah: kotak mata dipotong segitiga diagonal di bagian atas dalam (alis V tajam)
  static void drawAngryEye(U8G2& d, const Eye& e, bool isLeft, float factor, int dx, int dy) {
    drawEye(d, e, factor, dx, dy);
    if (factor <= 0.45f) return;
    const int ex = e.x + dx;
    const int ey = e.y + dy;
    d.setDrawColor(0);
    if (isLeft) {
      // Potong sudut kanan-atas mata kiri menukik ke dalam
      d.drawTriangle(ex + 2, ey - 2, ex + e.w + 3, ey - 2, ex + e.w + 3, ey + 16);
    } else {
      // Potong sudut kiri-atas mata kanan menukik ke dalam
      d.drawTriangle(ex - 3, ey - 2, ex + e.w - 2, ey - 2, ex - 3, ey + 16);
    }
    d.setDrawColor(1);
  }

  // Kilau pipi kecil berkedip saat senang
  static void drawHappySparkles(U8G2& d, uint32_t t, bool animate, int dx, int dy) {
    if (animate && ((t / 320) % 2 == 1)) {
      d.drawPixel(13 + dx, 36 + dy);
      d.drawPixel(114 + dx, 36 + dy);
      return;
    }
    // Tanda "+" kecil di pipi kiri dan kanan
    const int lx = 13 + dx, rx = 114 + dx, py = 36 + dy;
    d.drawHLine(lx - 2, py, 5);
    d.drawVLine(lx, py - 2, 5);
    d.drawHLine(rx - 2, py, 5);
    d.drawVLine(rx, py - 2, 5);
  }

  // Huruf "z" & "Z" kecil mengambang naik di kanan atas saat mengantuk
  static void drawSleepyZzz(U8G2& d, uint32_t t, bool animate) {
    const float cycle = animate ? fmodf(t / 1800.0f, 1.0f) : 0.35f;
    const int zx1 = 109 + lroundf(sinf(cycle * 6.283f) * 2.0f);
    const int zy1 = 18 - lroundf(cycle * 12.0f);
    drawMiniZ(d, zx1, zy1, 5);

    const float cycle2 = animate ? fmodf(cycle + 0.5f, 1.0f) : 0.78f;
    const int zx2 = 116 + lroundf(cosf(cycle2 * 6.283f) * 2.0f);
    const int zy2 = 16 - lroundf(cycle2 * 11.0f);
    drawMiniZ(d, zx2, zy2, 4);
  }

  static void drawMiniZ(U8G2& d, int x, int y, int size) {
    if (y < 1 || y + size > 62) return;
    d.drawHLine(x, y, size);
    d.drawLine(x + size - 1, y, x, y + size - 1);
    d.drawHLine(x, y + size - 1, size);
  }

  // Simbol urat marah (anger vein) berkedip di pojok kanan atas
  static void drawAngerVein(U8G2& d, uint32_t t, bool animate) {
    if (animate && ((t / 220) % 2 == 1)) return;
    const int cx = 115;
    const int cy = 10;
    // 4 sudut siku menghadap pusat (gaya komik/anime)
    d.drawHLine(cx - 5, cy - 2, 3);
    d.drawVLine(cx - 2, cy - 5, 4);

    d.drawHLine(cx + 2, cy - 2, 3);
    d.drawVLine(cx + 2, cy - 5, 4);

    d.drawHLine(cx - 5, cy + 2, 3);
    d.drawVLine(cx - 2, cy + 2, 4);

    d.drawHLine(cx + 2, cy + 2, 3);
    d.drawVLine(cx + 2, cy + 2, 4);
  }

  static void strokeCurve(U8G2& d, float x1, float y1, float cx, float cy, float x2, float y2, int width) {
    const int half = width / 2;
    const int steps = 28;
    for (int i = 0; i <= steps; i++) {
      const float u = i / static_cast<float>(steps);
      const float m = 1.0f - u;
      const int x = lroundf(m * m * x1 + 2 * m * u * cx + u * u * x2);
      const int y = lroundf(m * m * y1 + 2 * m * u * cy + u * u * y2);
      d.drawBox(x - half, y - half, width, width);
    }
  }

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

  void drawMouth(U8G2& d, uint32_t t, bool animate, int dx, int dy) const {
    const int mx = kMouthX + dx;
    const int my = kMouthY + dy;
    switch (_emotion) {
      case Emotion::Normal:
        strokeCurve(d, mx - 7, my - 2, mx, my + 4, mx + 7, my - 2, 3);
        break;
      case Emotion::Happy: {
        const float open = animate ? (36.0f + fabsf(sinf(t / 280.0f)) * 4.0f) : 38.0f;
        for (int x = mx - 12; x <= mx + 12; x++) {
          const float u = (mx + 12 - x) / 24.0f;
          const int bottom = lroundf((my - 5) + open * u * (1.0f - u));
          d.drawVLine(x, my - 5, bottom - (my - 5) + 1);
        }
        break;
      }
      case Emotion::Sleepy: {
        const int ry = lroundf(3.5f + (animate ? sinf(t / 700.0f) * 1.5f : 0.0f));
        d.drawFilledEllipse(mx, my + 1, 4, ry);
        break;
      }
      case Emotion::Blink:
        d.drawBox(mx - 6, my - 1, 13, 3);
        break;
      case Emotion::Wink:
        strokeCurve(d, mx - 8, my, mx + 2, my + 3, mx + 9, my - 4, 3);
        break;
      case Emotion::Dizzy: {
        int px = 0, py = 0;
        for (int x = -12; x <= 12; x++) {
          const int y = lroundf(my + sinf((x + 12) / 24.0f * 3.14159265f * 3 + t / 200.0f) * 2.5f);
          if (x > -12) thickLine(d, px, py, mx + x, y, true);
          px = mx + x;
          py = y;
        }
        break;
      }
      case Emotion::Angry: {
        // Mulut cemberut / menggeram tajam melengkung ke bawah
        const int jitter = animate ? lroundf(sinf(t / 50.0f) * 1.0f) : 0;
        strokeCurve(d, mx - 10, my + 4 + jitter, mx, my - 5 + jitter, mx + 10, my + 4 + jitter, 3);
        break;
      }
    }
  }
};
