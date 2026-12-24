// The proof of a shot: the picture painted back, against the 3D itself in a company's colours.

import { CanvasTexture, type Mesh, type Texture } from 'three';
import { buddyBrand, type BuddyBrand } from '@/branding';
import { logoPatch, paintPalette } from './brand';
import type { BuddyLook, BuddyParts, BuddyShot } from './catalog';
import { asPicture } from './character';
import { paintPicture, pixelsOf, type PictureRegion, type Pixels } from './picture';
import { boardColor, trialCompanies } from './studioColors';
import type { Shot } from './studioPack';
import type { Painted } from './studioRig';
import { sheet } from './studioSheets';

/** Says how far each trial is from the 3D; returns the largest difference of them all. */
export function prove({ shape, shot, wide, tall, family, palettes, parts, painted, patches, own, base, lights, regions, trial, shoot, keep, asShown, say, show: showing }: {
  shape: string;
  shot: BuddyShot;
  wide: number;
  tall: number;
  family: BuddyLook[];
  palettes: HTMLImageElement[];
  parts: BuddyParts;
  painted: Mesh[];
  patches: Mesh[];
  own: Map<Mesh, Painted>;
  base: Shot;
  lights: Pixels;
  regions: PictureRegion[];
  trial: HTMLImageElement;
  shoot: () => Float32Array;
  keep: <Kind extends Texture>(texture: Kind) => Kind;
  asShown: (material: Painted, map?: Texture | null, clear?: boolean) => void;
  say: (line: string) => void;
  /** also put the pictures on the page */
  show: boolean;
}) {
  let worstOfAll = 0;
  // a tone, the tone its hair is taken from, a company and its logo: the second is fair skin with black hair
  const last = palettes.length - 1;
  const company = (index: 0 | 1 | 2) => buddyBrand(trialCompanies[index].primary, trialCompanies[index].secondary, null);
  const trials: [number, number, BuddyBrand, HTMLImageElement | null][] = [
    [0, 0, company(0), null],
    [0, last, company(1), trial],
    [last, Math.floor(last / 2), company(2), trial],
  ];
  for (const [tone, hair, brand, logo] of trials) {
    const worn = paintPalette(palettes[tone], parts.paint, brand, hair === tone ? null : palettes[hair]);
    const colours = keep(asPicture(new CanvasTexture(worn)));
    painted.forEach(mesh => asShown(own.get(mesh)!, colours));
    patches.forEach(patch => {
      const sticker = keep(asPicture(new CanvasTexture(logoPatch(logo, patch.userData.logo === 'card' ? 'card' : 'sticker', typeof patch.userData.aspect === 'number' ? patch.userData.aspect : 1.6, brand))));
      sticker.anisotropy = 4;
      patch.visible = true;
      asShown(own.get(patch)!, sticker, true);
    });
    const real = shoot();
    patches.forEach(patch => { patch.visible = false; });
    const points = pixelsOf(worn, worn.width, worn.height);
    if (!points) throw new Error('The palette could not be read.');
    const picture = paintPicture(base, lights, regions, points, (kind, across, room) => {
      const patch = logoPatch(logo, kind, across, brand);
      const fineness = Math.min(patch.width, Math.max(48, Math.round(room * 2)));
      return pixelsOf(patch, fineness, (fineness * patch.height) / patch.width);
    });
    let worst = 0, total = 0, far = 0, count = 0;
    for (let at = 0; at < real.length; at += 4) {
      const cover = picture.data[at + 3] / 255;
      if (real[at + 3] < 0.5 && cover === 0) continue;
      count += 1;
      for (let channel = 0; channel < 4; channel += 1) {
        const gap = Math.abs(real[at + channel] - (channel === 3 ? picture.data[at + 3] : picture.data[at + channel] * cover));
        worst = Math.max(worst, gap);
        total += gap / 4;
        if (gap > 6) far += 1;
      }
    }
    worstOfAll = Math.max(worstOfAll, worst);
    say(`${shape} ${shot} tom ${family[tone].tone} cabelo de ${family[hair].tone} cor ${brand.primary}: diferença média ${(total / count).toFixed(2)}, maior ${worst.toFixed(1)}, pontos acima de 6: ${far} de ${count}`);

    // on the page: the picture painted back, the 3D, and where they differ (eight times stronger)
    if (showing) {
      const show = sheet(wide * 3, tall);
      show.context.putImageData(picture, 0, 0);
      const shown = show.context.createImageData(wide, tall), gaps = show.context.createImageData(wide, tall);
      for (let at = 0; at < real.length; at += 4) {
        const cover = real[at + 3], painting = picture.data[at + 3] / 255;
        for (let channel = 0; channel < 3; channel += 1) {
          shown.data[at + channel] = cover >= 0.5 ? (real[at + channel] * 255) / cover : 0;
          gaps.data[at + channel] = Math.abs(real[at + channel] - picture.data[at + channel] * painting) * 8;
        }
        shown.data[at + 3] = cover;
        gaps.data[at + 3] = 255;
      }
      show.context.putImageData(shown, wide, 0);
      show.context.putImageData(gaps, wide * 2, 0);
      show.canvas.style.cssText = `display:block;max-width:100%;margin:8px 0;background:${boardColor}`;
      show.canvas.title = `${shape} ${shot} ${family[tone].tone} ${brand.primary}`;
      document.body.appendChild(show.canvas);
    }
  }
  return worstOfAll;
}
