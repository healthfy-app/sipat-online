import { describe, expect, it, vi } from 'vitest';
import { signPace } from '../../src/core/signs';
import { cues, stillLoading, standing, mount, prepareSigningTests } from './useSigningScene';

prepareSigningTests();

describe('the avatar signing a video', () => {
  it('hands each sentence a little before it is spoken', () => {
    const { orders, run } = mount();
    run(8.6);
    expect(orders('playNow')).toEqual([]);
    run(0.4);
    expect(orders('playNow')).toEqual(['USAR CAPACETE']);
  });

  it('signs at one speed from beginning to end', () => {
    const { orders, run, says } = mount();
    // each sentence is finished three seconds after it was handed, in time for the next
    for (let sentence = 0; sentence < 3; sentence++) {
      run(sentence === 0 ? 12 : 3);
      says('counter_gloss', [2, 2]);
    }
    run(25);
    expect(orders('playNow')).toEqual(cues.map(cue => cue.text));
    expect(orders('setSlider')).toEqual([signPace]);
  });

  it('finishes a sentence before taking another, and leaves out the one it has no time for', () => {
    const { orders, run, says } = mount();
    run(9);
    run(6.5);
    // the second sentence has been spoken for two seconds, and the avatar is still on the first
    expect(orders('playNow')).toEqual(['USAR CAPACETE']);
    says('counter_gloss', [1, 2]);
    expect(orders('playNow')).toEqual(['USAR CAPACETE']);
    says('counter_gloss', [2, 2]);
    says('on_playing_state_change', standing);
    // too late for the second one: the avatar goes to the third, whose time is now
    expect(orders('playNow')).toEqual(['USAR CAPACETE', 'PEDIR AJUDA']);
    expect(orders('stopAll')).toEqual([]);
  });

  it('does not take what the avatar says as it starts a sentence for the end of it', () => {
    const { orders, run, says } = mount();
    run(9);
    says('counter_gloss', [0, 0]);
    says('on_playing_state_change', standing);
    says('on_playing_state_change', stillLoading);
    run(5);
    expect(orders('playNow')).toEqual(['USAR CAPACETE']);
  });

  it('stops and goes with the video, and finishes the last sentence when the video ends', () => {
    const { orders, pause, play, run } = mount();
    run(9);
    pause();
    expect(orders('setPauseState')).toEqual([1]);
    run(60);
    expect(orders('playNow')).toEqual(['USAR CAPACETE']);
    play();
    expect(orders('setPauseState')).toEqual([1, 0]);
    pause(true);
    expect(orders('setPauseState')).toEqual([1, 0]);
  });

  it('drops the sentence when the participant jumps, and takes the one of the new place', () => {
    const { jump, orders, run } = mount();
    run(9);
    jump(39);
    expect(orders('stopAll')).toHaveLength(1);
    run(0.1);
    expect(orders('playNow')).toEqual(['USAR CAPACETE', 'OBRIGADO']);
  });

  it('does not wait forever for an avatar that stopped answering', () => {
    const { orders, run } = mount();
    run(9);
    // twenty seconds without a sign finished: the sentences of that time were lost, the next one goes
    run(19);
    expect(orders('playNow')).toEqual(['USAR CAPACETE']);
    run(11);
    expect(orders('playNow')).toEqual(['USAR CAPACETE', 'OBRIGADO']);
  });

  it('hands nothing while the page is out of view, and drops what the video left behind', () => {
    const { orders, run, view } = mount();
    run(9);
    view(true);
    run(30);
    expect(orders('playNow')).toEqual(['USAR CAPACETE']);
    view(false);
    expect(orders('stopAll')).toHaveLength(1);
    expect(orders('playNow')).toEqual(['USAR CAPACETE', 'OBRIGADO']);
  });

  it('fetches ahead the signs that exist, and none for a word the avatar will spell', async () => {
    vi.useRealTimers();
    mount({ known: new Set(['USAR', 'CAPACETE', 'OLHAR', 'PEDIR', 'AJUDA', 'OBRIGADO']), ready: false });
    await vi.waitFor(() => expect(fetch).toHaveBeenCalledTimes(6));
    expect(vi.mocked(fetch).mock.calls.map(([url]) => url)).toEqual(
      ['USAR', 'CAPACETE', 'OLHAR', 'PEDIR', 'AJUDA', 'OBRIGADO'].map(name => `/libras/sinais/${name}`));
  });
});
