// Render aset splash/loading dari SVG Figma (file "SeaQuest splash", komponen Ocean Background,
// Fish/Kakatua, Fish/Kupu-kupu, Bubble) ke PNG di Assets/_Project/Resources/Intro.
// Pakai: npm install @resvg/resvg-js@2, lalu
//   node Tools/make_intro_sprites.js <folder-svg-figma> Assets/_Project/Resources/Intro
const fs = require('fs');
const path = require('path');
const { Resvg } = require('@resvg/resvg-js');

const SRC = process.argv[2];
const OUT = process.argv[3];
fs.mkdirSync(OUT, { recursive: true });

const read = f => fs.readFileSync(path.join(SRC, f + '.svg'), 'utf8');
// isi <svg ...>...</svg> tanpa tag luar, dengan id clip dibuat unik
let uid = 0;
function inner(f) {
  const s = read(f);
  const body = s.replace(/^[\s\S]*?<svg[^>]*>/, '').replace(/<\/svg>\s*$/, '');
  const id = 'u' + (uid++);
  return body.replace(/clip0_[0-9_]+/g, 'clip_' + id);
}
function vb(f) {
  const m = read(f).match(/viewBox="([^"]+)"/);
  return m[1];
}
function render(name, svg, scale) {
  const r = new Resvg(svg, { fitTo: { mode: 'zoom', value: scale }, background: 'rgba(0,0,0,0)' });
  fs.writeFileSync(path.join(OUT, name + '.png'), r.render().asPng());
  console.log('ok', name);
}
const wrap = (w, h, body, defs = '') =>
  `<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}" viewBox="0 0 ${w} ${h}"><defs>${defs}</defs>${body}</svg>`;
const nest = (f, x, y, w, h) =>
  `<svg x="${x}" y="${y}" width="${w}" height="${h}" viewBox="${vb(f)}" preserveAspectRatio="none" overflow="visible">${inner(f)}</svg>`;

// 1. gradasi laut (dibentang penuh layar)
render('intro_gradasi', wrap(8, 400,
  `<rect width="8" height="400" fill="url(#g)"/>`,
  `<linearGradient id="g" x1="0" y1="0" x2="0" y2="1">
     <stop offset="0" stop-color="#1FB6D9"/><stop offset="0.35" stop-color="#0E6E9E"/>
     <stop offset="0.75" stop-color="#0A3A66"/><stop offset="1" stop-color="#071F3D"/></linearGradient>`), 2);

// 2. sinar cahaya
render('intro_sinar', wrap(360, 520, `<g mask="url(#fade)">${nest('sinar', 0, 0, 360, 520)}</g>`,
  `<linearGradient id="fg" x1="0" y1="0" x2="0" y2="1"><stop offset="0.6" stop-color="#fff"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></linearGradient>
   <mask id="fade"><rect width="360" height="520" fill="url(#fg)"/></mask>`), 2);

// 3. dasar laut (360 x 230) dari inset persen Figma
const W = 360, H = 230;
function box(t, r, b, l, it = 0, ir = 0, ib = 0, il = 0) {
  const x = l / 100 * W, y = t / 100 * H, w = W - x - r / 100 * W, h = H - y - b / 100 * H;
  return [x + il / 100 * w, y + it / 100 * h, w * (1 - (il + ir) / 100), h * (1 - (it + ib) / 100)];
}
const parts = [
  ['v0', box(34.43, 0, 0, 0)],
  ['v1', box(32.17, 86.11, 34.78, 2.78, -4.61, -8.75, -4.61, -8.75)],
  ['v2', box(36.52, 5.56, 39.13, 85, -6.25, -10.3, -6.25, -10.3)],
  ['v3', box(24.35, 77.39, 34.78, 21.03, -3.19, -52.85, -3.19, -52.9)],
  ['v4', box(31.3, 72.54, 34.78, 25.56, -3.21, -36.47, -3.21, -36.48)],
  ['v5', box(28.7, 24.14, 34.78, 74.3, -3.57, -53.29, -3.57, -53.3)],
  ['v6', box(54.78, 0, 0, 0)],
  ['v7', box(60.87, 40, 30.43, 45.56)],
  ['v8', box(69.57, 57.78, 26.09, 35.56)],
];
render('intro_dasar', wrap(W, H, parts.map(([f, b]) => nest(f, ...b)).join('')), 3);

// 4. ikan, gelembung, kilau kaca, lampu
render('ikan_kakatua', wrap(120, 70, nest('ikan_kakatua', 0, 0, 120, 70)), 3);
render('ikan_kupu', wrap(120, 70, nest('ikan_kupu', 0, 0, 120, 70)), 3);
render('intro_gelembung', wrap(24, 24, nest('gelembung', 0, 0, 24, 24)), 3);
render('intro_kilau', wrap(70, 34, nest('glare', 0, 0, 70, 34)), 3);
render('intro_lampu', wrap(18, 18, nest('lampu', 0, 0, 18, 18)), 4);

// 5. jendela kapal (porthole): bayangan + gradasi + pemandangan, lalu bingkai terpisah
const P = 210, M = 30; // margin untuk bayangan
render('porthole_isi', wrap(P + M * 2, P + M * 2,
  `<g transform="translate(${M},${M})">
     <circle cx="105" cy="113" r="105" fill="#041428" fill-opacity="0.5" filter="url(#blur)"/>
     <clipPath id="c"><circle cx="105" cy="105" r="97"/></clipPath>
     <g clip-path="url(#c)">
       <rect width="210" height="210" fill="url(#pg)"/>
       ${nest('porthole', 0, 0, 210, 210)}
     </g></g>`,
  `<filter id="blur" x="-20%" y="-20%" width="140%" height="140%"><feGaussianBlur stdDeviation="9"/></filter>
   <linearGradient id="pg" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#3FD0F0"/><stop offset="1" stop-color="#0B4A7A"/></linearGradient>`), 3);
render('porthole_bingkai', wrap(P, P, `<circle cx="105" cy="105" r="101" fill="none" stroke="#FFC531" stroke-width="8"/>`), 3);
render('porthole_masker', wrap(194, 194, `<circle cx="97" cy="97" r="97" fill="#fff"/>`), 3);

// 6. bentuk 9-slice (di Unity: Image.Type.Sliced)
function rounded(name, w, h, r, fill, fillOp, stroke, strokeOp, sw, scale, extra = '') {
  const s = sw / 2;
  render(name, wrap(w, h,
    `<rect x="${s}" y="${s}" width="${w - sw}" height="${h - sw}" rx="${r - s}" fill="${fill}" fill-opacity="${fillOp}"
      ${sw ? `stroke="${stroke}" stroke-opacity="${strokeOp}" stroke-width="${sw}"` : ''}/>${extra}`), scale);
}
rounded('kartu_tips', 64, 64, 20, '#0A2540', 0.55, '#FFFFFF', 0.25, 1.5, 3);
rounded('bar_latar', 40, 24, 12, '#041428', 0.7, '#FFFFFF', 0.85, 2, 3);
rounded('bar_isi', 30, 18, 9, '#FFFFFF', 1, '', 0, 0, 3);
rounded('bar_kilau', 10, 4, 2, '#FFFFFF', 0.45, '', 0, 0, 3);
rounded('tombol_mulai', 64, 49, 24.5, '#0A2540', 0.45, '#FFFFFF', 0.7, 2, 3);
// lencana AR: gradasi merah muda, bingkai biru tua, bayangan bawah
render('lencana_ar', wrap(40, 30,
  `<rect x="0.8" y="2.4" width="38.4" height="26.8" rx="12" fill="#0A2540" fill-opacity="0.5"/>
   <rect x="0.8" y="0.8" width="38.4" height="26.8" rx="12" fill="url(#ag)" stroke="#0A2540" stroke-width="1.65"/>`,
  `<linearGradient id="ag" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#FF7A7F"/><stop offset="1" stop-color="#E63E5C"/></linearGradient>`), 3);
// ikon play di tombol mulai
render('ikon_play', wrap(14, 16, `<path d="M1 1.5L13 8L1 14.5Z" fill="#FFD54A" stroke="#FFD54A" stroke-width="1.5" stroke-linejoin="round"/>`), 4);
