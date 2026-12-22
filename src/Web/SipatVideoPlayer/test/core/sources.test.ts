import { describe, expect, it } from 'vitest';
import { LIGHTER_MS, readLighter, rememberLighter } from '../../src/core/lighter';
import { availableQualities, chooseSource, createDowngradeWatch, lighterForServer, lowerQuality, readQualityPreference, saveQualityPreference, type VideoSource } from '../../src/core/sources';

const both: VideoSource[] = [{ src: '/720.mp4', quality: '720p' }, { src: '/480.mp4', quality: '480p' }];
const denied = () => { throw new Error('denied'); };
const throwing = { getItem: denied, setItem: denied, removeItem: denied };

describe('chooseSource', () => {
  it('keeps the only source', () => {
    const only = [{ src: '/a.mp4' }];
    expect(chooseSource(only, '480p', { effectiveType: '2g' })).toBe(only[0]);
  });

  it('uses the saved preference when that quality exists', () => {
    expect(chooseSource(both, '480p', { effectiveType: '4g', downlink: 10 }).src).toBe('/480.mp4');
    expect(chooseSource(both, '720p', { effectiveType: '2g' }).src).toBe('/720.mp4');
    expect(chooseSource([both[0], { src: '/x.mp4' }], '480p', null).src).toBe('/720.mp4');
  });

  it('starts in 480p on 2g, 3g or less than 2 Mbps', () => {
    expect(chooseSource(both, 'auto', { effectiveType: '3g' }).src).toBe('/480.mp4');
    expect(chooseSource(both, 'auto', { effectiveType: 'slow-2g' }).src).toBe('/480.mp4');
    expect(chooseSource(both, 'auto', { effectiveType: '4g', downlink: 1.5 }).src).toBe('/480.mp4');
    expect(chooseSource(both, 'auto', { effectiveType: '4g', downlink: 10 }).src).toBe('/720.mp4');
  });

  it('starts in 720p without connection information', () => {
    expect(chooseSource(both, 'auto', null).src).toBe('/720.mp4');
  });

  it('falls back to the first source when the chosen quality is missing', () => {
    const odd = [{ src: '/a.mp4' }, { src: '/b.mp4' }];
    expect(chooseSource(odd, 'auto', null).src).toBe('/a.mp4');
  });
});

describe('a video in 1080p and 720p (new uploads)', () => {
  const full: VideoSource[] = [{ src: '/1080.mp4', quality: '1080p' }, { src: '/720.mp4', quality: '720p' }];

  it('starts in 1080p on a fast network and without connection information (iPhone)', () => {
    expect(chooseSource(full, 'auto', { effectiveType: '4g', downlink: 10 }).src).toBe('/1080.mp4');
    expect(chooseSource(full, 'auto', null).src).toBe('/1080.mp4');
  });

  it('starts in 720p from 2 to 5 Mbps and on a slow network, the lowest it has', () => {
    expect(chooseSource(full, 'auto', { effectiveType: '4g', downlink: 3 }).src).toBe('/720.mp4');
    expect(chooseSource(full, 'auto', { effectiveType: '3g' }).src).toBe('/720.mp4');
  });

  it('keeps a saved 480p choice possible only where the video has it', () => {
    expect(chooseSource(full, '480p', { effectiveType: '4g', downlink: 10 }).src).toBe('/1080.mp4');
    expect(chooseSource(full, '1080p', { effectiveType: '2g' }).src).toBe('/1080.mp4');
  });

  it('lists and steps down through the versions it has', () => {
    expect(availableQualities(full)).toEqual(['1080p', '720p']);
    expect(lowerQuality(full, '1080p')).toBe('720p');
    expect(lowerQuality(full, '720p')).toBeNull();
    expect(lowerQuality(both, '720p')).toBe('480p');
  });

  it('steps down once from each version, never below the bottom one', () => {
    const watch = createDowngradeWatch({ bottom: '720p' });
    expect(watch.recordStall(0, '1080p')).toBe(false);
    expect(watch.recordStall(1_000, '1080p')).toBe(true);
    expect(watch.recordStall(2_000, '720p')).toBe(false);
    expect(watch.recordStall(3_000, '720p')).toBe(false);
  });

  it('goes from 1080p to 720p to 480p when a video has all three', () => {
    const watch = createDowngradeWatch();
    expect(watch.recordStall(0, '1080p')).toBe(false);
    expect(watch.recordStall(1_000, '1080p')).toBe(true);
    expect(watch.recordStall(2_000, '720p')).toBe(false);
    expect(watch.recordStall(3_000, '720p')).toBe(true);
    expect(watch.recordStall(4_000, '480p')).toBe(false);
    expect(watch.recordStall(5_000, '480p')).toBe(false);
  });
});

describe('through our server', () => {
  const made: VideoSource[] = [{ src: '/1080.mp4', quality: '1080p' }, { src: '/720.mp4', quality: '720p' }];
  const all: VideoSource[] = [...made, { src: '/480.mp4', quality: '480p' }];

  it('starts in 720p where it would start in 1080p: every byte crosses our server, and the 1080p is twice the bytes', () => {
    expect(chooseSource(made, 'auto', null, 'server').quality).toBe('720p');
    expect(chooseSource(made, 'auto', { effectiveType: '4g', downlink: 50 }, 'server').quality).toBe('720p');
    // straight from the storage nothing changes
    expect(chooseSource(made, 'auto', null).quality).toBe('1080p');
    expect(chooseSource(made, 'auto', null, 'storage').quality).toBe('1080p');
  });

  it('still starts lower on a slow network, and gives the viewer the version they picked', () => {
    expect(chooseSource(all, 'auto', { effectiveType: '3g' }, 'server').quality).toBe('480p');
    expect(chooseSource(made, '1080p', null, 'server').quality).toBe('1080p');
    expect(chooseSource(all, '480p', null, 'server').quality).toBe('480p');
  });

  it('a video with one version is that version', () => {
    const only = [{ src: '/a.mp4' }];
    expect(chooseSource(only, 'auto', null, 'server')).toBe(only[0]);
  });

  it('offers the 720p in place of the 1080p only when the quality is left to the player', () => {
    expect(lighterForServer(made, '1080p', 'auto')).toBe('720p');
    expect(lighterForServer(made, '1080p', '1080p')).toBeNull();
    expect(lighterForServer(made, '720p', 'auto')).toBeNull();
    expect(lighterForServer(all, '480p', 'auto')).toBeNull();
    expect(lighterForServer([{ src: '/1080.mp4', quality: '1080p' }], '1080p', 'auto')).toBeNull();
    expect(lighterForServer(made, undefined, 'auto')).toBeNull();
  });
});

describe('what the tab learned about the connection', () => {
  const all: VideoSource[] = [{ src: '/1080.mp4', quality: '1080p' }, { src: '/720.mp4', quality: '720p' }, { src: '/480.mp4', quality: '480p' }];

  it('starts at most where the last video ended, and lower if the connection asks', () => {
    expect(chooseSource(all, 'auto', null, 'storage', '720p').quality).toBe('720p');
    expect(chooseSource(all, 'auto', null, 'storage', '480p').quality).toBe('480p');
    expect(chooseSource(all, 'auto', { effectiveType: '3g' }, 'storage', '720p').quality).toBe('480p');
    // a video without that version plays the lowest it has, and the viewer's own choice still wins
    expect(chooseSource(all.slice(0, 2), 'auto', null, 'storage', '480p').quality).toBe('720p');
    expect(chooseSource(all, '1080p', null, 'storage', '480p').quality).toBe('1080p');
  });

  it('starts in the lightest version on a phone saving data', () => {
    expect(chooseSource(all, 'auto', { effectiveType: '4g', downlink: 10, saveData: true }).quality).toBe('480p');
  });

  it('forgets it after a while, and works without sessionStorage', () => {
    rememberLighter('480p', 1_000, throwing);
    expect(readLighter(1_000 + LIGHTER_MS - 1, throwing)).toBe('480p');
    expect(readLighter(1_000 + LIGHTER_MS, throwing)).toBeNull();
  });

  it('takes the lightest version to the server when the storage answers and the file still does not come', () => {
    expect(lighterForServer(all, '1080p', 'auto', true)).toBe('480p');
    expect(lighterForServer(all, '480p', 'auto', true)).toBeNull();
    expect(lighterForServer(all, '720p', '720p', true)).toBeNull();
  });
});

describe('quality preference', () => {
  it('falls back to automatic when storage throws', () => {
    expect(readQualityPreference(throwing)).toBe('auto');
    expect(() => saveQualityPreference('480p', throwing)).not.toThrow();
  });

  it('reads back what was saved and ignores strange values', () => {
    let value: string | null = null;
    const storage = { getItem: () => value, setItem: (_: string, next: string) => { value = next; } };
    saveQualityPreference('480p', storage);
    expect(readQualityPreference(storage)).toBe('480p');
    value = 'hd';
    expect(readQualityPreference(storage)).toBe('auto');
  });
});

describe('createDowngradeWatch', () => {
  it('steps down after two stalls within 60 seconds, once', () => {
    const watch = createDowngradeWatch();
    expect(watch.recordStall(0, '720p')).toBe(false);
    expect(watch.recordStall(59_000, '720p')).toBe(true);
    expect(watch.recordStall(60_000, '720p')).toBe(false);
    expect(watch.recordStall(61_000, '720p')).toBe(false);
  });

  it('ignores stalls further apart than 60 seconds', () => {
    const watch = createDowngradeWatch();
    expect(watch.recordStall(0, '720p')).toBe(false);
    expect(watch.recordStall(61_000, '720p')).toBe(false);
  });

  it('only counts stalls in 720p', () => {
    const watch = createDowngradeWatch();
    expect(watch.recordStall(0, '480p')).toBe(false);
    expect(watch.recordStall(1_000, '480p')).toBe(false);
    expect(watch.recordStall(2_000, undefined)).toBe(false);
  });
});
