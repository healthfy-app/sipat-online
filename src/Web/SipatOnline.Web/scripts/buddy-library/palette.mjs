/** The palette: a PNG read, made smaller and written again. */
import { deflateSync, inflateSync } from 'node:zlib';

const crcTable = Array.from({ length: 256 }, (_, n) => { let c = n; for (let k = 0; k < 8; k += 1) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; return c >>> 0; });
const crc = bytes => { let c = 0xffffffff; for (const byte of bytes) c = crcTable[(c ^ byte) & 255] ^ (c >>> 8); return (c ^ 0xffffffff) >>> 0; };

export function decodePng(data) {
  let at = 8, wide = 0, tall = 0, depth = 0, type = 0, interlace = 0;
  const packed = [];
  while (at < data.length) {
    const size = data.readUInt32BE(at);
    const name = data.toString('latin1', at + 4, at + 8);
    const body = data.subarray(at + 8, at + 8 + size);
    if (name === 'IHDR') { wide = body.readUInt32BE(0); tall = body.readUInt32BE(4); depth = body[8]; type = body[9]; interlace = body[12]; }
    if (name === 'IDAT') packed.push(body);
    at += 12 + size;
  }
  const channels = { 2: 3, 6: 4 }[type];
  if (depth !== 8 || !channels || interlace) throw new Error(`a PNG this script does not read: depth ${depth}, type ${type}`);
  const raw = inflateSync(Buffer.concat(packed));
  const stride = wide * channels;
  const rows = Buffer.alloc(tall * stride);
  for (let y = 0; y < tall; y += 1) {
    const filter = raw[y * (stride + 1)];
    for (let x = 0; x < stride; x += 1) {
      const left = x >= channels ? rows[y * stride + x - channels] : 0;
      const up = y ? rows[(y - 1) * stride + x] : 0;
      const corner = x >= channels && y ? rows[(y - 1) * stride + x - channels] : 0;
      let value = raw[y * (stride + 1) + 1 + x];
      if (filter === 1) value += left;
      else if (filter === 2) value += up;
      else if (filter === 3) value += (left + up) >> 1;
      else if (filter === 4) { const guess = left + up - corner; const a = Math.abs(guess - left), b = Math.abs(guess - up), c = Math.abs(guess - corner); value += a <= b && a <= c ? left : b <= c ? up : corner; }
      rows[y * stride + x] = value & 255;
    }
  }
  // colours only: the palette has nothing see-through
  const rgb = Buffer.alloc(wide * tall * 3);
  for (let pixel = 0; pixel < wide * tall; pixel += 1) rows.copy(rgb, pixel * 3, pixel * channels, pixel * channels + 3);
  return { wide, tall, rgb };
}

export function encodePng({ wide, tall, rgb }) {
  const stride = wide * 3;
  const raw = Buffer.alloc(tall * (stride + 1));
  for (let y = 0; y < tall; y += 1) {
    // each row as its difference from the one above: the cells are gradients that run down
    raw[y * (stride + 1)] = y ? 2 : 0;
    for (let x = 0; x < stride; x += 1) raw[y * (stride + 1) + 1 + x] = (rgb[y * stride + x] - (y ? rgb[(y - 1) * stride + x] : 0)) & 255;
  }
  const chunk = (name, body) => {
    const out = Buffer.alloc(12 + body.length);
    out.writeUInt32BE(body.length, 0);
    out.write(name, 4, 'latin1');
    body.copy(out, 8);
    out.writeUInt32BE(crc(out.subarray(4, 8 + body.length)), 8 + body.length);
    return out;
  };
  const header = Buffer.alloc(13);
  header.writeUInt32BE(wide, 0);
  header.writeUInt32BE(tall, 4);
  header.set([8, 2, 0, 0, 0], 8);
  return Buffer.concat([Buffer.from([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a]), chunk('IHDR', header), chunk('IDAT', deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]);
}

const toLight = Array.from({ length: 256 }, (_, value) => { const c = value / 255; return c <= 0.04045 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4; });
const fromLight = value => Math.round(255 * (value <= 0.0031308 ? value * 12.92 : 1.055 * value ** (1 / 2.4) - 0.055));

/** The picture at `size`, each pixel the average of the light of the ones it stands for. */
export function shrink(image, size) {
  const step = image.wide / size;
  if (!Number.isInteger(step) || image.wide !== image.tall) throw new Error(`a palette of ${image.wide}×${image.tall} does not shrink to ${size}`);
  const rgb = Buffer.alloc(size * size * 3);
  for (let y = 0; y < size; y += 1) for (let x = 0; x < size; x += 1) for (let channel = 0; channel < 3; channel += 1) {
    let light = 0;
    for (let dy = 0; dy < step; dy += 1) for (let dx = 0; dx < step; dx += 1) light += toLight[image.rgb[((y * step + dy) * image.wide + x * step + dx) * 3 + channel]];
    rgb[(y * size + x) * 3 + channel] = fromLight(light / (step * step));
  }
  return { wide: size, tall: size, rgb };
}

/** The colour the screen takes at a point of the picture, between its four nearest pixels. */
export function sample(image, u, v, channel) {
  const x = Math.max(0, Math.min(image.wide - 1, u * image.wide - 0.5)), y = Math.max(0, Math.min(image.tall - 1, v * image.tall - 0.5));
  const x0 = Math.floor(x), y0 = Math.floor(y), x1 = Math.min(image.wide - 1, x0 + 1), y1 = Math.min(image.tall - 1, y0 + 1);
  const at = (px, py) => image.rgb[(py * image.wide + px) * 3 + channel];
  const above = at(x0, y0) + (at(x1, y0) - at(x0, y0)) * (x - x0), below = at(x0, y1) + (at(x1, y1) - at(x0, y1)) * (x - x0);
  return above + (below - above) * (y - y0);
}

export function embeddedPicture(glb) {
  const view = glb.json.bufferViews[glb.json.images[0].bufferView];
  return glb.bin.subarray(view.byteOffset ?? 0, (view.byteOffset ?? 0) + view.byteLength);
}
