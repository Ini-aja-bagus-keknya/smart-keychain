#pragma once
// =====================================================================
//  Layar jam. ESP32 tidak punya RTC, jadi waktu diambil dari perintah
//  TIME:<YYYY-MM-DD>|<HH:MM:SS> dari PC, lalu dijalankan sendiri dengan millis().
//  Sebelum ada TIME, layar menampilkan "--:--".
// =====================================================================
#include <U8g2lib.h>
#include <stdint.h>
#include <stdio.h>
#include "Protocol.h"

class ClockScreenRenderer {
 public:
  bool synced() const { return _synced; }

  void setTime(const TimeData& t, uint32_t nowMs) {
    _epoch = toEpochSeconds(t);
    _baseMs = nowMs;
    _synced = true;
  }

  void draw(U8G2& d, uint32_t nowMs, bool animate = true) {
    d.setDrawColor(1);
    if (!_synced) {
      d.setFont(u8g2_font_logisoso28_tn);
      centered(d, "--:--", 40);
      d.setFont(u8g2_font_6x12_tf);
      centered(d, "Menunggu PC...", 60);
      return;
    }

    // Majukan jam per detik; selisih unsigned aman terhadap overflow millis()
    while (static_cast<uint32_t>(nowMs - _baseMs) >= 1000) {
      _epoch++;
      _baseMs += 1000;
    }

    const int64_t days = _epoch / 86400;
    const int secOfDay = static_cast<int>(_epoch % 86400);
    const int hour = secOfDay / 3600;
    const int minute = (secOfDay % 3600) / 60;
    const int second = secOfDay % 60;

    // HH, ':' , MM digambar terpisah di posisi tetap supaya titik dua berkedip tanpa menggeser angka
    char hh[12], mm[12];
    snprintf(hh, sizeof(hh), "%02d", hour);
    snprintf(mm, sizeof(mm), "%02d", minute);
    d.setFont(u8g2_font_logisoso28_tn);
    const int wDigits = d.getStrWidth("00");
    const int wColon = d.getStrWidth(":");
    const int gap = 2;
    const int total = wDigits * 2 + wColon + gap * 2;
    const int x0 = (128 - total) / 2;
    d.drawStr(x0, 40, hh);
    if (!animate || second % 2 == 0) d.drawStr(x0 + wDigits + gap, 40, ":");
    d.drawStr(x0 + wDigits + gap + wColon + gap, 40, mm);

    int y, m, dd;
    civilFromDays(days, y, m, dd);
    // 1970-01-01 = Kamis
    static const char* const kDays[] = {"Min", "Sen", "Sel", "Rab", "Kam", "Jum", "Sab"};
    static const char* const kMonths[] = {"Jan", "Feb", "Mar", "Apr", "Mei", "Jun",
                                          "Jul", "Agu", "Sep", "Okt", "Nov", "Des"};
    const int dow = static_cast<int>((days + 4) % 7);
    char date[24];
    snprintf(date, sizeof(date), "%s, %d %s", kDays[dow], dd, kMonths[m - 1]);
    d.setFont(u8g2_font_6x12_tf);
    centered(d, date, 60);
  }

 private:
  int64_t _epoch = 0;  // detik sejak 1970-01-01 00:00:00 pada waktu LOKAL PC (zona waktu sudah termasuk)
  uint32_t _baseMs = 0;
  bool _synced = false;

  static void centered(U8G2& d, const char* text, int baseline) {
    d.drawUTF8((128 - d.getUTF8Width(text)) / 2, baseline, text);
  }

  // Algoritma days_from_civil (Howard Hinnant)
  static int64_t daysFromCivil(int y, int m, int d) {
    y -= m <= 2;
    const int64_t era = (y >= 0 ? y : y - 399) / 400;
    const int yoe = static_cast<int>(y - era * 400);
    const int doy = (153 * (m + (m > 2 ? -3 : 9)) + 2) / 5 + d - 1;
    const int doe = yoe * 365 + yoe / 4 - yoe / 100 + doy;
    return era * 146097 + doe - 719468;
  }

  static void civilFromDays(int64_t z, int& y, int& m, int& d) {
    z += 719468;
    const int64_t era = (z >= 0 ? z : z - 146096) / 146097;
    const int doe = static_cast<int>(z - era * 146097);
    const int yoe = (doe - doe / 1460 + doe / 36524 - doe / 146096) / 365;
    const int64_t yy = yoe + era * 400;
    const int doy = doe - (365 * yoe + yoe / 4 - yoe / 100);
    const int mp = (5 * doy + 2) / 153;
    d = doy - (153 * mp + 2) / 5 + 1;
    m = mp + (mp < 10 ? 3 : -9);
    y = static_cast<int>(yy + (m <= 2));
  }

  static int64_t toEpochSeconds(const TimeData& t) {
    return daysFromCivil(t.year, t.month, t.day) * 86400 + t.hour * 3600 + t.minute * 60 + t.second;
  }
};
