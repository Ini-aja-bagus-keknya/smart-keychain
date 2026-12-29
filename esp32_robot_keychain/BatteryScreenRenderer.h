#pragma once
// =====================================================================
//  Layar peringatan baterai lemah (LOWBAT) pada OLED 128x64.
// =====================================================================
#include <U8g2lib.h>
#include <stdio.h>

class BatteryScreenRenderer {
 public:
  void draw(U8G2& d, int percent, uint32_t nowMs) const {
    const bool blinkOn = ((nowMs / 500) % 2) == 0;
    d.setDrawColor(1);

    // Ikon baterai besar di tengah atas
    const int bx = 36;
    const int by = 8;
    const int bw = 52;
    const int bh = 26;
    d.drawFrame(bx, by, bw, bh);
    d.drawFrame(bx + 1, by + 1, bw - 2, bh - 2);
    d.drawBox(bx + bw, by + 7, 4, 12);  // kepala positif baterai

    if (blinkOn) {
      // 1 bar kecil berkedip + tanda seru
      d.drawBox(bx + 4, by + 4, 8, bh - 8);
      d.setFont(u8g2_font_7x14B_tf);
      d.drawStr(bx + 26, by + 19, "!");
    }

    char label[24];
    if (percent >= 0) {
      snprintf(label, sizeof(label), "LOWBAT %d%%", percent);
    } else {
      snprintf(label, sizeof(label), "LOWBAT");
    }

    d.setFont(u8g2_font_7x14B_tf);
    d.drawUTF8((128 - d.getUTF8Width(label)) / 2, 49, label);

    d.setFont(u8g2_font_6x10_tf);
    const char* sub = "Segera isi daya";
    d.drawUTF8((128 - d.getUTF8Width(sub)) / 2, 62, sub);
  }
};
