/** A GLB read, and one written: its JSON, its bytes and the numbers its accessors point at. */
import { createHash } from 'node:crypto';
import { readFileSync, writeFileSync } from 'node:fs';

export const BYTE = 5120, UBYTE = 5121, SHORT = 5122, USHORT = 5123, UINT = 5125, FLOAT = 5126;
const width = { [BYTE]: 1, [UBYTE]: 1, [SHORT]: 2, [USHORT]: 2, [UINT]: 4, [FLOAT]: 4 };
const arity = { SCALAR: 1, VEC2: 2, VEC3: 3, VEC4: 4, MAT4: 16 };
export const VERTICES = 34962, INDICES = 34963;
export const sha = bytes => createHash('sha1').update(bytes).digest('hex');

export function readGlb(file) {
  const data = readFileSync(file);
  if (data.readUInt32LE(0) !== 0x46546c67) throw new Error(`${file}: not a GLB`);
  let at = 12, json = null, bin = null;
  while (at < data.length) {
    const length = data.readUInt32LE(at), kind = data.readUInt32LE(at + 4);
    const body = data.subarray(at + 8, at + 8 + length);
    if (kind === 0x4e4f534a) json = JSON.parse(body.toString('utf8'));
    else if (kind === 0x004e4942) bin = body;
    at += 8 + length;
  }
  return { json, bin };
}

/** The values of an accessor, as numbers. */
export function values(glb, index) {
  const accessor = glb.json.accessors[index];
  const view = glb.json.bufferViews[accessor.bufferView];
  const count = arity[accessor.type], size = width[accessor.componentType];
  const stride = view.byteStride ?? count * size;
  const start = (view.byteOffset ?? 0) + (accessor.byteOffset ?? 0);
  const out = new Float64Array(accessor.count * count);
  for (let item = 0; item < accessor.count; item += 1) for (let part = 0; part < count; part += 1) {
    const at = start + item * stride + part * size;
    out[item * count + part] = accessor.componentType === FLOAT ? glb.bin.readFloatLE(at)
      : accessor.componentType === USHORT ? glb.bin.readUInt16LE(at)
        : accessor.componentType === UINT ? glb.bin.readUInt32LE(at)
          : accessor.componentType === SHORT ? glb.bin.readInt16LE(at)
            : accessor.componentType === BYTE ? glb.bin.readInt8(at) : glb.bin.readUInt8(at);
  }
  return out;
}

export const floats = list => { const out = Buffer.alloc(list.length * 4); list.forEach((value, index) => out.writeFloatLE(value, index * 4)); return out; };

/** One file being written: its JSON and the bytes its accessors point at, each on a boundary of four. */
export class Part {
  constructor() {
    this.json = { asset: { version: '2.0', generator: 'SIPAT Online build-buddy-library' }, scene: 0, scenes: [], nodes: [], accessors: [], bufferViews: [], buffers: [] };
    this.chunks = [];
    this.length = 0;
  }

  accessor(bytes, componentType, type, count, extra = {}, view = {}) {
    const pad = (4 - (this.length % 4)) % 4;
    if (pad) { this.chunks.push(Buffer.alloc(pad)); this.length += pad; }
    this.json.bufferViews.push({ buffer: 0, byteOffset: this.length, byteLength: bytes.length, ...view });
    this.chunks.push(bytes);
    this.length += bytes.length;
    this.json.accessors.push({ bufferView: this.json.bufferViews.length - 1, componentType, count, type, ...extra });
    return this.json.accessors.length - 1;
  }

  write(file) {
    const padded = (bytes, fill) => Buffer.concat([bytes, Buffer.alloc((4 - (bytes.length % 4)) % 4, fill)]);
    const bin = padded(Buffer.concat(this.chunks), 0);
    this.json.buffers = [{ byteLength: bin.length }];
    const text = padded(Buffer.from(JSON.stringify(this.json), 'utf8'), 0x20);
    const head = Buffer.alloc(12 + 8);
    head.writeUInt32LE(0x46546c67, 0);
    head.writeUInt32LE(2, 4);
    head.writeUInt32LE(12 + 8 + text.length + 8 + bin.length, 8);
    head.writeUInt32LE(text.length, 12);
    head.writeUInt32LE(0x4e4f534a, 16);
    const middle = Buffer.alloc(8);
    middle.writeUInt32LE(bin.length, 0);
    middle.writeUInt32LE(0x004e4942, 4);
    const whole = Buffer.concat([head, text, middle, bin]);
    writeFileSync(file, whole);
    return whole;
  }
}
