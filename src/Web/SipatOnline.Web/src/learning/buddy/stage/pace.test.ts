import { describe, expect, it, vi } from 'vitest';
import { createPace } from './pace';

const times = (count: number, work: () => void) => { for (let at = 0; at < count; at += 1) work(); };

describe('the pace of the stage', () => {
  it('draws some sixty times a second, on a screen that asks for twice as many too', () => {
    const pace = createPace({ busy: () => false, onBehind: vi.fn() });
    const start = performance.now() + 100;
    pace.due(start);
    const drawn = Array.from({ length: 120 }, (_, at) => pace.due(start + (at + 1) * (1000 / 120))).filter(Boolean);
    expect(drawn).toHaveLength(60);
  });

  it('says that the device is behind after two seconds of late drawings, and starts over', () => {
    const onBehind = vi.fn();
    const pace = createPace({ busy: () => false, onBehind });
    times(39, () => pace.count(50));
    expect(onBehind).not.toHaveBeenCalled();
    times(1, () => pace.count(50));
    expect(onBehind).toHaveBeenCalledOnce();
    times(39, () => pace.count(50));
    expect(onBehind).toHaveBeenCalledOnce();
  });

  it('takes no notice of late drawings while the page is busy with something else', () => {
    const onBehind = vi.fn();
    let busy = true;
    const pace = createPace({ busy: () => busy, onBehind });
    times(200, () => pace.count(50));
    busy = false;
    times(39, () => pace.count(50));
    expect(onBehind).not.toHaveBeenCalled();
  });
});
