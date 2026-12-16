#pragma once
// =====================================================================
//  Parser protokol Smart Keychain (PC -> ESP32).
//  Murni C++ standar (tanpa Arduino) supaya bisa diuji di komputer.
//
//  Format sesuai TEAM_CONVENTIONS.md bagian 3:
//    MEDIA:<Artist>|<Title>|<DurationSec>|<PositionSec>|<State>
//    FACE:<EmotionName>
//    MODE:<FACE/MUSIC/CLOCK>
//    EQ:<Bar1>,<Bar2>,<Bar3>,<Bar4>
//  Tambahan (BELUM disepakati tim, lihat catatan):
//    TIME:<YYYY-MM-DD>|<HH:MM:SS>   waktu lokal PC, untuk mode CLOCK
// =====================================================================
#include <stddef.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <strings.h>

enum class Emotion : uint8_t { Normal, Happy, Sleepy, Blink, Wink, Dizzy, Jamming };
enum class ScreenMode : uint8_t { Face, Music, Clock };
enum class CmdType : uint8_t { None, Media, Face, Mode, Eq, Time };

constexpr size_t kArtistMax = 64;
constexpr size_t kTitleMax = 96;

struct MediaData {
  char artist[kArtistMax];
  char title[kTitleMax];
  uint32_t durationSec;
  uint32_t positionSec;
  bool playing;
};

struct TimeData {
  int year, month, day, hour, minute, second;
};

struct Command {
  CmdType type = CmdType::None;
  MediaData media = {};
  Emotion emotion = Emotion::Normal;
  ScreenMode mode = ScreenMode::Face;
  uint8_t eq[4] = {0, 0, 0, 0};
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
      {"BLINK", Emotion::Blink},   {"WINK", Emotion::Wink},     {"DIZZY", Emotion::Dizzy},
      {"JAMMING", Emotion::Jamming}};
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
  else if (strcasecmp(s, "MUSIC") == 0) out = ScreenMode::Music;
  else if (strcasecmp(s, "CLOCK") == 0) out = ScreenMode::Clock;
  else return false;
  return true;
}

// Judul/artis boleh mengandung '|', jadi tiga field terakhir dibaca dari belakang:
//   <Artist>|<Title ...>|<Dur>|<Pos>|<State>
inline bool parseMedia(char* v, MediaData& m) {
  char* firstBar = strchr(v, '|');
  if (!firstBar) return false;
  char* stateSep = strrchr(v, '|');
  if (stateSep == firstBar) return false;
  *stateSep = '\0';
  char* posSep = strrchr(v, '|');
  if (!posSep || posSep == firstBar) return false;
  *posSep = '\0';
  char* durSep = strrchr(v, '|');
  if (!durSep || durSep == firstBar) return false;
  *durSep = '\0';

  uint32_t dur = 0, pos = 0;
  if (!toUInt(durSep + 1, dur) || !toUInt(posSep + 1, pos)) return false;

  const char* state = trim(stateSep + 1);
  const char* title = firstBar + 1;
  *firstBar = '\0';

  copyTruncated(m.artist, sizeof(m.artist), trim(v));
  copyTruncated(m.title, sizeof(m.title), trim(const_cast<char*>(title)));
  m.durationSec = dur;
  m.positionSec = pos > dur ? dur : pos;
  m.playing = strcasecmp(state, "PLAY") == 0 || strcasecmp(state, "PLAYING") == 0;
  return true;
}

inline bool parseEq(const char* v, uint8_t out[4]) {
  const char* p = v;
  for (int i = 0; i < 4; i++) {
    while (*p == ' ') p++;
    if (*p < '0' || *p > '9') return false;
    char* end = nullptr;
    unsigned long n = strtoul(p, &end, 10);
    out[i] = n > 255 ? 255 : static_cast<uint8_t>(n);
    p = end;
    while (*p == ' ') p++;
    if (i < 3) {
      if (*p != ',') return false;
      p++;
    }
  }
  return *p == '\0';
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

  if (strcasecmp(s, "MEDIA") == 0) {
    out.type = CmdType::Media;
    return parseMedia(value, out.media);
  }
  if (strcasecmp(s, "FACE") == 0) {
    out.type = CmdType::Face;
    return parseEmotion(trim(value), out.emotion);
  }
  if (strcasecmp(s, "MODE") == 0) {
    out.type = CmdType::Mode;
    return parseMode(trim(value), out.mode);
  }
  if (strcasecmp(s, "EQ") == 0) {
    out.type = CmdType::Eq;
    return parseEq(value, out.eq);
  }
  if (strcasecmp(s, "TIME") == 0) {
    out.type = CmdType::Time;
    return parseTime(trim(value), out.time);
  }
  return false;
}
