import { describe, expect, it, vi } from 'vitest';
import { fitPicture } from './fitPicture';

const file = (type: string, size: number, name = 'capa.png') => new File([new Uint8Array(size)], name, { type, lastModified: 123 });
const sized = (width: number, height: number) => vi.fn(() => Promise.resolve({ width, height, close: vi.fn() }));
const writes = (type: string, size: number) => vi.fn((_picture: unknown, _w: number, _h: number, asked: string) =>
  Promise.resolve(asked === type ? new Blob([new Uint8Array(size)], { type }) : null));

describe('fitPicture', () => {
  it('draws a large cover again at the size it is shown, whole, and names it for what it became', async () => {
    const original = file('image/png', 300_000);
    const encode = writes('image/webp', 60_000);
    const fitted = await fitPicture(original, { decode: sized(4400, 2490), encode });
    expect(encode).toHaveBeenCalledExactlyOnceWith(expect.anything(), 1600, 905, 'image/webp', 0.86);
    expect(fitted).not.toBe(original);
    expect(fitted).toMatchObject({ name: 'capa.webp', type: 'image/webp', size: 60_000, lastModified: 123 });
  });

  it('keeps the proportion of a picture taller than wide', async () => {
    const encode = writes('image/webp', 10);
    await fitPicture(file('image/jpeg', 500_000, 'foto.jpeg'), { decode: sized(2000, 4000), encode, maxSide: 1000 });
    expect(encode).toHaveBeenCalledWith(expect.anything(), 500, 1000, 'image/webp', 0.86);
  });

  it('writes JPEG where the browser cannot write WebP', async () => {
    // Safari answers a WebP request with a PNG
    const encode = vi.fn((_picture: unknown, _w: number, _h: number, asked: string) =>
      Promise.resolve(new Blob([new Uint8Array(asked === 'image/jpeg' ? 90_000 : 400_000)], { type: asked === 'image/jpeg' ? 'image/jpeg' : 'image/png' })));
    const fitted = await fitPicture(file('image/png', 300_000, 'Capa da SIPAT.png'), { decode: sized(4000, 2000), encode });
    expect(encode).toHaveBeenCalledTimes(2);
    expect(fitted).toMatchObject({ name: 'Capa da SIPAT.jpg', type: 'image/jpeg', size: 90_000 });
  });

  it('sends a picture that is already small enough exactly as it was chosen', async () => {
    const original = file('image/png', 300_000);
    const encode = writes('image/webp', 10);
    expect(await fitPicture(original, { decode: sized(1600, 900), encode })).toBe(original);
    expect(await fitPicture(original, { decode: sized(750, 422), encode })).toBe(original);
    expect(encode).not.toHaveBeenCalled();
  });

  it('keeps the original when the smaller one would not be lighter', async () => {
    const original = file('image/png', 50_000);
    expect(await fitPicture(original, { decode: sized(4000, 2000), encode: writes('image/webp', 50_000) })).toBe(original);
  });

  it('leaves alone what it cannot read or draw: the server says what is wrong, if anything', async () => {
    const gif = file('image/gif', 10, 'a.gif');
    const decode = sized(4000, 2000);
    expect(await fitPicture(gif, { decode, encode: writes('image/webp', 1) })).toBe(gif);
    expect(decode).not.toHaveBeenCalled();

    const broken = file('image/png', 10);
    expect(await fitPicture(broken, { decode: () => Promise.reject(new Error('not a picture')), encode: writes('image/webp', 1) })).toBe(broken);
    expect(await fitPicture(broken, { decode: sized(4000, 2000), encode: () => Promise.reject(new Error('no canvas')) })).toBe(broken);
    expect(await fitPicture(broken, { decode: sized(4000, 2000), encode: () => Promise.resolve(null) })).toBe(broken);
    // a browser with no way to read pictures (the tests' own): nothing is touched
    expect(await fitPicture(broken)).toBe(broken);
  });

  it('lets go of the picture it read', async () => {
    const close = vi.fn();
    await fitPicture(file('image/png', 300_000), { decode: () => Promise.resolve({ width: 4000, height: 2000, close }), encode: writes('image/webp', 10) });
    expect(close).toHaveBeenCalledOnce();
  });
});
