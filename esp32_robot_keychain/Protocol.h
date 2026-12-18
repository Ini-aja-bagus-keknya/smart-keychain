#pragma once
// =====================================================================
//  Parser protokol Smart Keychain (PC -> ESP32).
//  Murni C++ standar (tanpa Arduino) supaya bisa diuji di komputer.
//
//  Format sesuai TEAM_CONVENTIONS.md bagian 3:
//    FACE:<EmotionName>
//    MODE:<FACE/CLOCK>
//  Tambahan (BELUM disepakati tim, lihat catatan):
//    TIME:<YYYY-MM-DD>|<HH:MM:SS>   waktu lokal PC, untuk mode CLOCK
// =====================================================================
#include <stddef.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <strings.h>

enum class Emotion : uint8_t { Normal, Happy, Sleepy, Blink, Wink, Dizzy };
enum class ScreenMode : uint8_t { Face, Clock };
enum class CmdType : uint8_t { None, Face, Mode, Time };

struct TimeData {
  int year, month, day, hour, minute, second;
};

struct Command {
  CmdType type = CmdType::None;
  Emotion emotion = Emotion::Normal;
  ScreenMode mode = ScreenMode::Face;
  TimeData time = {};
};

namespace protocol_detail {

// Salin string dengan batas ukuran tanpa memotong di tengah karakter UTF-8
inline void copyTruncated(char* dst, size_t dstSize, const char* src) {
  size_t len = strlen(src);
  size_t n = len;
  if (n > dstSize - 1) {
    n = dstSize - 1;
    // src[n] adalah byte pertama yang tidak ikut tersalin; kalau itu byte lanjutan
    // (10xxxxxx), berarti n memotong karakter multibyte, jadi mundur ke awal karakter.
    while (n > 0 && (static_cast<uint8_t>(src[n]) & 0xC0) == 0x80) n--;
  }
  memcpy(dst, src, n);
  dst[n] = '\0';
}

inline char* trim(char* s) {
  while (*s == ' ' || *s == '\t') s++;
  size_t len = strlen(s);
  while (len > 0 && (s[len - 1] == ' ' || s[len - 1] == '\t' || s[len - 1] == '\r' || s[len - 1] == '\n')) {
    s[--len] = '\0';
  }
  return s;
}

inline bool toUInt(const char* s, uint32_t& out) {
  while (*s == ' ') s++;
  if (*s < '0' || *s > '9') return false;  // tolak kosong dan tanda minus
  char* end = nullptr;
  unsigned long v = strtoul(s, &end, 10);
  while (*end == ' ') end++;
  if (*end != '\0') return false;
  out = static_cast<uint32_t>(v);
  return true;
}

inline bool parseEmotion(const char* s, Emotion& out) {
  static const struct { const char* name; Emotion value; } kTable[] = {
      {"NORMAL", Emotion::Normal}, {"HAPPY", Emotion::Happy},   {"SLEEPY", Emotion::Sleepy},
      {"BLINK", Emotion::Blink},   {"WINK", Emotion::Wink},     {"DIZZY", Emotion::Dizzy}};
  for (const auto& e : kTable) {
    if (strcasecmp(s, e.name) == 0) {
      out = e.value;
      return true;
    }
  }
  return false;
}

inline bool parseMode(const char* s, ScreenMode& out) {
  if (strcasecmp(s, "FACE") == 0) out = ScreenMode::Face;
  else if (strcasecmp(s, "CLOCK") == 0) out = ScreenMode::Clock;
  else return false;
  return true;
}

inline int daysInMonth(int year, int month) {
  static const int kDays[] = {31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31};
  if (month == 2 && ((year % 4 == 0 && year % 100 != 0) || year % 400 == 0)) return 29;
  return kDays[month - 1];
}

inline bool parseTime(const char* v, TimeData& t) {
  int y, mo, d, h, mi, s;
  char tail;
  if (sscanf(v, "%d-%d-%d|%d:%d:%d%c", &y, &mo, &d, &h, &mi, &s, &tail) != 6) return false;
  if (y < 1970 || y > 2099 || mo < 1 || mo > 12) return false;
  if (d < 1 || d > daysInMonth(y, mo)) return false;
  if (h < 0 || h > 23 || mi < 0 || mi > 59 || s < 0 || s > 59) return false;
  t = {y, mo, d, h, mi, s};
  return true;
}

}  // namespace protocol_detail

// Mem-parse satu baris (tanpa '\n'). `line` DIUBAH di tempat. Mengembalikan false
// untuk baris kosong, keyword tidak dikenal, atau payload rusak.
inline bool parseLine(char* line, Command& out) {
  using namespace protocol_detail;
  char* s = trim(line);
  char* colon = strchr(s, ':');
  if (!colon) return false;
  *colon = '\0';
  char* value = colon + 1;

  if (strcasecmp(s, "FACE") == 0) {
    out.type = CmdType::Face;
    return parseEmotion(trim(value), out.emotion);
  }
  if (strcasecmp(s, "MODE") == 0) {
    out.type = CmdType::Mode;
    return parseMode(trim(value), out.mode);
  }
  if (strcasecmp(s, "TIME") == 0) {
    out.type = CmdType::Time;
    return parseTime(trim(value), out.time);
  }
  return false;
}
