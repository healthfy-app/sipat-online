import type { BuddyBrand } from '@/branding';
import { assemble, type Assembly } from '../assembly';
import type { Look } from '../traits/fields';
import { libraryFile } from './library';
import type { LibraryFile, Piece } from './libraryFormat';
import { loadLogo, type Logo } from './logo';
import { bareSkull } from './skull';

/** A look with everything it is made of already here. */
export interface Dress {
  look: Look;
  brand: BuddyBrand;
  plan: Assembly;
  /** the head, and everything that is seen on it and under it */
  skin: Piece;
  pieces: Piece[];
  /** how far the skin is in every direction, and how much of that is of this shape of face alone */
  shape: Float32Array;
  apart?: Float32Array;
  /** how much hair, and how much beard, is painted on the skin */
  hair?: Uint8Array;
  beard?: Uint8Array;
  /** what keeps the light from the skin: the hair, the beard, the hard hat */
  shades: Uint8Array[];
  /** and what keeps it from the hands and the forearms: the sleeves */
  sleeves?: Uint8Array;
  logo: Logo | null;
}

async function filesOf(plan: Assembly): Promise<Map<string, LibraryFile>> {
  const names = [...new Set(['base', ...plan.parcels.map(parcel => parcel.file), ...(plan.shape ? [plan.shape] : [])])];
  return new Map(await Promise.all(names.map(async name => [name, await libraryFile(name)] as const)));
}

export async function gather(look: Look, brand: BuddyBrand): Promise<Dress> {
  const plan = assemble(look);
  const [files, logo] = await Promise.all([filesOf(plan), loadLogo(brand.logo)]);
  const base = files.get('base')!;
  const apart = plan.shape ? files.get(plan.shape)?.shape : undefined;
  return {
    look, brand, plan, logo,
    skin: base.pieces[0], shape: base.shape!,
    pieces: plan.parcels.flatMap(({ file, names }) => files.get(file)!.pieces.filter(piece => !names || names.includes(piece.name))),
    apart: plan.bare ? bareSkull(base.shape!, apart) : apart,
    hair: files.get(plan.painted.hair)?.mask, beard: files.get(plan.painted.beard)?.mask,
    shades: [plan.painted.hair, plan.painted.beard, ...(plan.hatted ? ['base'] : [])].flatMap(name => files.get(name)?.shade ?? []),
    sleeves: files.get(`outfit-${look.outfit}`)?.shade,
  };
}
