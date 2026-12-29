import { BufferAttribute, BufferGeometry, MathUtils, Matrix4, Mesh, SkinnedMesh, Vector3, type Material } from 'three';
import type { BuddyBrand } from '@/branding';
import type { Dress } from '../pieces/dress';
import { finer, finerMask } from '../pieces/finer';
import type { Piece } from '../pieces/libraryFormat';
import { shownColor } from '../light';
import type { Logo } from '../pieces/logo';
import { loadRig } from '../pieces/rig';
import { logoPatch } from './logoPatch';
import { createMaterials } from './materials';
import { scale } from './measures';
import { colorsOf } from './paints';

/**
 * A character, put together from the pieces of the library on the one skeleton. It is made once for each place that
 * shows it, and dressed as many times as wanted: what does not change between one look and the next stays as it is.
 */

function shapeOf(piece: Piece): BufferGeometry {
  const shape = new BufferGeometry();
  shape.setAttribute('position', new BufferAttribute(piece.position, 3));
  shape.setAttribute('normal', new BufferAttribute(piece.normal, 3));
  for (const group of ['paint', 'finish', 'tint', 'grip'] as const) shape.setAttribute(group, new BufferAttribute(piece[group], 4, true));
  if (piece.strand) {
    shape.setAttribute('strand', new BufferAttribute(piece.strand.place, 2));
    shape.setAttribute('way', new BufferAttribute(piece.strand.way, 3));
  }
  if (piece.joint && piece.weight) {
    shape.setAttribute('skinIndex', new BufferAttribute(piece.joint, 4));
    shape.setAttribute('skinWeight', new BufferAttribute(piece.weight, 4, true));
  }
  shape.setIndex(new BufferAttribute(piece.index, 1));
  return shape;
}

export type Character = Awaited<ReturnType<typeof createCharacter>>;

/** how much a hand turns around its arm when the arm goes up: hanging, it shows its back; raised, its fingers */
const turning = MathUtils.degToRad(140);

/** how many pieces it keeps besides the ones it wears, and how many pictures of the logo: who goes back to one finds it ready */
const kept = 40, keptPictures = 12;

/** `fine`: seen large, with everything round on it made finer. */
export async function createCharacter({ fine }: { fine: boolean }) {
  const { model, clips, skeleton, head, crown } = await loadRig();
  const materials = createMaterials();
  const { now } = materials;
  const meshes = new Map<Piece, Mesh>();
  const whole = new Matrix4();
  model.scale.setScalar(scale);
  let smooth = fine;
  let worn: Dress | null = null;
  const formOf = (piece: Piece) => (smooth && piece.round ? finer(piece) : piece);

  const meshOf = (piece: Piece): Mesh => {
    const known = meshes.get(piece);
    // the ones used last are at the end
    if (known) { meshes.delete(piece); meshes.set(piece, known); return known; }
    const logo = piece.kind === 'sticker' || piece.kind === 'card';
    // a patch waits for its picture (below)
    const material: Material = piece.kind === 'sticker' || piece.kind === 'card' ? materials.solid : materials[piece.kind];
    const shape = shapeOf(formOf(piece));
    const mesh = piece.joint ? new SkinnedMesh(shape, material) : new Mesh(shape, material);
    if (mesh instanceof SkinnedMesh) { model.add(mesh); mesh.bind(skeleton, whole); } else crown.add(mesh);
    mesh.frustumCulled = false;
    mesh.castShadow = piece.kind === 'solid';
    mesh.customDepthMaterial = materials.shadow;
    // the picture of the logo is over what it is on, and the glass is over everything
    if (logo) mesh.renderOrder = 1; else if (piece.kind === 'glass') mesh.renderOrder = 2;
    meshes.set(piece, mesh);
    return mesh;
  };

  const letGo = (piece: Piece, mesh: Mesh) => { mesh.removeFromParent(); mesh.geometry.dispose(); meshes.delete(piece); };

  /** what is painted on bare skin, by its place in the vertex: 0 the hair, 1 the beard, 2 the shade of what is over it */
  const paintSkin = (skin: Piece, marks: [part: number, mask?: Uint8Array][]) => {
    const mesh = meshOf(skin), { tint, halves } = formOf(skin), painted = new Uint8Array(tint.length);
    for (const [part, mask] of marks) if (mask) finerMask(mask, halves).forEach((much, at) => { painted[at * 4 + part] = Math.max(painted[at * 4 + part], much); });
    const old = mesh.geometry.getAttribute('tint') as BufferAttribute;
    if (old.array === tint) mesh.geometry.setAttribute('tint', new BufferAttribute(painted, 4, true));
    else { old.array.set(painted); old.needsUpdate = true; }
  };

  /** the pictures of the logo now on it, by the form of their patch and the colour under it, and what they were drawn with */
  let patches = new Map<string, Material>();
  let drawn: { logo: Logo | null; color: string } | null = null;
  const patchOf = (piece: Piece, picture: Logo | null, brand: BuddyBrand, colors: string[]) => {
    const paints = new Set(piece.paint.filter((_, at) => at % 4 === 0)), under = paints.size === 1 ? shownColor(colors[piece.paint[0]]) : null;
    const form = `${piece.kind} ${piece.aspect} ${under}`;
    const material = patches.get(form) ?? materials.logo(logoPatch(picture, piece.kind === 'card' ? 'card' : 'sticker', piece.aspect ?? 1.6, brand, under));
    // the ones used last are at the end
    patches.delete(form);
    patches.set(form, material);
    return material;
  };

  /** what it does not wear is hidden, and past a number of pieces the oldest are let go */
  const showOnly = (shown: Set<Piece>) => {
    let spare = meshes.size - shown.size - kept;
    for (const [piece, mesh] of meshes) {
      mesh.visible = shown.has(piece);
      if (mesh.visible || spare <= 0) continue;
      spare -= 1;
      letGo(piece, mesh);
    }
  };

  /** the forearms, right and left: from the elbow to the wrist */
  const forearms = ['r', 'l'].map(side => ['lowerarm', 'wrist'].map(name => model.getObjectByName(name + side)));
  const elbow = new Vector3(), wrist = new Vector3();

  const put = (dress: Dress) => {
    worn = dress;
    const { look, brand, plan, skin, pieces, shape, apart, logo } = dress;
    const colors = colorsOf(look, brand);
    materials.paint(colors);
    materials.shape(shape, apart);
    now.sideways.value = plan.sideways;
    now.lid.value = plan.lid;
    now.hatted.value = plan.hatted;
    now.pressed.value.set(0, 0, 0, 0);
    if (plan.grip >= 0) now.pressed.value.setComponent(plan.grip, 1);
    now.streak.value.set(0, 0, 0, 0);
    if (plan.streak >= 0) now.streak.value.setComponent(plan.streak, 1);

    const before = patches;
    if (drawn?.logo !== logo || drawn.color !== brand.primary) { patches = new Map(); drawn = { logo, color: brand.primary }; }
    for (const piece of pieces) {
      const mesh = meshOf(piece);
      if (piece.kind === 'sticker' || piece.kind === 'card') mesh.material = patchOf(piece, logo, brand, colors);
    }
    if (before !== patches) before.forEach(material => material.dispose());
    for (const [form, material] of [...patches].slice(0, -keptPictures)) { material.dispose(); patches.delete(form); }
    paintSkin(skin, [[0, dress.hair], [1, dress.beard], ...dress.shades.map((shade): [number, Uint8Array] => [2, shade])]);
    const hands = pieces.find(piece => piece.name === 'hands');
    if (hands) paintSkin(hands, [[2, dress.sleeves]]);
    showOnly(new Set(pieces));
  };

  return {
    model, clips, head,
    samples: materials.samples,
    dress: put,
    /** Fewer triangles from now on, for a device that does not keep up; whether there were any to do without. */
    ease(): boolean {
      if (!smooth) return false;
      smooth = false;
      for (const [piece, mesh] of [...meshes]) if (piece.round) letGo(piece, mesh);
      if (worn) put(worn);
      return true;
    },
    /** The hands as the arms now are; to be asked for after each step of an animation. */
    turnHands() {
      forearms.forEach(([from, to], side) => {
        if (!from || !to) return;
        const up = to.getWorldPosition(wrist).sub(from.getWorldPosition(elbow)).normalize().y;
        now.turned.value.setComponent(side, turning * MathUtils.smoothstep(up, -0.25, 0.55));
      });
    },
    /** how shut the eyes are, from 0 to 1 */
    blink(shut: number) { now.blink.value = shut; },
    /** Everything it holds of the device, given back. */
    dispose() {
      meshes.forEach(mesh => mesh.geometry.dispose());
      patches.forEach(material => material.dispose());
      materials.dispose();
      skeleton.dispose();
    },
  };
}
