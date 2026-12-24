import { printPage } from '@/signup/desk/poster';
import { colors } from '@/ui/colors';
import { font } from './cardCanvas';
import { CARD_HEIGHT, CARD_WIDTH, type PromotedCompany } from './cardContent';
import { paint } from './paintCard';

const failed = 'Não foi possível gerar o cartaz neste navegador.';

/** The type of the poster, waited for a moment: without it (offline) the card is drawn in the type the device has. */
async function typeReady(): Promise<void> {
  const fonts = document.fonts as FontFaceSet | undefined;
  if (!fonts?.load) return;
  const loading = Promise.all([500, 600, 700, 800].map(weight => fonts.load(font(weight, 32), 'Ãç')));
  await Promise.race([loading.catch(() => undefined), new Promise(resolve => window.setTimeout(resolve, 2500))]);
}

/** The company's logo, or nothing when it does not come in time: the card is still whole without it. */
function loadPicture(source: string): Promise<HTMLImageElement | null> {
  return new Promise(resolve => {
    const picture = new Image();
    // asked as a shared image: one that came from elsewhere without that would forbid reading the drawing back
    picture.crossOrigin = 'anonymous';
    const timer = window.setTimeout(() => resolve(null), 6000);
    picture.onload = () => { window.clearTimeout(timer); resolve(picture.naturalWidth > 0 && picture.naturalHeight > 0 ? picture : null); };
    picture.onerror = () => { window.clearTimeout(timer); resolve(null); };
    picture.src = source;
  });
}

/**
 * The card as a PNG picture, 1620 × 2290 by default: sharper than any phone shows it, about 200 dpi on the A4 page, and
 * light enough to send. A logo that cannot be read back is left out, and the rest still comes.
 */
export async function drawPromoteCard(company: PromotedCompany, scale = 1.5): Promise<Blob> {
  await typeReady();
  const logo = company.logo ? await loadPicture(company.logo) : null;
  const draw = async (withLogo: HTMLImageElement | null) => {
    const canvas = document.createElement('canvas');
    canvas.width = Math.round(CARD_WIDTH * scale);
    canvas.height = Math.round(CARD_HEIGHT * scale);
    const context = canvas.getContext('2d');
    if (!context) throw new Error(failed);
    context.scale(scale, scale);
    paint(context, company, withLogo, scale);
    const picture = await new Promise<Blob | null>(resolve => canvas.toBlob(resolve, 'image/png'));
    if (!picture) throw new Error(failed);
    return picture;
  };
  try { return await draw(logo); } catch (error) {
    if (!logo) throw error;
    return draw(null);
  }
}

/** Prints the card on one A4 page, edge to edge: the page is the size of the card. */
export function printCard(picture: Blob, company: string): Promise<void> {
  const address = URL.createObjectURL(picture);
  window.setTimeout(() => URL.revokeObjectURL(address), 120_000);
  const name = company.replace(/[&<>"']/g, letter => `&#${letter.charCodeAt(0)};`);
  return printPage(`<!doctype html><html lang="pt-BR"><head><meta charset="utf-8"><title>Treinamentos · ${name}</title><style>
@page { size: A4 portrait; margin: 0; }
* { box-sizing: border-box; margin: 0; print-color-adjust: exact; -webkit-print-color-adjust: exact; }
html, body { width: 210mm; height: 297mm; overflow: hidden; background: ${colors.forest}; }
img { display: block; width: 210mm; height: 296.5mm; object-fit: contain; }
</style></head><body><img alt="" src="${address}"></body></html>`);
}
