// Pictures packed for the graphics chip (ASTC), with ARM's astc-encoder.
#include "astc/astcenc.h"
#include <thread>
#include <vector>
#include <mutex>
#include <string.h>
#define API extern "C" __attribute__((visibility("default")))
namespace {
struct Ctx { int bx, by, flags, threads; float q; bool unpack; astcenc_context* c; bool busy; };
std::mutex gate; std::vector<Ctx*> all;
// Making a context takes longer than packing a small picture, so they are kept. Every one is used by one picture at a time.
Ctx* Take(int bx, int by, float q, int flags, int threads, bool unpack) {
  { std::lock_guard<std::mutex> l(gate); for (auto x : all) if (!x->busy && x->bx == bx && x->by == by && x->q == q && x->flags == flags && x->threads == threads && x->unpack == unpack) { x->busy = true; return x; } }
  astcenc_config cfg; unsigned f = 0; if (unpack) f |= ASTCENC_FLG_DECOMPRESS_ONLY; else { if (flags & 2) f |= ASTCENC_FLG_USE_ALPHA_WEIGHT; f |= ASTCENC_FLG_SELF_DECOMPRESS_ONLY; }
  if (astcenc_config_init(flags & 1 ? ASTCENC_PRF_LDR_SRGB : ASTCENC_PRF_LDR, bx, by, 1, q, f, &cfg) != ASTCENC_SUCCESS) return nullptr;
  auto x = new Ctx{bx, by, flags, threads, q, unpack, nullptr, true}; if (astcenc_context_alloc(&cfg, threads, &x->c) != ASTCENC_SUCCESS) { delete x; return nullptr; }
  std::lock_guard<std::mutex> l(gate); all.push_back(x); return x; }
void Give(Ctx* x) { std::lock_guard<std::mutex> l(gate); x->busy = false; }
template <class F> void Each(int n, F f) { std::vector<std::thread> t; for (int i = 1; i < n; i++) t.emplace_back([=] { f(i); }); f(0); for (auto& x : t) x.join(); }
}
// flags: 1 the colours are for the eye, 2 see-through dots count less. Returns the number of bytes, or 0.
API int s3_astc_pack(const uint8_t* rgba, int w, int h, int bx, int by, float quality, int flags, int threads, uint8_t* out, int room) {
  int n = ((w + bx - 1) / bx) * ((h + by - 1) / by) * 16; if (n > room) return 0; if (threads < 1) threads = 1;
  Ctx* x = Take(bx, by, quality, flags, threads, false); if (!x) return 0;
  void* data = (void*)rgba; astcenc_image im{(unsigned)w, (unsigned)h, 1, ASTCENC_TYPE_U8, &data}; astcenc_swizzle sw{ASTCENC_SWZ_R, ASTCENC_SWZ_G, ASTCENC_SWZ_B, ASTCENC_SWZ_A}; std::vector<int> bad(threads); int* b = bad.data();
  Each(threads, [&, b](int i) { b[i] = astcenc_compress_image(x->c, &im, &sw, out, n, i) != ASTCENC_SUCCESS; }); astcenc_compress_reset(x->c); Give(x); for (int e : bad) if (e) return 0; return n; }
API int s3_astc_unpack(const uint8_t* d, int len, int w, int h, int bx, int by, int flags, int threads, uint8_t* rgba) {
  if (threads < 1) threads = 1; Ctx* x = Take(bx, by, 0, flags & 1, threads, true); if (!x) return 0; void* data = rgba; astcenc_image im{(unsigned)w, (unsigned)h, 1, ASTCENC_TYPE_U8, &data}; astcenc_swizzle sw{ASTCENC_SWZ_R, ASTCENC_SWZ_G, ASTCENC_SWZ_B, ASTCENC_SWZ_A}; std::vector<int> bad(threads); int* b = bad.data();
  Each(threads, [&, b](int i) { b[i] = astcenc_decompress_image(x->c, d, len, &im, &sw, i) != ASTCENC_SUCCESS; }); astcenc_decompress_reset(x->c); Give(x); for (int e : bad) if (e) return 0; return 1; }
