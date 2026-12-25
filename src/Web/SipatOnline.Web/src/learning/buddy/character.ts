import { BufferAttribute, BufferGeometry, Matrix4, Mesh, SkinnedMesh, type Material } from 'three';
import type { BuddyBrand } from '@/branding';
import { assemble, type Assembly } from './assembly';
import { libraryFile, type LibraryFile, type Piece } from './library';
import { loadLogo, logoPatch, type Logo } from './logo';
import { createMaterials } from './materials';
import { colorsOf } from './paints';
import { loadRig } from './rig';
import type { Look } from './traits/fields';

/**
 * A character, put together from the pieces of the library on the one skeleton. It is made once for each place that
 * shows it, and dressed as many times as wanted: what does not change between one look and the next stays as it is.
 */

/**
 * How tall the tallest hard hat stands on the stage, and what one metre of the library is there. The size is the same
 * for everybody: a high bun makes a person taller, it does not make the person smaller.
 */
export const height = 2;
export const scale = height / 2.42;

/** the files of an assembly, by their names */
type Files = Map<string, LibraryFile>;

async function filesOf(plan: Assembly): Promise<Files> {
  const names = [...new Set(['base', ...plan.parcels.map(parcel => parcel.file), ...(plan.shape ? [plan.shape] : [])])];
  return new Map(await Promise.all(names.map(async name => [name, await libraryFile(name)] as const)));
}

/** A look with everything it is made of already here. */
export interface Dress { look: Look; brand: BuddyBrand; plan: Assembly; files: Files; logo: Logo | null }

export async function gather(look: Look, brand: BuddyBrand): Promise<Dress> {
  const plan = assemble(look);
  const [files, logo] = await Promise.all([filesOf(plan), loadLogo(brand.logo)]);
  return { look, brand, plan, files, logo };
}

const piecesOf = (plan: Assembly, files: Files) => plan.parcels.flatMap(({ file, names }) =>
  files.get(file)!.pieces.filter(piece => !names || names.includes(piece.name)));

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

  /** the pictures of the logo now on it, by the form of their patch, and whose they are */
  let patches = new Map<string, Material>();
  let patched = '';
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
    dress({ look, brand, plan, files, logo }: Dress) {
      const base = files.get('base')!;
      const pieces = new Set(piecesOf(plan, files));
      materials.paint(colorsOf(look, brand));
      materials.shape(base.shape!, plan.shape ? files.get(plan.shape)?.shape : undefined);
      now.sideways.value = plan.sideways;
      now.lid.value = plan.lid;
      now.hatted.value = plan.hatted;
      now.pressed.value.set(0, 0, 0, 0);
      if (plan.grip >= 0) now.pressed.value.setComponent(plan.grip, 1);
      now.streak.value.set(0, 0, 0, 0);
      if (plan.streak >= 0) now.streak.value.setComponent(plan.streak, 1);

      const owner = [brand.logo, brand.primary].join(' ');
      const before = patches;
      if (owner !== patched) { patches = new Map(); patched = owner; }
      for (const piece of pieces) {
        const mesh = meshOf(piece);
        if (piece.kind === 'sticker' || piece.kind === 'card') mesh.material = patchOf(piece, logo, brand);
      }
      if (before !== patches) before.forEach(material => material.dispose());
      paintSkin(base.pieces[0], files.get(plan.painted.hair)?.mask, files.get(plan.painted.beard)?.mask);
      showOnly(pieces);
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
