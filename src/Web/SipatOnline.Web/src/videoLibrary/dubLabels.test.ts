import { describe, expect, it } from 'vitest';
import type { VideoDubState } from '@/api';
import { dubTitle, recastChoice } from './dubLabels';

const dub = (changes: Partial<VideoDubState>): VideoDubState =>
  ({ language: 'es', label: 'Español', status: 'Ready', hasAudio: true, error: null, speaker: null, voice: 'each', people: [], ...changes });

describe('the labels of the dub', () => {
  it('says how a ready dub speaks', () => {
    const woman = { number: 1, voice: 'female' as const, speaksAt: 4 };
    expect(dubTitle(dub({ voice: 'male' }))).toBe('Dublagem: pronta, voz masculina');
    expect(dubTitle(dub({ people: [woman] }))).toBe('Dublagem: pronta, voz feminina');
    expect(dubTitle(dub({ people: [woman, { number: 2, voice: 'male', speaksAt: 70 }] }))).toBe('Dublagem: pronta, 2 vozes');
    expect(dubTitle(dub({}))).toBe('Dublagem: pronta, com uma voz só');
    expect(dubTitle(dub({ status: 'Running' }))).toBe('Dublagem: dublando');
  });

  it('offers a person the other voice, with when they first speak', () => {
    expect(recastChoice({ number: 2, voice: 'male', speaksAt: 70.6 }))
      .toEqual({ voice: 'female', label: 'Pessoa 2, fala aos 1:10: trocar para voz feminina' });
  });
});
