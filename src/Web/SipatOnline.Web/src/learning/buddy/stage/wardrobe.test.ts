import { beforeEach, describe, expect, it, vi } from 'vitest';
import { sipatBrand } from '@/branding';
import { plainLook } from '../look';
import { gather, type Dress } from '../pieces/dress';
import { createWardrobe } from './wardrobe';

vi.mock('../pieces/dress', () => ({ gather: vi.fn() }));

/** a look on its way, that comes or fails when the test says */
function coming() {
  let come!: (dress: Dress) => void, fail!: () => void;
  vi.mocked(gather).mockReturnValueOnce(new Promise((resolve, reject) => { come = resolve; fail = () => reject(new Error('sem rede')); }));
  return { come, fail };
}
const named = (name: string) => ({ look: { ...plainLook, hair: name } }) as Dress;

describe('what the character is to wear', () => {
  const onDress = vi.fn(), onNothing = vi.fn();
  beforeEach(() => { vi.resetAllMocks(); vi.spyOn(console, 'warn').mockImplementation(() => {}); });
  const ask = (wardrobe: ReturnType<typeof createWardrobe>) => wardrobe.ask(plainLook, sipatBrand);

  it('is what was asked last, whatever comes first', async () => {
    const wardrobe = createWardrobe({ onDress, onNothing });
    const first = coming(), second = coming();
    const asked = [ask(wardrobe), ask(wardrobe)];
    second.come(named('segundo'));
    first.come(named('primeiro'));
    await Promise.all(asked);
    expect(onDress.mock.calls).toEqual([[named('segundo')]]);
  });

  it('stays what was asked before when the last one does not come', async () => {
    const wardrobe = createWardrobe({ onDress, onNothing });
    const first = coming(), second = coming();
    const asked = [ask(wardrobe), ask(wardrobe)];
    second.fail();
    first.come(named('primeiro'));
    await Promise.all(asked);
    expect(onDress.mock.calls).toEqual([[named('primeiro')]]);
    expect(onNothing).not.toHaveBeenCalled();
  });

  it('says so when nothing came', async () => {
    const wardrobe = createWardrobe({ onDress, onNothing });
    const first = coming();
    const asked = ask(wardrobe);
    first.fail();
    await asked;
    expect(onNothing).toHaveBeenCalledOnce();
    expect(onDress).not.toHaveBeenCalled();
  });
});
