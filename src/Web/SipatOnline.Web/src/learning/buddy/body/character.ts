import { BufferAttribute, BufferGeometry, Matrix4, Mesh, SkinnedMesh, type Material } from 'three';
import type { BuddyBrand } from '@/branding';
import type { Dress } from '../pieces/dress';
import type { Piece } from '../pieces/libraryFormat';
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
  if (piece.joint && piece.weight) {
    shape.setAttribute('skinIndex', new BufferAttribute(piece.joint, 4));
    shape.setAttribute('skinWeight', new BufferAttribute(piece.weight, 4, true));
  }
  shape.setIndex(new BufferAttribute(piece.index, 1));
  return shape;
}

export type Character = Awaited<ReturnType<typeof createCharacter>>;

/** how many pieces it keeps besides the ones it wears: who goes back to one finds it ready */
const kept = 40;

export async function createCharacter() {
  const { model, clips, skeleton, head, crown } = await loadRig();
  const materials = createMaterials();
  const { now } = materials;
  const meshes = new Map<Piece, Mesh>();
  const whole = new Matrix4();
  model.scale.setScalar(scale);

  const meshOf = (piece: Piece): Mesh => {
    const known = meshes.get(piece);
    // the ones used last are at the end
    if (known) { meshes.delete(piece); meshes.set(piece, known); return known; }
    const logo = piece.kind === 'sticker' || piece.kind === 'card';
    // a patch waits for its picture (below)
    const material: Material = piece.kind === 'sticker' || piece.kind === 'card' ? materials.solid : materials[piece.kind];
    const shape = shapeOf(piece);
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

  /** the hair and the beard that are painted on the skin */
  const paintSkin = (skin: Piece, hair?: Uint8Array, beard?: Uint8Array) => {
    const mesh = meshOf(skin), painted = new Uint8Array(skin.tint.length);
    hair?.forEach((much, at) => { painted[at * 4] = much; });
    beard?.forEach((much, at) => { painted[at * 4 + 1] = much; });
    const old = mesh.geometry.getAttribute('tint') as BufferAttribute;
    if (old.array === skin.tint) mesh.geometry.setAttribute('tint', new BufferAttribute(painted, 4, true));
    else { old.array.set(painted); old.needsUpdate = true; }
  };

  /** the pictures of the logo now on it, by the form of their patch, and what they were drawn with */
  let patches = new Map<string, Material>();
  let drawn: { logo: Logo | null; color: string } | null = null;
  const patchOf = (piece: Piece, picture: Logo | null, brand: BuddyBrand) => {
    const form = `${piece.kind} ${piece.aspect}`;
    const known = patches.get(form);
    if (known) return known;
    const material = materials.logo(logoPatch(picture, piece.kind === 'card' ? 'card' : 'sticker', piece.aspect ?? 1.6, brand));
    patches.set(form, material);
    return material;
  };

  /** what it does not wear is hidden, and past a number of pieces the oldest are let go */
  const showOnly = (worn: Set<Piece>) => {
    let spare = meshes.size - worn.size - kept;
    for (const [piece, mesh] of meshes) {
      mesh.visible = worn.has(piece);
      if (mesh.visible || spare <= 0) continue;
      spare -= 1;
      mesh.removeFromParent();
      mesh.geometry.dispose();
      meshes.delete(piece);
    }
  };

  return {
    model, clips, head,
    dress({ look, brand, plan, skin, pieces, shape, apart, hair, beard, logo }: Dress) {
      materials.paint(colorsOf(look, brand));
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
        if (piece.kind === 'sticker' || piece.kind === 'card') mesh.material = patchOf(piece, logo, brand);
      }
      if (before !== patches) before.forEach(material => material.dispose());
      paintSkin(skin, hair, beard);
      showOnly(new Set(pieces));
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
