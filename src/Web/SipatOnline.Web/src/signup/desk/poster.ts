import jakartaSans from '@fontsource-variable/plus-jakarta-sans/files/plus-jakarta-sans-latin-wght-normal.woff2?url';
import { saveFile } from '@/lib/saveFile';
import { colors, faded } from '@/ui/colors';
import { cardColors, ringColor, steelShade } from '@/signup/badge/cardColors';
import { qrMatrix, qrPath } from './qr';
import { guillocheForPrint, plateForPrint } from '@/signup/badge/textures';

const escape = (text: string) => text.replace(/[&<>"']/g, letter => `&#${letter.charCodeAt(0)};`);

/** The QR code of an address as an SVG, with the quiet margin a phone needs around it. */
export function qrSvg(address: string, color: string = colors.forestDeep): string {
  const matrix = qrMatrix(address);
  const size = matrix.length + 8;
  return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${size} ${size}" shape-rendering="crispEdges"><rect width="${size}" height="${size}" fill="white"/><path d="${qrPath(matrix)}" fill="${color}" transform="translate(4 4)"/></svg>`;
}

/** The QR code as a picture, to put in a message, a slide or the company's own poster. */
export async function saveQrPicture(address: string, fileName: string): Promise<void> {
  const matrix = qrMatrix(address);
  const size = matrix.length + 8;
  const scale = Math.ceil(1200 / size);
  const canvas = document.createElement('canvas');
  canvas.width = size * scale;
  canvas.height = size * scale;
  const context = canvas.getContext('2d');
  if (!context) throw new Error('Não foi possível gerar a imagem neste navegador.');
  context.fillStyle = colors.white;
  context.fillRect(0, 0, canvas.width, canvas.height);
  context.fillStyle = colors.forestDeep;
  matrix.forEach((line, y) => line.forEach((dark, x) => { if (dark) context.fillRect((x + 4) * scale, (y + 4) * scale, scale, scale); }));
  const picture = await new Promise<Blob | null>(resolve => canvas.toBlob(resolve, 'image/png'));
  if (!picture) throw new Error('Não foi possível gerar a imagem neste navegador.');
  saveFile(picture, fileName);
}

/** An A4 page for the wall: the code to point the phone at, and what to do for who has never used one. */
export function posterPage({ company, logo, color, name, address, shownAddress, shownKey, picture }: {
  company: string; logo: string | null; color: string | null; name: string; address: string; shownAddress: string; shownKey: string; picture: boolean;
}): string {
  const { solid, light, deep, soft } = cardColors(color);
  const steps = ['Aponte a câmera do celular para o código', picture ? 'Preencha os seus dados e tire a sua foto' : 'Preencha os seus dados', 'Crie a sua senha e pronto'];
  return `<!doctype html><html lang="pt-BR"><head><meta charset="utf-8"><title>Cadastro · ${escape(company)}</title>
<style>
@font-face { font-family: 'Plus Jakarta Sans'; font-weight: 200 800; font-display: block; src: url('${new URL(jakartaSans, window.location.href).href}') format('woff2'); }
@page { size: A4 portrait; margin: 0; }
* { box-sizing: border-box; margin: 0; print-color-adjust: exact; -webkit-print-color-adjust: exact; }
body { width: 210mm; height: 297mm; overflow: hidden; font-family: 'Plus Jakarta Sans', Arial, sans-serif; color: ${colors.ink}; background: ${colors.forest}; }
main { position: relative; isolation: isolate; display: flex; flex-direction: column; align-items: center; width: 210mm; height: 296.5mm; padding: 0 18mm 12mm; text-align: center; }
/* the floor and the fine lines of the signup's page, drawn and not photographed: they print sharp at any size */
main::before { content: ''; position: absolute; inset: 0; z-index: -1; opacity: 0.06; background: ${plateForPrint()} 0 0 / 14mm 14mm; }
.strap { position: relative; z-index: 2; flex: none; width: 9mm; height: 18mm; background: linear-gradient(90deg, ${faded(colors.white, 32)}, transparent 40%, ${faded(colors.copper552, 20)}), ${colors.signal}; }
.strap::before, .strap::after { content: ''; position: absolute; top: 0; bottom: 0; width: 0; border-left: 0.3mm dashed ${faded(colors.copper552, 45)}; }
.strap::before { left: 1.2mm; }
.strap::after { right: 1.2mm; }
.clasp { position: relative; z-index: 2; flex: none; width: 14mm; height: 7mm; margin: -7mm 0 0; border-radius: 1.6mm; background: ${steelShade}; }
.ring { position: relative; z-index: 2; flex: none; width: 7.5mm; height: 11mm; margin-top: -1mm; border: 1.4mm solid ${ringColor}; border-top: 0; border-radius: 0 0 4mm 4mm; }
/* whatever the length of the names, it all fits: the code is what gives room, and never below what a phone reads from afar */
.card { position: relative; display: flex; flex: 0 1 auto; flex-direction: column; min-height: 0; width: 100%; margin-top: -9.5mm; overflow: hidden; border-radius: 12mm; background: white; }
.card > * { flex: none; }
.band { position: relative; isolation: isolate; display: flex; flex-direction: column; align-items: center; gap: 4mm; padding: 6mm 10mm 8mm; color: white; background: linear-gradient(160deg, ${light}, ${solid} 48%, ${deep}); }
.band::before { content: ''; position: absolute; inset: 0; z-index: -1; opacity: 0.16; background: ${guillocheForPrint()} 0 0 / 20mm 17.33mm; }
.slot { width: 30mm; height: 4.5mm; border-radius: 3mm; background: ${faded(colors.moss815, 85)}; }
.logo { display: flex; align-items: center; justify-content: center; height: 24mm; min-width: 24mm; padding: 2mm 4mm; border-radius: 5mm; background: white; }
.logo img { display: block; height: 19mm; max-width: 80mm; object-fit: contain; }
.company { display: -webkit-box; overflow: hidden; font-size: 18pt; font-weight: 700; line-height: 1.2; text-wrap: balance; -webkit-box-orient: vertical; -webkit-line-clamp: 2; }
h1 { padding: 8mm 8mm 0; font-size: 37pt; font-weight: 800; line-height: 1.08; letter-spacing: -0.02em; }
.name { margin: 2mm 8mm 0; display: -webkit-box; overflow: hidden; font-size: 15pt; font-weight: 600; line-height: 1.22; color: ${colors.inkMuted}; text-wrap: balance; -webkit-box-orient: vertical; -webkit-line-clamp: 2; }
.card > .code { position: relative; flex: 0 1 96mm; align-self: center; min-height: 60mm; margin-top: 6mm; aspect-ratio: 1; border: 1.6mm solid ${colors.signal}; border-radius: 7mm; }
.code svg { position: absolute; inset: 1.5mm; display: block; width: calc(100% - 3mm); height: calc(100% - 3mm); }
ol { display: grid; grid-template-columns: repeat(3, 1fr); gap: 5mm; padding: 7mm 9mm 0; list-style: none; }
li { font-size: 13pt; font-weight: 600; line-height: 1.28; text-wrap: balance; }
li b { display: flex; align-items: center; justify-content: center; width: 11mm; height: 11mm; margin: 0 auto 2.5mm; border-radius: 50%; font-size: 15pt; font-weight: 800; color: ${colors.forestDeep}; background: ${colors.signal}; }
.typed { margin-top: 7mm; padding: 5mm 8mm 6mm; font-size: 12pt; font-weight: 500; line-height: 1.5; color: ${colors.moss630}; background: ${soft}; }
.typed strong { font-weight: 800; color: ${colors.ink}; }
.typed .key { display: block; font-size: 20pt; letter-spacing: 0.06em; }
footer { flex: none; margin-top: auto; padding-top: 5mm; font-size: 11pt; font-weight: 600; color: ${colors.moss102}; }
</style></head><body><main>
<div class="strap"></div><div class="clasp"></div><div class="ring"></div>
<div class="card">
<div class="band"><div class="slot"></div>${logo ? `<div class="logo"><img alt="" src="${escape(logo)}"></div>` : ''}<div class="company">${escape(company)}</div></div>
<h1>Faça o seu cadastro</h1><p class="name">${escape(name)}</p>
<div class="code">${qrSvg(address)}</div>
<ol>${steps.map((step, index) => `<li><b>${index + 1}</b>${escape(step)}</li>`).join('')}</ol>
<p class="typed">Sem câmera? Abra <strong>${escape(shownAddress)}</strong> e digite a chave<strong class="key">${escape(shownKey)}</strong></p>
</div>
<footer>Uso exclusivo de quem trabalha na empresa · SIPAT Online</footer>
</main></body></html>`;
}

/** Prints a page from a frame nobody sees: no new window for the browser to block, and the portal stays as it was. */
export async function printPage(page: string): Promise<void> {
  const frame = document.createElement('iframe');
  frame.setAttribute('aria-hidden', 'true');
  frame.style.cssText = 'position:fixed;right:0;bottom:0;width:0;height:0;border:0';
  document.body.append(frame);
  const view = frame.contentWindow;
  const inside = frame.contentDocument;
  if (!view || !inside) { frame.remove(); throw new Error('Não foi possível abrir a impressão neste navegador.'); }
  inside.open();
  inside.write(page);
  inside.close();
  // the type and the logo arrive before it is sent to the printer, but a network without them does not hold it
  const ready = Promise.all([inside.fonts?.ready, ...[...inside.images].map(image => (image.complete ? null : new Promise(resolve => { image.onload = resolve; image.onerror = resolve; })))]);
  await Promise.race([ready, new Promise(resolve => window.setTimeout(resolve, 3000))]);
  view.focus();
  view.print();
  window.setTimeout(() => frame.remove(), 60_000);
}
