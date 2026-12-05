import {
  ACESFilmicToneMapping,
  AnimationMixer,
  CanvasTexture,
  LinearSRGBColorSpace,
  Mesh,
  MeshBasicMaterial,
  NearestFilter,
  NoBlending,
  NoColorSpace,
  NormalBlending,
  NoToneMapping,
  PerspectiveCamera,
  Scene,
  SRGBColorSpace,
  WebGLRenderer,
  type ColorSpace,
  type MeshStandardMaterial,
  type Texture,
  type ToneMapping,
} from 'three';
import { buddyBrand, type BuddyBrand } from '@/branding';
import { logoPatch, paintPalette } from './brand';
import { figureFrame, looks, partsOf, shapeOf, shots, type BuddyLook, type BuddyShot } from './catalog';
import { aimCamera, asPicture, lightStage, loadCharacter, logoMaterial, paletteMaterial, releaseCharacter, restingAt, toSize } from './character';
import { grey, paintPicture, pixelsOf, type PictureManifest, type PictureRegion, type PictureTile, type Pixels } from './picture';
import known from './portraits/retratos.json';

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

/** each point of a picture is the mean of this many by this many drawn */
const fine = 3;
const asked = new URLSearchParams(window.location.hash.slice(1));
const board = document.getElementById('log');
const say = (line: string) => { if (board) board.textContent += `${line}\n`; console.log(line); };

function sheet(wide: number, tall = wide) {
  const canvas = document.createElement('canvas');
  canvas.width = wide;
  canvas.height = tall;
  const context = canvas.getContext('2d', { willReadFrequently: true });
  if (!context) throw new Error('This browser gives no canvas.');
  return { canvas, context };
}

/** A picture for the studio's own passes: read exactly at the point asked, never between two. */
function exact(canvas: HTMLCanvasElement, numbers = false) {
  const texture = new CanvasTexture(canvas);
  texture.flipY = false;
  texture.colorSpace = numbers ? NoColorSpace : SRGBColorSpace;
  texture.magFilter = NearestFilter;
  texture.minFilter = NearestFilter;
  texture.generateMipmaps = false;
  return texture;
}

type Cell = [number, number];
const boxOf = (canvas: { width: number; height: number }, [column, row]: Cell) =>
  [(column * canvas.width) / 8, (row * canvas.height) / 4, canvas.width / 8, canvas.height / 4] as const;

/** The palette of the file, four times as large (between its points, as the 3D reads it), with nothing in the cells left out. */
function without(palette: HTMLImageElement, left: Cell[]) {
  const { canvas, context } = sheet(palette.naturalWidth * 4, palette.naturalHeight * 4);
  context.imageSmoothingEnabled = true;
  context.imageSmoothingQuality = 'low';
  context.drawImage(palette, 0, 0, canvas.width, canvas.height);
  for (const cell of left) context.clearRect(...boxOf(canvas, cell));
  return canvas;
}

/** A palette with one cell alone, in one flat colour; with no cell, a palette with nothing at all. */
function only(cell: Cell | null, fill = '#000') {
  const { canvas, context } = sheet(8, 4);
  if (cell) { context.fillStyle = fill; context.fillRect(cell[0], cell[1], 1, 1); }
  return canvas;
}

/** Each point of a picture saying where in it it is: across in the red, down in the green. */
function places(context: CanvasRenderingContext2D, left: number, top: number, wide: number, tall: number) {
  const picture = context.createImageData(wide, tall);
  for (let down = 0; down < tall; down += 1) for (let across = 0; across < wide; across += 1) {
    const at = (down * wide + across) * 4;
    picture.data[at] = Math.round((255 * (across + 0.5)) / wide);
    picture.data[at + 1] = Math.round((255 * (down + 0.5)) / tall);
    picture.data[at + 3] = 255;
  }
  context.putImageData(picture, left, top);
}

/** A palette with one cell alone, its points saying where in the cell they are. */
function whereIn(cell: Cell) {
  const { canvas, context } = sheet(1024);
  const [left, top, wide, tall] = boxOf(canvas, cell);
  places(context, left, top, wide, tall);
  return canvas;
}

/** The cells of a uniform that change from one look to another: the company's, and the ones that are not the same in every tone. */
function changing(palettes: HTMLImageElement[], company: Cell[]): Cell[] {
  const points = palettes.map(palette => pixelsOf(palette, palette.naturalWidth, palette.naturalHeight));
  const cells: Cell[] = [];
  for (let row = 0; row < 4; row += 1) for (let column = 0; column < 8; column += 1) {
    const first = points[0];
    if (!first) throw new Error('A palette could not be read.');
    const [left, top, wide, tall] = boxOf(first, [column, row]);
    const differs = points.some(other => {
      if (!other) throw new Error('A palette could not be read.');
      for (let y = top; y < top + tall; y += 1) for (let x = left; x < left + wide; x += 1) {
        const at = (y * first.width + x) * 4;
        if (other.data[at] !== first.data[at] || other.data[at + 1] !== first.data[at + 1] || other.data[at + 2] !== first.data[at + 2]) return true;
      }
      return false;
    });
    if (differs || company.some(cell => cell[0] === column && cell[1] === row)) cells.push([column, row]);
  }
  return cells;
}

/** What was drawn, as a picture holds it: the colours alone again (they were summed already times their cover). */
function alone(drawn: Float32Array, width: number, height: number) {
  const data = new Uint8ClampedArray(drawn.length);
  for (let at = 0; at < drawn.length; at += 4) {
    const cover = drawn[at + 3];
    if (cover < 0.5) continue;
    data[at] = (drawn[at] * 255) / cover; data[at + 1] = (drawn[at + 1] * 255) / cover; data[at + 2] = (drawn[at + 2] * 255) / cover; data[at + 3] = cover;
  }
  return { data, width, height };
}
type Shot = ReturnType<typeof alone>;

/** The parts of a picture that hold something, each with the box it fits in: what is far apart is not kept in one box. */
function islands({ data, width: wide, height: tall }: Shot) {
  const step = 16, across = Math.ceil(wide / step), down = Math.ceil(tall / step);
  const group = new Int16Array(across * down).fill(-1);
  const filled = new Uint8Array(across * down);
  for (let y = 0; y < tall; y += 1) for (let x = 0; x < wide; x += 1) if (data[(y * wide + x) * 4 + 3]) filled[Math.floor(y / step) * across + Math.floor(x / step)] = 1;
  const found: { left: number; top: number; right: number; bottom: number; of: number }[] = [];
  for (let start = 0; start < filled.length; start += 1) {
    if (!filled[start] || group[start] >= 0) continue;
    const of = found.length, waiting = [start];
    group[start] = of;
    while (waiting.length) {
      const at = waiting.pop()!, x = at % across, y = Math.floor(at / across);
      for (let dy = -1; dy <= 1; dy += 1) for (let dx = -1; dx <= 1; dx += 1) {
        const nx = x + dx, ny = y + dy, next = ny * across + nx;
        if (nx < 0 || ny < 0 || nx >= across || ny >= down || !filled[next] || group[next] >= 0) continue;
        group[next] = of;
        waiting.push(next);
      }
    }
    found.push({ left: wide, top: tall, right: -1, bottom: -1, of });
  }
  const inGroup = (x: number, y: number) => group[Math.floor(y / step) * across + Math.floor(x / step)];
  for (let y = 0; y < tall; y += 1) for (let x = 0; x < wide; x += 1) {
    if (!data[(y * wide + x) * 4 + 3]) continue;
    const island = found[inGroup(x, y)];
    island.left = Math.min(island.left, x); island.right = Math.max(island.right, x); island.top = Math.min(island.top, y); island.bottom = Math.max(island.bottom, y);
  }
  return { found, inGroup };
}

interface Taken { lit: Shot; shine: Shot; where: Shot; region: Omit<PictureRegion, 'tiles'> }

/** The light's file of a shot: the three versions of every part side by side, the parts packed in rows. */
function pack(taken: Taken[], wide: number): { light: Pixels & { data: Uint8ClampedArray<ArrayBuffer> }; regions: PictureRegion[] } {
  const blocks = taken.flatMap((part, index) => {
    const { found, inGroup } = islands(part.lit);
    return found.map(island => ({ index, island, inGroup, wide: island.right - island.left + 1, tall: island.bottom - island.top + 1, x: 0, y: 0 }));
  }).sort((first, second) => second.tall - first.tall);
  const room = Math.max(1200, ...blocks.map(block => block.wide * 3));
  let x = 0, y = 0, rowTall = 0, widest = 1;
  for (const block of blocks) {
    if (x + block.wide * 3 > room) { x = 0; y += rowTall; rowTall = 0; }
    block.x = x; block.y = y;
    x += block.wide * 3;
    rowTall = Math.max(rowTall, block.tall);
    widest = Math.max(widest, x);
  }
  const light = { data: new Uint8ClampedArray(widest * Math.max(1, y + rowTall) * 4), width: widest, height: Math.max(1, y + rowTall) };
  const regions: PictureRegion[] = taken.map(part => ({ ...part.region, tiles: [] }));
  for (const block of blocks) {
    const part = taken[block.index];
    regions[block.index].tiles.push([block.island.left, block.island.top, block.wide, block.tall, block.x, block.y] satisfies PictureTile);
    for (let down = 0; down < block.tall; down += 1) for (let across = 0; across < block.wide; across += 1) {
      const px = block.island.left + across, py = block.island.top + down, from = (py * wide + px) * 4;
      const cover = part.lit.data[from + 3];
      // a point of another island that falls inside this box stays with its own
      if (!cover || block.inGroup(px, py) !== block.island.of) continue;
      [part.lit, part.shine, part.where].forEach((version, turn) => {
        const to = ((block.y + down) * light.width + block.x + turn * block.wide + across) * 4;
        for (let channel = 0; channel < 3; channel += 1) light.data[to + channel] = version.data[from + channel];
        light.data[to + 3] = cover;
      });
    }
  }
  return { light, regions: regions.filter(region => region.tiles.length) };
}

/** A logo to try the patches with: letters and shapes with clear margins around, as a company would send. */
async function trialLogo() {
  const { canvas, context } = sheet(520, 260);
  context.fillStyle = '#d7263d';
  context.beginPath();
  context.arc(150, 130, 70, 0, Math.PI * 2);
  context.fill();
  context.fillStyle = '#1b998b';
  context.fillRect(240, 70, 60, 120);
  context.fillStyle = '#2e294e';
  context.font = 'bold 96px sans-serif';
  context.textBaseline = 'middle';
  context.fillText('AB', 310, 134);
  const picture = new Image();
  picture.src = canvas.toDataURL('image/png');
  await picture.decode();
  return picture;
}

async function run() {
  const to = asked.get('to'), key = asked.get('key') ?? '';
  const wanted = asked.get('only')?.split(',') ?? null;
  const renderer = new WebGLRenderer({ antialias: true, alpha: true, powerPreference: 'low-power' });
  renderer.setPixelRatio(1);
  const scene = new Scene();
  lightStage(renderer, scene);
  const camera = new PerspectiveCamera(30, 1, 0.1, 40);
  const gl = renderer.getContext();
  let frame = shots.corpo;
  let raw = new Uint8Array(0);

  const aim = (shot: BuddyShot) => {
    frame = shots[shot];
    renderer.setSize(frame.wide * fine, frame.tall * fine, false);
    raw = new Uint8Array(frame.wide * fine * frame.tall * fine * 4);
    // the stage's own camera, in a box as wide as it is tall; the picture is a part of what it sees
    aimCamera(camera, 1, true);
    const whole = frame.tall / figureFrame.tall;
    camera.setViewOffset(whole, whole, (whole - frame.wide) / 2, whole * figureFrame.top, frame.wide, frame.tall);
  };
  const light = (mapping: ToneMapping, space: ColorSpace) => { renderer.toneMapping = mapping; renderer.outputColorSpace = space; };
  /** What is on the stage, each point the mean of what was drawn for it: colours already times their cover, 0 to 255. */
  const shoot = () => {
    renderer.render(scene, camera);
    const wide = frame.wide * fine, tall = frame.tall * fine;
    gl.readPixels(0, 0, wide, tall, gl.RGBA, gl.UNSIGNED_BYTE, raw);
    const drawn = new Float32Array(frame.wide * frame.tall * 4);
    for (let y = 0; y < frame.tall; y += 1) for (let x = 0; x < frame.wide; x += 1) {
      let red = 0, green = 0, blue = 0, cover = 0;
      for (let down = 0; down < fine; down += 1) {
        // the device counts the rows from the bottom
        let at = ((tall - 1 - (y * fine + down)) * wide + x * fine) * 4;
        for (let across = 0; across < fine; across += 1, at += 4) { red += raw[at]; green += raw[at + 1]; blue += raw[at + 2]; cover += raw[at + 3]; }
      }
      const into = (y * frame.wide + x) * 4, share = 1 / (fine * fine);
      drawn[into] = red * share; drawn[into + 1] = green * share; drawn[into + 2] = blue * share; drawn[into + 3] = cover * share;
    }
    return drawn;
  };

  type Painted = MeshStandardMaterial | MeshBasicMaterial;
  const used: Texture[] = [];
  const keep = <Kind extends Texture>(texture: Kind) => { used.push(texture); return texture; };
  /** Drawn alone: what its picture leaves clear is nothing on the stage, and still hides what is behind it. */
  const heldOut = (material: Painted, map?: Texture | null, opacity = 1) => {
    material.transparent = true;
    material.blending = NoBlending;
    material.premultipliedAlpha = true;
    material.depthWrite = true;
    material.opacity = opacity;
    if (map !== undefined) material.map = map;
    material.needsUpdate = true;
  };
  /** As the stage shows it. */
  const asShown = (material: Painted, map?: Texture | null, clear = false) => {
    material.transparent = clear;
    material.blending = NormalBlending;
    material.premultipliedAlpha = false;
    material.depthWrite = !clear;
    material.opacity = 1;
    if (map !== undefined) material.map = map;
    material.needsUpdate = true;
  };
  const numbers = (map: Texture) => {
    const material = new MeshBasicMaterial({ map, toneMapped: false });
    heldOut(material);
    return material;
  };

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
      const { wide, tall } = frame;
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
        set(keep(exact(map('#000'))), null);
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
      // a tone, the tone its hair is taken from, a company and its logo: the second is fair skin with black hair
      const last = palettes.length - 1;
      const trials: [number, number, BuddyBrand, HTMLImageElement | null][] = [
        [0, 0, buddyBrand('#1565C0', '#E53935', null), null],
        [0, last, buddyBrand('#111827', '#FBBF24', null), trial],
        [last, Math.floor(last / 2), buddyBrand('#F2C200', '#7B1FA2', null), trial],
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
        if (asked.has('show') || !to) {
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
          show.canvas.style.cssText = 'display:block;max-width:100%;margin:8px 0;background:#3a4a44';
          show.canvas.title = `${shape} ${shot} ${family[tone].tone} ${brand.primary}`;
          document.body.appendChild(show.canvas);
        }
      }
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
