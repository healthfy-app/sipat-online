import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { sipatBrand } from '@/branding';
import { plainLook } from '../look';
import { takePicture } from './photographer';
import { openStudio, type Studio } from './studio';

vi.mock('../pieces/dress', () => ({ gather: vi.fn().mockResolvedValue({}) }));
vi.mock('./studio', () => ({ openStudio: vi.fn() }));

/** a studio that loses its graphics card at this picture */
function studio(losesAt = Infinity) {
  let taken = 0;
  const close = vi.fn();
  return { close, take: () => (taken += 1) < losesAt, lost: () => taken >= losesAt } as unknown as Studio & { close: typeof close };
}
/** some pictures asked for at once: what each of them was told, and how to give up on one */
function pictures(count: number) {
  const told: (boolean | null)[] = Array.from({ length: count }, () => null);
  const giveUp = told.map((_, at) => takePicture({
    look: plainLook, brand: sipatBrand, shot: { turn: 0, middle: [0, 0, 0], tall: 1 }, canvas: document.createElement('canvas'),
    done(taken) { told[at] = taken; },
  }));
  return { told, giveUp };
}

describe('the pictures of the characters', () => {
  beforeEach(() => { vi.useFakeTimers(); vi.mocked(openStudio).mockReset(); });
  // nobody asks for more, and the studio is put away: each test starts without one
  afterEach(async () => { await vi.advanceTimersByTimeAsync(30_000); vi.useRealTimers(); });

  it('are taken in one studio, that is put away when nobody has asked for more in a while', async () => {
    const only = studio();
    vi.mocked(openStudio).mockResolvedValue(only);
    const { told, giveUp } = pictures(3);
    giveUp[1]();
    await vi.advanceTimersByTimeAsync(10_000);
    expect(told).toEqual([true, null, true]);
    expect([vi.mocked(openStudio).mock.calls.length, only.close.mock.calls.length]).toEqual([1, 0]);
    await vi.advanceTimersByTimeAsync(20_000);
    expect(only.close).toHaveBeenCalledOnce();
  });

  it('go on in another studio when the browser takes the graphics card away in the middle of them', async () => {
    const first = studio(2);
    vi.mocked(openStudio).mockResolvedValueOnce(first).mockResolvedValueOnce(studio());
    const { told } = pictures(3);
    await vi.advanceTimersByTimeAsync(1_000);
    expect(told).toEqual([true, true, true]);
    expect(first.close).toHaveBeenCalledOnce();
  });

  it('that the device does not take are all told so', async () => {
    vi.spyOn(console, 'warn').mockImplementation(() => {});
    vi.mocked(openStudio).mockRejectedValue(new Error('sem placa de vídeo'));
    const { told } = pictures(3);
    await vi.advanceTimersByTimeAsync(1_000);
    expect(told).toEqual([false, false, false]);
  });
});
