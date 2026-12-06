import { describe, expect, it } from 'vitest';
import { captionSize, cueText } from '../../src/react/CaptionLine';

describe('the subtitles the player draws', () => {
  it('shows what a cue says without the marks of the file', () => {
    expect(cueText('<v Luciano>Olá, eu sou o <i>Luciano</i> Manga,\nsou um mentor.</v>')).toBe('Olá, eu sou o Luciano Manga,\nsou um mentor.');
    expect(cueText('Saúde &amp; segurança')).toBe('Saúde & segurança');
  });

  it('sizes the letters to the picture, within what is readable', () => {
    expect(captionSize(320)).toBe(15);
    expect(captionSize(1280)).toBe(36);
    expect(captionSize(3840)).toBe(44);
  });
});
