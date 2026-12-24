import {
  ACESFilmicToneMapping,
  AnimationMixer,
  LinearSRGBColorSpace,
  Mesh,
  MeshBasicMaterial,
  NoToneMapping,
  SRGBColorSpace,
  type Texture,
} from 'three';
import { colors } from '@/ui/colors';
import { looks, partsOf, shapeOf, shots, type BuddyLook, type BuddyShot } from './catalog';
import { loadCharacter, logoMaterial, paletteMaterial, releaseCharacter, restingAt, toSize } from './character';
import { grey, type PictureManifest } from './picture';
import known from './portraits/retratos.json';
import { alone, pack, type Taken } from './studioPack';
import { prove } from './studioProof';
import { createStudioRig, type Painted } from './studioRig';
import { changing, exact, only, places, sheet, trialLogo, whereIn, without } from './studioSheets';

/**
 * The studio: it takes the pictures of the characters of the library from their 3D, with the light, the camera and the
 * pose the stage shows them in (character.ts), so a picture is the 3D standing still. It is a page of the development
 * server only (studio.html); nothing of it goes to who uses the app.
 *
 *   node scripts/save-buddy-portraits.mjs     it waits for the pictures and says the address to open
 *   (open that address in a browser, with the development server running)
 *
 * It goes through the catalog (catalog.ts): a new head in the library gets its pictures by running it again. Without
 * `to` in the address nothing is saved: the page only shows what it took and how far from the 3D it is. With
 * `only=<shape>,<shape>` only those shapes are taken, and the pictures of the others stay as they are.
 *
 * A picture is taken of each shape (a head in a uniform), in parts (see picture.ts for what they are): what never
 * changes, and, of each cell of the palette that changes with the tone or with the company, and of each patch of the
 * logo, the light that falls on it. For that each part is drawn alone, with everything else in front of it still
 * hiding it, so its edges are exactly the ones it has in the whole picture. In the end every picture is painted back
 * and held against the 3D itself, in a company's colours: the page says by how much they differ.
 */

const asked = new URLSearchParams(window.location.hash.slice(1));
const board = document.getElementById('log');
const say = (line: string) => { if (board) board.textContent += `${line}\n`; console.log(line); };

async function run() {
  const to = asked.get('to'), key = asked.get('key') ?? '';
  const wanted = asked.get('only')?.split(',') ?? null;
  const { renderer, scene, frame, aim, light, shoot, keep, used, heldOut, asShown, numbers } = createStudioRig();

  // taking only some shapes, the others keep the pictures they have
  const manifest: PictureManifest = wanted ? structuredClone(known as unknown as PictureManifest) : { shapes: {} };
  const save = async (path: string, body: BodyInit) => {
    if (!to) return;
    const answer = await fetch(`${to}/${path}${path.includes('?') ? '&' : '?'}key=${encodeURIComponent(key)}`, { method: 'POST', body, headers: { 'Content-Type': 'application/octet-stream' } });
    if (!answer.ok) throw new Error(`${path}: ${answer.status} ${await answer.text()}`);
  };
  if (!wanted) await save('clear', '');

  const trial = await trialLogo();
  const shapes = new Map<string, BuddyLook[]>();
  for (const look of looks) shapes.set(shapeOf(look), [...(shapes.get(shapeOf(look)) ?? []), look]);
  let worstOfAll = 0;
  for (const [shape, family] of shapes) {
    if (wanted && !wanted.includes(shape)) continue;
    const parts = partsOf(family[0].slug);
    if (!parts) { say(`${shape}: sem peças na biblioteca, pulado`); continue; }
    const character = await loadCharacter(parts, null);
    toSize(character.model);
    scene.add(character.model);
    const mixer = new AnimationMixer(character.model);
    const rest = character.clips.find(clip => clip.name === 'Idle');
    if (rest) { mixer.clipAction(rest).play(); mixer.update(restingAt); }
    const painted: Mesh[] = [], plain: Mesh[] = [], patches: Mesh[] = [];
    character.model.traverse(part => {
      if (!(part instanceof Mesh)) return;
      const name = (part.material as Painted).name;
      (name === paletteMaterial ? painted : name === logoMaterial ? patches : plain).push(part);
    });
    const own = new Map<Mesh, Painted>(patches.concat(painted).map(mesh => [mesh, mesh.material as Painted] as [Mesh, Painted]));
    const palettes = await Promise.all(family.map(async look => {
      const picture = new Image();
      picture.src = partsOf(look.slug)!.palette;
      await picture.decode();
      return picture;
    }));
    const cells = changing(palettes, [...parts.paint.primary, ...parts.paint.accent]);
    manifest.shapes[shape] = {};

    for (const shot of Object.keys(shots) as BuddyShot[]) {
      aim(shot);
      const { wide, tall } = frame();
      patches.forEach(patch => { patch.visible = false; patch.renderOrder = 1; });

      // what never changes, as the screen shows it
      light(ACESFilmicToneMapping, SRGBColorSpace);
      const kept = keep(exact(without(palettes[0], cells)));
      painted.forEach(mesh => heldOut(own.get(mesh)!, kept));
      plain.forEach(mesh => heldOut(mesh.material as Painted));
      const base = alone(shoot(), wide, tall);

      // each part that changes, alone: its light in mid grey, its shine in black, and where its colour comes from
      const taken: Taken[] = [];
      let burnt = 0;
      plain.forEach(mesh => heldOut(mesh.material as Painted, undefined, 0));
      const pass = (set: (map: Texture | null, counting: MeshBasicMaterial | null) => void, map: (fill: string) => HTMLCanvasElement, where: HTMLCanvasElement, region: Taken['region']) => {
        light(NoToneMapping, SRGBColorSpace);
        set(keep(exact(map(`rgb(${grey} ${grey} ${grey})`))), null);
        const lit = alone(shoot(), wide, tall);
        // light the picture cannot hold: past it, a colour lighter than the grey would come out darker than in the 3D
        for (let at = 0; at < lit.data.length; at += 4) if (lit.data[at + 3] === 255 && Math.max(lit.data[at], lit.data[at + 1], lit.data[at + 2]) === 255) burnt += 1;
        set(keep(exact(map(colors.black))), null);
        const shine = alone(shoot(), wide, tall);
        light(NoToneMapping, LinearSRGBColorSpace);
        const counting = numbers(keep(exact(where, true)));
        set(null, counting);
        taken.push({ lit, shine, where: alone(shoot(), wide, tall), region });
        counting.dispose();
      };
      for (const cell of cells) {
        pass((map, counting) => painted.forEach(mesh => {
          if (counting) mesh.material = counting; else { mesh.material = own.get(mesh)!; heldOut(own.get(mesh)!, map); }
        }), fill => only(cell, fill), whereIn(cell), { cell });
      }
      const nothing = keep(exact(only(null)));
      painted.forEach(mesh => { mesh.material = own.get(mesh)!; heldOut(own.get(mesh)!, nothing); });
      for (const patch of patches) {
        const flat = (fill: string) => { const { canvas, context } = sheet(4); context.fillStyle = fill; context.fillRect(0, 0, 4, 4); return canvas; };
        const whole = sheet(256);
        places(whole.context, 0, 0, 256, 256);
        patch.visible = true;
        pass((map, counting) => {
          if (counting) patch.material = counting; else { patch.material = own.get(patch)!; heldOut(own.get(patch)!, map); }
        }, flat, whole.canvas, { logo: patch.userData.logo === 'card' ? 'card' : 'sticker', shape: typeof patch.userData.aspect === 'number' ? patch.userData.aspect : 1.6 });
        patch.material = own.get(patch)!;
        patch.visible = false;
      }
      const { light: lights, regions } = pack(taken, wide);
      manifest.shapes[shape][shot] = regions;

      // the proof: the picture painted back, against the 3D itself in a company's colours
      light(ACESFilmicToneMapping, SRGBColorSpace);
      plain.forEach(mesh => asShown(mesh.material as Painted));
      worstOfAll = Math.max(worstOfAll, prove({
        shape, shot, wide, tall, family, palettes, parts, painted, patches, own, base, lights, regions, trial, shoot, keep, asShown, say,
        show: asked.has('show') || !to,
      }));
      painted.forEach(mesh => asShown(own.get(mesh)!, null));
      used.splice(0).forEach(texture => texture.dispose());

      await save(`pixels/${shape}-${shot}.png?wide=${wide}&tall=${tall}`, base.data);
      await save(`pixels/${shape}-${shot}-luz.png?wide=${lights.width}&tall=${lights.height}`, lights.data);
      say(`${shape} ${shot}: ${regions.length} partes que mudam, folha de luz ${lights.width} x ${lights.height}, pontos de luz estourada: ${burnt}`);
      await new Promise(resolve => window.setTimeout(resolve, 0));
    }
    scene.remove(character.model);
    releaseCharacter(character);
  }
  await save('text/retratos.json', `${JSON.stringify(manifest)}\n`);
  say(`${to ? 'Salvo.' : 'Nada foi salvo (sem "to" no endereço).'} Maior diferença de todas: ${worstOfAll.toFixed(1)}`);
  renderer.dispose();
  renderer.forceContextLoss();
}

run().then(() => { document.title = 'PRONTO'; }, reason => {
  document.title = 'ERRO';
  say(`ERRO: ${reason instanceof Error ? `${reason.message}\n${reason.stack ?? ''}` : String(reason)}`);
});
