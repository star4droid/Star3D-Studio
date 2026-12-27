// Sound: miniaudio decodes files and opens the speaker; voices, buses and effects are mixed here.
#define STB_VORBIS_HEADER_ONLY
#include "audio/stb_vorbis.c"
#define MA_NO_ENGINE
#define MA_NO_NODE_GRAPH
#define MA_NO_RESOURCE_MANAGER
#define MA_NO_ENCODING
#define MINIAUDIO_IMPLEMENTATION
#include "audio/miniaudio.h"
#undef STB_VORBIS_HEADER_ONLY
#include "audio/stb_vorbis.c"
#undef L
#undef C
#undef R
#include <vector>
#include <atomic>
#include <mutex>
#include <memory>
#include <string.h>
#include <math.h>
#define API extern "C" __attribute__((visibility("default")))
static const int BLOCK = 256; static int RATE = 48000; static const float PI2 = 6.28318530718f;
static float clampf(float v, float a, float b) { return v < a ? a : v > b ? b : v; }

// ---- clips: whole in memory as 16 bit, or kept packed and unpacked while playing
struct Clip { std::vector<short> pcm; std::vector<unsigned char> packed; int ch = 1, rate = 48000; long long frames = 0; bool stream = false; std::atomic<int> refs{1}; };
static void drop(Clip* c) { if (c && --c->refs == 0) delete c; }
API Clip* a_clip(const unsigned char* data, int n, int stream, int mono, int rate) {
  ma_decoder d; ma_decoder_config k = ma_decoder_config_init(ma_format_s16, 0, 0); if (ma_decoder_init_memory(data, n, &k, &d) != MA_SUCCESS) return 0;
  ma_uint32 ch = 0, r = 0; ma_format f; if (ma_decoder_get_data_format(&d, &f, &ch, &r, 0, 0) != MA_SUCCESS || ch == 0 || r == 0) { ma_decoder_uninit(&d); return 0; }
  int want = mono ? 1 : ch > 2 ? 2 : (int)ch, wr = rate > 0 && rate < (int)r ? rate : (int)r; if (want != (int)ch || wr != (int)r) { ma_decoder_uninit(&d); k = ma_decoder_config_init(ma_format_s16, want, wr); if (ma_decoder_init_memory(data, n, &k, &d) != MA_SUCCESS) return 0; }
  Clip* c = new Clip; c->ch = want; c->rate = wr;
  if (stream) { ma_uint64 len = 0; ma_decoder_get_length_in_pcm_frames(&d, &len); if (len == 0) { short t[4096]; ma_uint64 got; do { got = 0; ma_decoder_read_pcm_frames(&d, t, 4096 / want, &got); len += got; } while (got > 0); } c->frames = (long long)len; c->stream = true; c->packed.assign(data, data + n); ma_decoder_uninit(&d); return c; }
  std::vector<short> t(8192 * want); for (;;) { ma_uint64 got = 0; ma_result e = ma_decoder_read_pcm_frames(&d, t.data(), 8192, &got); if (got) c->pcm.insert(c->pcm.end(), t.begin(), t.begin() + got * want); if (got == 0 || e != MA_SUCCESS) break; if (c->pcm.size() > 600000000u) break; }
  c->pcm.shrink_to_fit(); c->frames = c->pcm.size() / want; ma_decoder_uninit(&d); if (c->frames == 0) { delete c; return 0; } return c; }
API Clip* a_clip_new(int frames, int ch, int rate) { Clip* c = new Clip; c->ch = ch < 1 ? 1 : ch > 2 ? 2 : ch; c->rate = rate < 1000 ? 1000 : rate; c->frames = frames < 1 ? 1 : frames; c->pcm.assign((size_t)c->frames * c->ch, 0); return c; }
API void a_clip_info(Clip* c, int* ch, int* rate, long long* frames, long long* bytes) { *ch = c->ch; *rate = c->rate; *frames = c->frames; *bytes = (long long)(c->pcm.size() * 2 + c->packed.size()); }
API void a_clip_free(Clip* c) { drop(c); }
API int a_clip_get(Clip* c, float* o, int from, int n) { if (c->stream) { ma_decoder d; ma_decoder_config k = ma_decoder_config_init(ma_format_f32, c->ch, c->rate); if (ma_decoder_init_memory(c->packed.data(), c->packed.size(), &k, &d) != MA_SUCCESS) return 0; ma_decoder_seek_to_pcm_frame(&d, from); ma_uint64 got = 0; ma_decoder_read_pcm_frames(&d, o, n, &got); ma_decoder_uninit(&d); return (int)got; } int g = 0; for (; g < n; g++) { long long f = (from + (long long)g) % c->frames; for (int k = 0; k < c->ch; k++) o[g * c->ch + k] = c->pcm[f * c->ch + k] / 32768.f; } return g; }
API int a_clip_set(Clip* c, const float* s, int from, int n) { if (c->stream) return 0; for (int g = 0; g < n; g++) { long long f = (from + (long long)g) % c->frames; for (int k = 0; k < c->ch; k++) c->pcm[f * c->ch + k] = (short)lrintf(clampf(s[g * c->ch + k], -1, 1) * 32767.f); } return n; }

// ---- effects
struct Biquad { float b0 = 1, b1 = 0, b2 = 0, a1 = 0, a2 = 0, z[2][2] = {}; void low(float f, float q) { set(0, f, q, 0); } void high(float f, float q) { set(1, f, q, 0); }
  void set(int kind, float f, float q, float db) { f = clampf(f, 10, RATE * .49f); if (q < .05f) q = .05f; float w = PI2 * f / RATE, cs = cosf(w), sn = sinf(w), al = sn / (2 * q), a0; if (kind == 0) { b1 = 1 - cs; b0 = b2 = b1 / 2; a0 = 1 + al; a1 = -2 * cs; a2 = 1 - al; } else if (kind == 1) { b1 = -(1 + cs); b0 = b2 = (1 + cs) / 2; a0 = 1 + al; a1 = -2 * cs; a2 = 1 - al; } else { float A = powf(10, db / 40); b0 = 1 + al * A; b1 = -2 * cs; b2 = 1 - al * A; a0 = 1 + al / A; a1 = -2 * cs; a2 = 1 - al / A; } b0 /= a0; b1 /= a0; b2 /= a0; a1 /= a0; a2 /= a0; }
  inline float run(float x, int c) { float y = b0 * x + z[c][0]; z[c][0] = b1 * x - a1 * y + z[c][1]; z[c][1] = b2 * x - a2 * y; if (fabsf(z[c][0]) < 1e-20f) z[c][0] = 0; if (fabsf(z[c][1]) < 1e-20f) z[c][1] = 0; return y; } };
struct Comb { std::vector<float> b; int i = 0; float s = 0; void size(int n) { b.assign(n, 0); i = 0; s = 0; } inline float run(float x, float fb, float damp) { float y = b[i]; s = y * (1 - damp) + s * damp + 1e-20f; b[i] = x + s * fb; if (++i >= (int)b.size()) i = 0; return y; } };
struct Pass { std::vector<float> b; int i = 0; void size(int n) { b.assign(n, 0); i = 0; } inline float run(float x) { float o = b[i], y = o - x; b[i] = x + o * .5f + 1e-20f; if (++i >= (int)b.size()) i = 0; return y; } };
enum Kind { Lowpass = 1, Highpass, Echo, Reverb, Distortion, Chorus, Compressor, Eq, Flange, Duck, Pitch, Normalize };
struct Effect { int kind = 0; bool on = true; float p[8] = {}, had[8] = {}; bool fresh = true; Biquad q; std::vector<float> line; int at = 0; Comb comb[2][8]; Pass pass[2][4]; float env = 0, phase = 0; };
struct Bus { int id = 0, parent = 0; float vol = 1, now = 1; bool mute = false, solo = false; std::vector<std::unique_ptr<Effect>> fx; std::vector<float> buf = std::vector<float>(BLOCK * 2); float peak = 0, rms = 0; int depth = 0; bool live = true; };
static std::vector<std::unique_ptr<Bus>> buses; static std::vector<int> order; static bool resort = true; static std::mutex mx;
static Bus* bus(int id) { return id >= 0 && id < (int)buses.size() && buses[id] ? buses[id].get() : nullptr; }
static void change(Effect& e) { bool same = !e.fresh && memcmp(e.p, e.had, sizeof e.p) == 0; if (same) return; memcpy(e.had, e.p, sizeof e.p); switch (e.kind) {
  case Lowpass: e.q.low(e.p[0], e.p[1]); break; case Highpass: e.q.high(e.p[0], e.p[1]); break; case Eq: e.q.set(2, e.p[0], e.p[1], e.p[2]); break;
  case Echo: { int n = (int)clampf(e.p[0] * .001f * RATE, 1, RATE * 5.f); if ((int)e.line.size() != n * 2) { e.line.assign(n * 2, 0); e.at = 0; } break; }
  case Chorus: case Flange: if (e.line.empty()) { e.line.assign(RATE / 5 * 2, 0); e.at = 0; } break; case Pitch: if (e.line.empty()) { e.line.assign(RATE / 5 * 2, 0); e.at = 0; e.phase = 0; } break;
  case Reverb: if (e.fresh) { static const int c[8] = {1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617}, a[4] = {556, 441, 341, 225}; for (int s = 0; s < 2; s++) { for (int i = 0; i < 8; i++) e.comb[s][i].size((int)((c[i] + s * 23) * (RATE / 44100.f))); for (int i = 0; i < 4; i++) e.pass[s][i].size((int)((a[i] + s * 23) * (RATE / 44100.f))); } e.line.assign(RATE / 2 * 2, 0); e.at = 0; } break; } e.fresh = false; }
static void run(Effect& e, float* b, int n) { if (!e.on) return; change(e); const float* p = e.p; switch (e.kind) {
  case Lowpass: case Highpass: case Eq: for (int i = 0; i < n; i++) { b[i * 2] = e.q.run(b[i * 2], 0); b[i * 2 + 1] = e.q.run(b[i * 2 + 1], 1); } break;
  // delay ms, decay, dry, wet
  case Echo: { int m = e.line.size(); for (int i = 0; i < n * 2; i++) { float d = e.line[e.at]; e.line[e.at] = b[i] + d * clampf(p[1], 0, .98f) + 1e-20f; if (++e.at >= m) e.at = 0; b[i] = b[i] * p[2] + d * p[3]; } break; }
  // decay seconds, damping 0..1, dry, wet, delay ms
  case Reverb: { int m = e.line.size() / 2, pd = (int)clampf(p[4] * .001f * RATE, 0, m - 1); float fb = powf(.001f, .0316f / clampf(p[0], .1f, 20)), dm = clampf(p[1], 0, .95f); for (int i = 0; i < n; i++) { float l = b[i * 2], r = b[i * 2 + 1]; e.line[e.at * 2] = (l + r) * .012f; int k = e.at - pd; if (k < 0) k += m; float x = e.line[k * 2]; if (++e.at >= m) e.at = 0; float ol = 0, od = 0; for (int c = 0; c < 8; c++) { ol += e.comb[0][c].run(x, fb, dm); od += e.comb[1][c].run(x, fb, dm); } for (int c = 0; c < 4; c++) { ol = e.pass[0][c].run(ol); od = e.pass[1][c].run(od); } b[i * 2] = l * p[2] + ol * p[3]; b[i * 2 + 1] = r * p[2] + od * p[3]; } break; }
  case Distortion: { float d = clampf(p[0], 0, .999f), k = 2 * d / (1 - d); for (int i = 0; i < n * 2; i++) b[i] = (1 + k) * b[i] / (1 + k * fabsf(b[i])); break; }
  // dry, wet, delay ms, rate Hz, depth 0..1, feedback
  case Chorus: case Flange: { int m = e.line.size() / 2; for (int i = 0; i < n; i++) { e.phase += p[3] / RATE; if (e.phase >= 1) e.phase -= 1; for (int c = 0; c < 2; c++) { float w = sinf(PI2 * (e.phase + c * .25f)) * .5f + .5f, d = clampf((p[2] + w * p[4] * (e.kind == Chorus ? 20 : 8)) * .001f * RATE, 1, m - 2.f), at = e.at - d; if (at < 0) at += m; int a0 = (int)at, a1 = (a0 + 1) % m; a0 %= m; float f = at - (int)at, y = e.line[a0 * 2 + c] * (1 - f) + e.line[a1 * 2 + c] * f, x = b[i * 2 + c]; e.line[e.at * 2 + c] = x + y * clampf(p[5], 0, .95f) + 1e-20f; b[i * 2 + c] = x * p[0] + y * p[1]; } if (++e.at >= m) e.at = 0; } break; }
  // threshold dB, attack ms, release ms, make up dB, ratio
  case Compressor: { float th = powf(10, p[0] / 20), at = expf(-1000 / (RATE * clampf(p[1], .1f, 1000))), rl = expf(-1000 / (RATE * clampf(p[2], 1, 5000))), mk = powf(10, p[3] / 20), ra = p[4] < 1 ? 4 : p[4]; for (int i = 0; i < n; i++) { float x = fmaxf(fabsf(b[i * 2]), fabsf(b[i * 2 + 1])); e.env = x > e.env ? at * e.env + (1 - at) * x : rl * e.env + (1 - rl) * x; float g = e.env > th ? powf(e.env / th, 1 / ra - 1) : 1; b[i * 2] *= g * mk; b[i * 2 + 1] *= g * mk; } break; }
  // bus listened to, threshold dB, ratio, attack ms, release ms
  case Duck: { Bus* s = bus((int)p[0]); float lv = s ? s->rms : 0, th = powf(10, p[1] / 20), at = expf(-1000.f * n / (RATE * clampf(p[3], .1f, 5000))), rl = expf(-1000.f * n / (RATE * clampf(p[4], 1, 10000))); float want = lv > th ? powf(lv / th, 1 / clampf(p[2], 1, 100) - 1) : 1, had = 1 - e.env; float g = want < had ? at * had + (1 - at) * want : rl * had + (1 - rl) * want; for (int i = 0; i < n; i++) { float k = had + (g - had) * i / n; b[i * 2] *= k; b[i * 2 + 1] *= k; } e.env = 1 - g; break; }
  // two heads reading a short loop at another speed
  case Pitch: { int m = e.line.size() / 2; float win = RATE * .05f, st = 1 - clampf(p[0], .25f, 4); for (int i = 0; i < n; i++) { e.line[e.at * 2] = b[i * 2]; e.line[e.at * 2 + 1] = b[i * 2 + 1]; e.phase += st / win; e.phase -= floorf(e.phase); for (int c = 0; c < 2; c++) { float y = 0; for (int h = 0; h < 2; h++) { float ph = e.phase + h * .5f; ph -= floorf(ph); float w = .5f - .5f * cosf(PI2 * ph), at = e.at - ph * win - 1; if (at < 0) at += m; int a0 = (int)at % m, a1 = (a0 + 1) % m; float f = at - floorf(at); y += w * (e.line[a0 * 2 + c] * (1 - f) + e.line[a1 * 2 + c] * f); } b[i * 2 + c] = y; } if (++e.at >= m) e.at = 0; } break; }
  // fade ms, lowest volume, most amplification
  case Normalize: { float rl = expf(-1000 / (RATE * clampf(p[0], 10, 20000))); for (int i = 0; i < n; i++) { float x = fmaxf(fabsf(b[i * 2]), fabsf(b[i * 2 + 1])); e.env = x > e.env ? x : rl * e.env + (1 - rl) * x; float g = e.env > p[1] ? fminf(1 / e.env, p[2]) : 1; b[i * 2] *= g; b[i * 2 + 1] *= g; } break; } } }

// ---- voices
struct Voice { bool used = false, playing = false, paused = false, loop = false; Clip* clip = nullptr; double pos = 0; float pitch = 1, gl = 1, gr = 1, nl = 0, nr = 0, mono = 0, low = 22000, nlow = 0, send = 0; int bus = 0; long long wait = 0; bool first = true; Biquad q; ma_decoder dec; bool open = false; std::vector<float> win; long long winAt = 0; int winN = 0; long long decAt = -1; int ended = 0; bool tap = false; float ring[4096] = {}; int ringAt = 0; };
static const int VOICES = 256; static Voice* vs; static std::atomic<long long> clockF{0}; static std::vector<float> ring(8192 * 2); static int ringAt = 0; static float masterVol = 1; static bool paused = false; static int reverbBus = -1, playingN = 0;
static void closeDec(Voice& v) { if (v.open) { ma_decoder_uninit(&v.dec); v.open = false; } v.winN = 0; v.decAt = -1; }
static bool fill(Voice& v, long long at) { Clip* c = v.clip; if (at >= v.winAt && at < v.winAt + v.winN) return true; if (!v.open) { ma_decoder_config k = ma_decoder_config_init(ma_format_f32, c->ch, c->rate); if (ma_decoder_init_memory(c->packed.data(), c->packed.size(), &k, &v.dec) != MA_SUCCESS) return false; v.open = true; v.decAt = 0; } if (v.win.empty()) v.win.resize(2048 * 2); if (v.decAt != at) { ma_decoder_seek_to_pcm_frame(&v.dec, at); v.decAt = at; } ma_uint64 got = 0; ma_decoder_read_pcm_frames(&v.dec, v.win.data(), 2048, &got); v.winAt = at; v.winN = (int)got; v.decAt = at + got; return got > 0; }
static inline void frame(Voice& v, long long f, float& l, float& r) { Clip* c = v.clip; if (v.loop) { f %= c->frames; if (f < 0) f += c->frames; } else if (f < 0 || f >= c->frames) { l = r = 0; return; } if (c->stream) { if (!fill(v, f)) { l = r = 0; return; } const float* s = &v.win[(f - v.winAt) * c->ch]; l = s[0]; r = s[c->ch - 1]; } else { const short* s = &c->pcm[f * c->ch]; l = s[0] * (1 / 32768.f); r = s[c->ch - 1] * (1 / 32768.f); } }
static void mix(Voice& v, int n) { int from = 0; if (v.wait > 0) { if (v.wait >= n) { v.wait -= n; return; } from = (int)v.wait; v.wait = 0; } Bus* b = bus(v.bus); if (!b) b = bus(0); Bus* rv = v.send > 0 ? bus(reverbBus) : nullptr; double step = v.pitch * (double)v.clip->rate / RATE; if (v.first) { v.nl = v.gl; v.nr = v.gr; v.nlow = v.low; v.first = false; } bool lp = v.low < 21000 || v.nlow < 21000; if (lp) { v.nlow += (v.low - v.nlow) * .35f; v.q.low(v.nlow, .707f); } float dl = (v.gl - v.nl) / n, dr = (v.gr - v.nr) / n; float cl = 0, cr = 0, el = 0, er = 0; long long have = -1; bool whole = step == 1.0 && v.pos == floor(v.pos);
  for (int i = from; i < n; i++) { long long k = (long long)floor(v.pos); float l, r; if (whole) frame(v, k, l, r); else { if (k != have) { if (k == have + 1 && have >= 0 && step > 0) { cl = el; cr = er; } else frame(v, k, cl, cr); frame(v, k + 1, el, er); have = k; } float t = (float)(v.pos - k); l = cl + (el - cl) * t; r = cr + (er - cr) * t; } if (v.mono > 0) { float m = (l + r) * .5f; l += (m - l) * v.mono; r += (m - r) * v.mono; } if (lp) { l = v.q.run(l, 0); r = v.q.run(r, 1); } v.nl += dl; v.nr += dr; if (v.tap) { v.ring[v.ringAt] = (l + r) * .5f; v.ringAt = (v.ringAt + 1) & 4095; } l *= v.nl; r *= v.nr; b->buf[i * 2] += l; b->buf[i * 2 + 1] += r; if (rv) { rv->buf[i * 2] += l * v.send; rv->buf[i * 2 + 1] += r * v.send; }
    v.pos += step; if (v.loop) { if (v.pos >= v.clip->frames) v.pos = fmod(v.pos, (double)v.clip->frames); else if (v.pos < 0) v.pos = v.clip->frames + fmod(v.pos, (double)v.clip->frames); } else if (v.pos >= v.clip->frames || v.pos < 0) { v.playing = false; v.pos = 0; v.ended++; break; } } v.nl = v.gl; v.nr = v.gr; }
static int depth(int i) { int d = 0; for (Bus* b = bus(i); b && b->id != 0 && d < 64; b = bus(b->parent)) d++; return d; }
static void block(float* o, int n) { if (resort) { resort = false; order.clear(); for (auto& b : buses) if (b) { b->depth = depth(b->id); order.push_back(b->id); } for (size_t i = 1; i < order.size(); i++) for (size_t j = i; j > 0 && buses[order[j]]->depth > buses[order[j - 1]]->depth; j--) std::swap(order[j], order[j - 1]); }
  for (int i : order) memset(buses[i]->buf.data(), 0, n * 8); playingN = 0; if (!paused) { for (int i = 0; i < VOICES; i++) { Voice& v = vs[i]; if (v.used && v.playing && !v.paused && v.clip) { playingN++; mix(v, n); } } clockF += n; }
  bool solo = false; for (int i : order) solo |= buses[i]->solo; for (int i : order) { Bus& b = *buses[i]; for (auto& e : b.fx) run(*e, b.buf.data(), n); bool heard = !b.mute; if (solo && i != 0) { bool s = false; for (Bus* q = &b; q && q->id != 0; q = bus(q->parent)) s |= q->solo; if (!s) for (int j : order) if (buses[j]->solo) for (Bus* q = buses[j].get(); q && q->id != 0; q = bus(q->parent)) if (q == &b) { s = true; break; } heard &= s || i == reverbBus; } float g = heard ? b.vol : 0, dg = (g - b.now) / n, pk = 0, sq = 0; if (i == 0) { g *= masterVol; dg = (g - b.now) / n; } Bus* up = i == 0 ? nullptr : bus(b.parent); if (!up) up = bus(0); for (int k = 0; k < n; k++) { b.now += dg; float l = b.buf[k * 2] * b.now, r = b.buf[k * 2 + 1] * b.now; pk = fmaxf(pk, fmaxf(fabsf(l), fabsf(r))); sq += l * l + r * r; if (i == 0) { o[k * 2] = l; o[k * 2 + 1] = r; } else { up->buf[k * 2] += l; up->buf[k * 2 + 1] += r; } } b.now = g; b.peak = fmaxf(pk, b.peak * .97f); b.rms = b.rms * .9f + sqrtf(sq / (n * 2)) * .1f; }
  for (int k = 0; k < n; k++) { for (int c = 0; c < 2; c++) { float x = o[k * 2 + c]; if (!(x == x) || fabsf(x) > 1e6f) x = 0; if (fabsf(x) > .9f) { float a = fabsf(x) - .9f; x = (x < 0 ? -1 : 1) * (.9f + .1f * a / (a + .1f)); } o[k * 2 + c] = x; ring[ringAt * 2 + c] = x; } ringAt = (ringAt + 1) & 8191; } }
API void a_render(float* o, int n) { std::lock_guard<std::mutex> g(mx); while (n > 0) { int k = n < BLOCK ? n : BLOCK; block(o, k); o += k * 2; n -= k; } }
static void callback(ma_device*, void* o, const void*, ma_uint32 n) { a_render((float*)o, n); }

// ---- device
static ma_device dev; static bool haveDev = false; static void ready() { if (vs) return; vs = new Voice[VOICES]; std::unique_ptr<Bus> m(new Bus); buses.push_back(std::move(m)); }
API int a_open(int silent) { std::lock_guard<std::mutex>* none = 0; (void)none; ready(); if (haveDev || silent) return RATE; ma_device_config k = ma_device_config_init(ma_device_type_playback); k.playback.format = ma_format_f32; k.playback.channels = 2; k.sampleRate = 0; k.dataCallback = callback; k.performanceProfile = ma_performance_profile_low_latency; k.periodSizeInMilliseconds = 10; k.periods = 3; k.aaudio.usage = ma_aaudio_usage_game; k.aaudio.contentType = ma_aaudio_content_type_music; if (ma_device_init(0, &k, &dev) != MA_SUCCESS) return 0; RATE = dev.sampleRate; haveDev = true; if (ma_device_start(&dev) != MA_SUCCESS) { ma_device_uninit(&dev); haveDev = false; return 0; } return RATE; }
API void a_run(int on) { if (haveDev) { if (on) ma_device_start(&dev); else ma_device_stop(&dev); } }
API void a_close() { if (haveDev) { ma_device_uninit(&dev); haveDev = false; } }
API const char* a_backend() { return haveDev ? ma_get_backend_name(dev.pContext->backend) : ""; } API int a_rate() { return RATE; }
API double a_clock() { return clockF / (double)RATE; } API void a_global(float vol, int pause) { std::lock_guard<std::mutex> g(mx); masterVol = vol; paused = pause; } API int a_count() { return playingN; }
API void a_output(float* o, int n, int ch) { std::lock_guard<std::mutex> g(mx); for (int i = 0; i < n; i++) o[i] = ring[((ringAt - n + i) & 8191) * 2 + (ch & 1)]; }

// ---- control from C#
API int a_voice() { ready(); std::lock_guard<std::mutex> g(mx); for (int i = 0; i < VOICES; i++) if (!vs[i].used) { Voice& v = vs[i]; v.used = true; v.playing = v.paused = v.loop = false; v.pos = 0; v.pitch = 1; v.first = true; v.wait = 0; v.ended = 0; v.tap = false; v.send = 0; v.bus = 0; return i; } return -1; }
API void a_voice_free(int i) { if (i < 0) return; std::lock_guard<std::mutex> g(mx); Voice& v = vs[i]; v.playing = false; closeDec(v); drop(v.clip); v.clip = nullptr; v.used = false; }
API void a_voice_clip(int i, Clip* c) { std::lock_guard<std::mutex> g(mx); Voice& v = vs[i]; if (v.clip == c) return; closeDec(v); if (c) c->refs++; drop(v.clip); v.clip = c; v.pos = 0; if (!c) v.playing = false; }
API void a_voice_set(int i, float gl, float gr, float mono, float pitch, float low, float send, int b, int loop) { std::lock_guard<std::mutex> g(mx); Voice& v = vs[i]; v.gl = gl; v.gr = gr; v.mono = mono; v.pitch = clampf(pitch, -8, 8); v.low = low; v.send = send; v.bus = b; v.loop = loop; }
API void a_voice_play(int i, double pos, double delay) { std::lock_guard<std::mutex> g(mx); Voice& v = vs[i]; if (!v.clip) return; v.pos = pos >= 0 && pos < v.clip->frames ? pos : 0; if (v.pitch < 0 && pos <= 0) v.pos = v.clip->frames - 1; v.wait = (long long)(delay * RATE); v.playing = true; v.paused = false; v.first = true; memset(v.q.z, 0, sizeof v.q.z); }
API void a_voice_state(int i, int cmd) { std::lock_guard<std::mutex> g(mx); Voice& v = vs[i]; if (cmd == 0) { v.playing = false; v.pos = 0; } else if (cmd == 1) v.paused = true; else v.paused = false; }
API int a_voice_get(int i, double* pos) { std::lock_guard<std::mutex> g(mx); Voice& v = vs[i]; *pos = v.pos; return (v.playing ? 1 : 0) | (v.paused ? 2 : 0) | (v.wait > 0 ? 4 : 0); }
API void a_voice_seek(int i, double pos) { std::lock_guard<std::mutex> g(mx); Voice& v = vs[i]; if (v.clip) v.pos = clampf((float)0, 0, 0) + (pos < 0 ? 0 : pos >= v.clip->frames ? v.clip->frames - 1 : pos); }
API void a_voice_output(int i, float* o, int n) { std::lock_guard<std::mutex> g(mx); Voice& v = vs[i]; v.tap = true; for (int k = 0; k < n; k++) o[k] = v.ring[(v.ringAt - n + k) & 4095]; }
API int a_bus(int parent) { ready(); std::lock_guard<std::mutex> g(mx); size_t i = 1; while (i < buses.size() && buses[i]) i++; if (i == buses.size()) buses.emplace_back(); buses[i].reset(new Bus); buses[i]->id = (int)i; buses[i]->parent = parent; resort = true; return (int)i; }
API void a_bus_free(int i) { if (i <= 0) return; std::lock_guard<std::mutex> g(mx); if (!bus(i)) return; int up = buses[i]->parent; for (auto& b : buses) if (b && b->parent == i) b->parent = up; for (int k = 0; k < VOICES; k++) if (vs[k].bus == i) vs[k].bus = up; if (reverbBus == i) reverbBus = -1; buses[i].reset(); resort = true; }
API void a_bus_set(int i, int parent, float vol, int mute, int solo) { std::lock_guard<std::mutex> g(mx); Bus* b = bus(i); if (!b) return; if (b->parent != parent) { b->parent = parent; resort = true; } b->vol = vol; b->mute = mute; b->solo = solo; }
API void a_bus_fx(int i, int slot, int kind, int on, const float* p) { std::lock_guard<std::mutex> g(mx); Bus* b = bus(i); if (!b) return; while ((int)b->fx.size() <= slot) b->fx.emplace_back(new Effect); if (b->fx[slot]->kind != kind) { b->fx[slot].reset(new Effect); b->fx[slot]->kind = kind; } Effect& e = *b->fx[slot]; e.on = on; memcpy(e.p, p, sizeof e.p); }
API void a_bus_fxs(int i, int n) { std::lock_guard<std::mutex> g(mx); Bus* b = bus(i); if (b && (int)b->fx.size() > n) b->fx.resize(n); }
API void a_bus_level(int i, float* peak, float* rms) { std::lock_guard<std::mutex> g(mx); Bus* b = bus(i); *peak = b ? b->peak : 0; *rms = b ? b->rms : 0; } API void a_reverb(int i) { std::lock_guard<std::mutex> g(mx); reverbBus = i; }

// ---- microphone
static ma_device mic; static bool haveMic = false; static std::vector<short> rec; static std::atomic<long long> recAt{0}; static bool recLoop = false; static void heard(ma_device*, void*, const void* in, ma_uint32 n) { const short* s = (const short*)in; long long at = recAt; for (ma_uint32 i = 0; i < n; i++) { if (at >= (long long)rec.size()) { if (!recLoop) break; } rec[at % rec.size()] = s[i]; at++; } recAt = at; }
API int a_mic(int rate, int frames, int loop) { if (haveMic) { ma_device_uninit(&mic); haveMic = false; } rec.assign(frames, 0); recAt = 0; recLoop = loop; ma_device_config k = ma_device_config_init(ma_device_type_capture); k.capture.format = ma_format_s16; k.capture.channels = 1; k.sampleRate = rate; k.dataCallback = heard; if (ma_device_init(0, &k, &mic) != MA_SUCCESS) return 0; if (ma_device_start(&mic) != MA_SUCCESS) { ma_device_uninit(&mic); return 0; } haveMic = true; return 1; }
API void a_mic_stop() { if (haveMic) { ma_device_uninit(&mic); haveMic = false; } } API int a_mic_read(short* o) { memcpy(o, rec.data(), rec.size() * 2); long long a = recAt; return rec.empty() ? 0 : (int)(recLoop ? a % rec.size() : a < (long long)rec.size() ? a : rec.size()); } API int a_mic_on() { return haveMic && (recLoop || recAt < (long long)rec.size()); }
