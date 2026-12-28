// Fonts: stb_truetype draws glyphs as distance fields, HarfBuzz joins and places letters.
#include "hb.h"
#include "hb-ot.h"
#define STB_TRUETYPE_IMPLEMENTATION
#include "stb_truetype.h"
#include <vector>
#include <string.h>
#define API extern "C" __attribute__((visibility("default")))
struct Face { std::vector<unsigned char> data; stbtt_fontinfo info; hb_face_t* face; hb_font_t* font; hb_buffer_t* buf; int upem; };
struct Glyph { int id, cluster, xadv, yadv, xoff, yoff; }; static std::vector<Glyph> out; static unsigned char* last;
API void* t_open(const unsigned char* p, int n, int index) { Face* f = new Face; f->data.assign(p, p + n); int at = stbtt_GetFontOffsetForIndex(f->data.data(), index); if (at < 0 || !stbtt_InitFont(&f->info, f->data.data(), at)) { delete f; return 0; } hb_blob_t* b = hb_blob_create((const char*)f->data.data(), n, HB_MEMORY_MODE_READONLY, 0, 0); f->face = hb_face_create(b, index); hb_blob_destroy(b); f->upem = hb_face_get_upem(f->face); if (f->upem <= 0) f->upem = 1000; f->font = hb_font_create(f->face); hb_font_set_scale(f->font, f->upem, f->upem); hb_ot_font_set_funcs(f->font); f->buf = hb_buffer_create(); return f; }
API void t_close(Face* f) { if (!f) return; hb_buffer_destroy(f->buf); hb_font_destroy(f->font); hb_face_destroy(f->face); delete f; }
API void t_metrics(Face* f, int* asc, int* desc, int* gap, int* upem) { if (!stbtt_GetFontVMetricsOS2(&f->info, asc, desc, gap)) stbtt_GetFontVMetrics(&f->info, asc, desc, gap); int a, d, g; stbtt_GetFontVMetrics(&f->info, &a, &d, &g); if (a - d > *asc - *desc) { *asc = a; *desc = d; *gap = g; } *upem = f->upem; }
API int t_has(Face* f, int cp) { return stbtt_FindGlyphIndex(&f->info, cp); }
// Letters start..start+len of a UTF-16 text; the rest is only looked at to join letters correctly.
API int t_shape(Face* f, const uint16_t* s, int total, int start, int len, int rtl, int liga, Glyph** o) { out.clear(); hb_buffer_clear_contents(f->buf); hb_buffer_add_utf16(f->buf, s, total, start, len); hb_buffer_set_direction(f->buf, rtl ? HB_DIRECTION_RTL : HB_DIRECTION_LTR); hb_buffer_guess_segment_properties(f->buf); /* liga: 1 joins letters, 2 leaves out the kerning */ hb_feature_t ft[3]; unsigned nf = 0; if (!(liga & 1)) { ft[nf++] = {HB_TAG('l','i','g','a'), 0, 0, (unsigned)-1}; ft[nf++] = {HB_TAG('c','l','i','g'), 0, 0, (unsigned)-1}; } if (liga & 2) ft[nf++] = {HB_TAG('k','e','r','n'), 0, 0, (unsigned)-1}; hb_shape(f->font, f->buf, ft, nf); unsigned n; hb_glyph_info_t* gi = hb_buffer_get_glyph_infos(f->buf, &n); hb_glyph_position_t* gp = hb_buffer_get_glyph_positions(f->buf, &n); for (unsigned i = 0; i < n; i++) out.push_back({(int)gi[i].codepoint, (int)gi[i].cluster, gp[i].x_advance, gp[i].y_advance, gp[i].x_offset, gp[i].y_offset}); *o = out.data(); return (int)n; }
// A glyph as distances to its edge, em pixels tall: 128 on the edge, brighter inside, pad pixels around.
API unsigned char* t_glyph(Face* f, int id, float em, int pad, int* w, int* h, int* x, int* y) { if (last) { stbtt_FreeSDF(last, 0); last = 0; } *w = *h = 0; last = stbtt_GetGlyphSDF(&f->info, em / f->upem, id, pad, 128, 128.0f / pad, w, h, x, y); return last; }
