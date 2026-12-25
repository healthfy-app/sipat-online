/**
 * The files of the library, read back (scripts/buddy-library/pack.mjs says how they are written). Each is fetched once
 * and stays: the characters on a page share what they have in common.
 */

/** What a piece is made to look like: painted, see-through, an eye; or where the company's logo goes, on cloth or on a white card. */
type PieceKind = 'solid' | 'glass' | 'eye' | 'sticker' | 'card';

export interface Piece {
  name: string;
  kind: PieceKind;
  position: Float32Array;
  normal: Float32Array;
  /** four bytes for each vertex, each group; what each of them says is in shaders.ts */
  paint: Uint8Array;
  finish: Uint8Array;
  tint: Uint8Array;
  grip: Uint8Array;
  index: Uint16Array;
  /** the four bones that pull each vertex, and how much: only of what bends with the body */
  joint?: Uint8Array;
  weight?: Uint8Array;
  /** of the place of a logo: how many times wider than tall */
  aspect?: number;
}

export interface LibraryFile {
  pieces: Piece[];
  /** a byte for each vertex of the skin: how much hair, or beard, is painted there */
  mask?: Uint8Array;
  /** a distance for each direction from the middle of the head, in metres */
  shape?: Float32Array;
}

interface Entry { name: string; kind: PieceKind | 'mask' | 'shape'; vertices: number; corners?: number; pulled?: boolean; aspect?: number }

const addresses = import.meta.glob('./library/*.buddy', { eager: true, query: '?url&no-inline', import: 'default' }) as Record<string, string>;

const unfold = (number: number) => (number & 1 ? -(number + 1) / 2 : number / 2);

/** The numbers of a file, one plane after the other. */
function reader(bytes: Uint8Array) {
  let at = 4 + new DataView(bytes.buffer, bytes.byteOffset).getUint32(0, true);
  const take = (count: number) => { at += count; return bytes.subarray(at - count, at); };
  return {
    take,
    /** each number is how far it is from the one before, in two bytes */
    far(count: number, each: (place: number, value: number) => void) {
      const high = take(count), low = take(count);
      let value = 0;
      for (let place = 0; place < count; place += 1) { value += unfold(high[place] << 8 | low[place]); each(place, value); }
    },
    /** the same in one byte, which goes around */
    near(count: number, into: Uint8Array, start = 0, stride = 1) {
      const plane = take(count);
      let value = 0;
      for (let place = 0; place < count; place += 1) { value = value + plane[place] & 255; into[start + place * stride] = value; }
      return into;
    },
  };
}

function readPiece({ name, kind, vertices, corners = 0, pulled, aspect }: Entry & { kind: PieceKind }, from: ReturnType<typeof reader>): Piece {
  const position = new Float32Array(vertices * 3), normal = new Float32Array(vertices * 3);
  for (let axis = 0; axis < 3; axis += 1) from.far(vertices, (place, value) => { position[place * 3 + axis] = value / 4096; });
  for (let side = 0; side < 2; side += 1) from.far(vertices, (place, value) => { normal[place * 3 + side] = value / 511; });
  for (let at = 0; at < normal.length; at += 3) {
    let x = normal[at], y = normal[at + 1];
    const z = 1 - Math.abs(x) - Math.abs(y);
    if (z < 0) [x, y] = [(1 - Math.abs(y)) * (x < 0 ? -1 : 1), (1 - Math.abs(x)) * (y < 0 ? -1 : 1)];
    const size = Math.hypot(x, y, z) || 1;
    normal[at] = x / size;
    normal[at + 1] = y / size;
    normal[at + 2] = z / size;
  }
  const group = () => { const bytes = new Uint8Array(vertices * 4); for (let part = 0; part < 4; part += 1) from.near(vertices, bytes, part, 4); return bytes; };
  const [paint, finish, tint, grip] = [group(), group(), group(), group()];
  const index = new Uint16Array(corners), high = from.take(corners), low = from.take(corners);
  let next = 0;
  for (let at = 0; at < corners; at += 1) { const behind = high[at] << 8 | low[at]; index[at] = next - behind; if (!behind) next += 1; }
  const piece: Piece = { name, kind, position, normal, paint, finish, tint, grip, index, aspect };
  if (!pulled) return piece;
  const joint = new Uint8Array(vertices * 4), weight = new Uint8Array(vertices * 4);
  for (let slot = 0; slot < 4; slot += 1) {
    from.take(vertices).forEach((bone, place) => { joint[place * 4 + slot] = bone; });
    from.near(vertices, weight, slot, 4);
  }
  return { ...piece, joint, weight };
}

export function readLibraryFile(data: ArrayBuffer): LibraryFile {
  const bytes = new Uint8Array(data);
  const contents = JSON.parse(new TextDecoder().decode(bytes.subarray(4, 4 + new DataView(data).getUint32(0, true)))) as Entry[];
  const from = reader(bytes);
  const file: LibraryFile = { pieces: [] };
  for (const entry of contents) {
    if (entry.kind === 'mask') file.mask = from.near(entry.vertices, new Uint8Array(entry.vertices));
    else if (entry.kind === 'shape') {
      const shape = new Float32Array(entry.vertices);
      from.far(entry.vertices, (place, value) => { shape[place] = value / 16384; });
      file.shape = shape;
    } else file.pieces.push(readPiece({ ...entry, kind: entry.kind }, from));
  }
  return file;
}

const files = new Map<string, Promise<LibraryFile>>();

/** A file of the library by its name; asked for again if it did not come. */
export function libraryFile(name: string): Promise<LibraryFile> {
  const known = files.get(name);
  if (known) return known;
  const address = addresses[`./library/${name}.buddy`];
  const coming = fetch(address ?? name).then(async response => {
    if (!address || !response.ok) throw new Error(`The library has no ${name}.`);
    return readLibraryFile(await response.arrayBuffer());
  });
  files.set(name, coming);
  coming.catch(() => files.delete(name));
  return coming;
}
