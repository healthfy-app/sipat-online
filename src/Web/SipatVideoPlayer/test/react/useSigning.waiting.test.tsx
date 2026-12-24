import { describe, expect, it } from 'vitest';
import { cleanup } from '@testing-library/react';
import { signPace } from '../../src/core/signs';
import { cues, mount, prepareSigningTests } from './useSigningScene';

prepareSigningTests();

describe('the video waiting for the avatar', () => {
  /** The avatar finishes the sentence it has. */
  const finishes = (says: ReturnType<typeof mount>['says']) => says('counter_gloss', [2, 2]);

  it('stops as a sentence ends until the avatar has finished it, and goes on as the avatar begins the next', () => {
    const { box, now, orders, run, says } = mount({ waits: true });
    run(12.7);
    expect(now.rate).toBe(1);
    run(3);
    // the first sentence ends at 13: the video stood there, inside it, and the second was not handed
    expect(now.rate).toBe(0);
    expect(now.time).toBeGreaterThan(12.85);
    expect(now.time).toBeLessThan(13.05);
    expect(box().waiting).toBe(true);
    expect(orders('playNow')).toEqual(['USAR CAPACETE']);
    finishes(says);
    expect(orders('playNow')).toEqual(['USAR CAPACETE', 'OLHAR ESCADA']);
    // the second is spoken half a second from here and the avatar takes 1.23 s to begin: the video stays 0.7 s more
    run(0.5);
    expect(now.rate).toBe(0);
    run(0.4);
    expect(now.rate).toBe(1);
    expect(box().waiting).toBe(false);
  });

  it('signs every sentence, in order, however long the avatar takes', () => {
    const { orders, run, says } = mount({ waits: true });
    for (let sentence = 0; sentence < cues.length; sentence++) {
      run(30);
      finishes(says);
    }
    run(5);
    expect(orders('playNow')).toEqual(cues.map(cue => cue.text));
    expect(orders('stopAll')).toEqual([]);
  });

  it('does not stop when the avatar is free in time', () => {
    const { now, orders, run, says } = mount({ waits: true });
    run(9.5);
    finishes(says);
    run(3);
    expect(orders('playNow')).toEqual(['USAR CAPACETE', 'OLHAR ESCADA']);
    expect(now.time).toBeCloseTo(12.5);
  });

  it('waits for the avatar to come up, and no longer once it is given up on', () => {
    const { change, now, orders, run } = mount({ waits: true, ready: false, coming: true });
    run(12);
    // the first sentence is spoken at 10 and the avatar takes 1.23 s to begin
    expect(now.rate).toBe(0);
    expect(now.time).toBeCloseTo(8.8, 1);
    expect(orders('playNow')).toEqual([]);
    change({ coming: false });
    expect(now.rate).toBe(1);
    run(1);
    expect(now.time).toBeCloseTo(9.8, 1);
  });

  it('hands the first sentence as soon as the avatar is up', () => {
    const { change, now, orders, run } = mount({ waits: true, ready: false, coming: true });
    run(12);
    change({ ready: true, coming: false });
    expect(orders('playNow')).toEqual(['USAR CAPACETE']);
    run(0.3);
    expect(now.rate).toBe(1);
  });

  it('waits while it is not known yet what is said when', () => {
    const { change, now, run } = mount({ waits: true, ready: false, coming: true, cues: null });
    run(2);
    expect(now.rate).toBe(0);
    expect(now.time).toBe(0);
    change({ cues });
    run(2);
    expect(now.rate).toBe(1);
  });

  it('lets the video go by itself out of view', () => {
    const { now, run, view } = mount({ waits: true });
    run(15);
    expect(now.rate).toBe(0);
    view(true);
    expect(now.rate).toBe(1);
    run(3);
    expect(now.time).toBeGreaterThan(15.5);
  });

  it('lets the video go on a jump', () => {
    const { jump, now, orders, run } = mount({ waits: true });
    run(15);
    expect(now.rate).toBe(0);
    jump(30);
    expect(now.rate).toBe(1);
    expect(orders('stopAll')).toEqual([undefined]);
  });

  it('lets the video go when the participant says not to wait, without starting the sentence again', () => {
    const { change, now, orders, run } = mount({ waits: true });
    run(15);
    expect(now.rate).toBe(0);
    change({ waits: false });
    run(0.2);
    expect(now.rate).toBe(1);
    expect(orders('playNow')).toEqual(['USAR CAPACETE']);
    expect(orders('stopAll')).toEqual([]);
    expect(orders('setSlider')).toEqual([signPace]);
  });

  it('leaves the video at its speed when the box goes away', () => {
    const { now, run } = mount({ waits: true });
    run(15);
    expect(now.rate).toBe(0);
    cleanup();
    expect(now.rate).toBe(1);
  });

  it('does not end with the avatar in the middle of the last sentence', () => {
    const { now, orders, run, says } = mount({ waits: true });
    // the last sentence is spoken up to the end of the video
    now.duration = 42;
    for (let sentence = 0; sentence < cues.length - 1; sentence++) {
      run(18);
      finishes(says);
    }
    while (now.time < 40) run(1);
    run(5);
    // it was handed at 38.77 and is not finished: the video stood before its end
    expect(orders('playNow')).toEqual(cues.map(cue => cue.text));
    expect(now.rate).toBe(0);
    expect(now.time).toBeGreaterThan(41.5);
    expect(now.time).toBeLessThan(41.75);
    finishes(says);
    expect(now.rate).toBe(1);
  });

  it('ends by itself when the avatar finished the last sentence in time', () => {
    const { now, run, says } = mount({ waits: true });
    now.duration = 43;
    for (let sentence = 0; sentence < cues.length - 1; sentence++) {
      run(18);
      finishes(says);
    }
    while (now.time < 40) run(1);
    finishes(says);
    run(4);
    expect(now.rate).toBe(1);
    expect(now.time).toBeGreaterThan(43);
  });

  it('does not wait forever for sentences that never come', () => {
    const { now, run } = mount({ waits: true, cues: null });
    run(7);
    expect(now.rate).toBe(0);
    run(2);
    expect(now.rate).toBe(1);
    expect(now.time).toBeGreaterThan(0.5);
  });

  it('stays stopped while the video is paused, and goes on waiting after', () => {
    const { now, pause, play, run, says } = mount({ waits: true });
    run(15);
    pause();
    run(5);
    expect(now.rate).toBe(0);
    play();
    finishes(says);
    run(1.5);
    expect(now.rate).toBe(1);
  });
});
