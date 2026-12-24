import { describe, expect, it } from 'vitest';
import { mount, prepareSigningTests } from './useSigningScene';

prepareSigningTests();

describe('a browser that does not stop the video as asked', () => {
  it('is not asked again when it refuses the speed', () => {
    const { box, now, orders, run, says, video } = mount({ waits: true });
    Object.defineProperty(video, 'playbackRate', { configurable: true, get: () => now.rate, set: (rate: number) => { now.rate = Math.max(rate, 0.25); } });
    run(15);
    expect(box().canWait).toBe(false);
    expect(box().waiting).toBe(false);
    // the avatar goes on with what it has time for
    says('counter_gloss', [2, 2]);
    run(5);
    expect(orders('playNow')).toEqual(['USAR CAPACETE', 'OLHAR ESCADA']);
    // and the next video does not try
    expect(mount({ waits: true }).box().canWait).toBe(false);
  });

  it('is not asked again when the video goes on at speed 0', () => {
    const { box, now, run } = mount({ waits: true });
    now.slips = true;
    run(15);
    expect(box().canWait).toBe(false);
    expect(now.rate).toBe(1);
  });

  it('is started again by hand when the video does not go on after the wait', () => {
    const { box, now, run, says, video } = mount({ waits: true });
    run(15);
    // from here on the video does not move, whatever its speed says
    now.stuck = true;
    says('counter_gloss', [2, 2]);
    run(1);
    expect(now.rate).toBe(1);
    run(2.5);
    expect(video.pause).toHaveBeenCalledTimes(1);
    expect(video.play).toHaveBeenCalledTimes(1);
    expect(box().canWait).toBe(false);
  });

  it('is not taken for one when the participant pauses as the wait ends', () => {
    const { box, pause, play, run, says, video } = mount({ waits: true });
    run(15);
    says('counter_gloss', [2, 2]);
    run(0.8);
    // let go at this very moment, and paused before it moved
    pause();
    run(5);
    play();
    run(1);
    expect(video.pause).not.toHaveBeenCalled();
    expect(box().canWait).toBe(true);
  });

  it('is left alone when the video goes on as it should', () => {
    const { box, run, says, video } = mount({ waits: true });
    run(15);
    says('counter_gloss', [2, 2]);
    run(4);
    expect(video.pause).not.toHaveBeenCalled();
    expect(box().canWait).toBe(true);
  });
});
