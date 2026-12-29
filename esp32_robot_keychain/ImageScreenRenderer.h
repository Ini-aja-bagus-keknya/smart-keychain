#pragma once
// =====================================================================
//  Layar gambar custom 128x64 (1-bit MSB-first, 1024 byte).
// =====================================================================
#include <U8g2lib.h>
#include <stdint.h>
#include <string.h>

class ImageScreenRenderer {
 public:
  static constexpr size_t kBufferSize = 1024;

  void setChunk(uint16_t offset, const uint8_t* data, uint16_t length) {
    if (data == nullptr || offset >= kBufferSize) return;
    size_t count = length;
    if (offset + count > kBufferSize) {
      count = kBufferSize - offset;
    }
    memcpy(_buffer + offset, data, count);
    _hasImage = true;
  }

  bool hasImage() const { return _hasImage; }

  void draw(U8G2& d) const {
    d.setDrawColor(1);
    if (!_hasImage) {
      d.setFont(u8g2_font_6x12_tf);
      const char* l1 = "Belum ada gambar";
      const char* l2 = "Kirim dari Mimo";
      d.drawUTF8((128 - d.getUTF8Width(l1)) / 2, 28, l1);
      d.drawUTF8((128 - d.getUTF8Width(l2)) / 2, 44, l2);
      return;
    }
    d.drawBitmap(0, 0, 16, 64, _buffer);
  }

 private:
  uint8_t _buffer[kBufferSize] = {};
  bool _hasImage = false;
};
