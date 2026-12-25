/**
 * The pieces as Blender exports them: one file with every piece, each zipped by itself (`pecas.bin`), and what there is
 * in it (`tracos.json`). A piece is its positions, its normals, four groups of four bytes for each vertex, its triangles
 * and, when it is clothes, the bones that pull it.
 */
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { gunzipSync } from 'node:zlib';

export function openSource(folder) {
  const { pecas: places, tintas: paints } = JSON.parse(readFileSync(join(folder, 'tracos.json'), 'utf8'));
  const all = readFileSync(join(folder, 'pecas.bin'));
  const bytes = name => {
    const place = places[name];
    if (!place) throw new Error(`${name}: there is no such piece`);
    const open = gunzipSync(all.subarray(place.onde, place.onde + place.tamanho));
    return open.buffer.slice(open.byteOffset, open.byteOffset + open.length);
  };
  return {
    paints,
    names: Object.keys(places),
    has: name => name in places,
    /** one byte for each vertex of the skin: how much hair, or beard, is painted on it */
    mask: name => new Uint8Array(bytes(name)),
    /** in every direction from the middle of the head: how far the skin is, and how much of that is of this shape alone */
    shape(name) {
      const both = new Float32Array(bytes(name));
      return { radius: both.filter((_, at) => at % 2 === 0), apart: both.filter((_, at) => at % 2 === 1) };
    },
    piece(name) {
      const { v: vertices, i: corners } = places[name] ?? {};
      const data = bytes(name);
      const groups = [0, 1, 2, 3].map(group => new Uint8Array(data, vertices * (24 + group * 4), vertices * 4));
      const pulls = vertices * 40 + corners * 4;
      const piece = {
        position: new Float32Array(data, 0, vertices * 3), normal: new Float32Array(data, vertices * 12, vertices * 3),
        paint: groups[0], finish: groups[1], tint: groups[2], grip: groups[3],
        index: Uint32Array.from(new Int32Array(data, vertices * 40, corners)),
      };
      if (data.byteLength > pulls) {
        piece.joint = Uint8Array.from(new Int32Array(data, pulls, vertices * 4));
        piece.weight = new Float32Array(data, pulls + vertices * 16, vertices * 4);
      }
      // the triangles are written for who counts them clockwise; a browser counts them the other way around
      for (let at = 0; at < corners; at += 3) [piece.index[at + 1], piece.index[at + 2]] = [piece.index[at + 2], piece.index[at + 1]];
      return piece;
    },
  };
}
