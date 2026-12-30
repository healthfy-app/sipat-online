import { Car, Droplets, Forklift, Glasses, HardHat, Lock, ShieldCheck, StairsArrowUpRight } from 'lucide-react';
import { describe, expect, it } from 'vitest';
import { subjectIcon } from './subjectIcon';

describe('subjectIcon', () => {
  it.each([
    ['Capacete', HardHat],
    ['Protege a cabeça', HardHat],
    ['Óculos de proteção', Glasses],
    ['Responder mensagem ao dirigir a empilhadeira', Forklift],
    ['Cinto de segurança', StairsArrowUpRight],
    ['Dirigir com sono', Car],
    ['Beber água', Droplets],
    ['Bloqueio de energia elétrica', Lock],
  ])('%s', (text, icon) => { expect(subjectIcon(text, ShieldCheck)).toBe(icon); });

  it.each(['Aguardar a vez', 'Trabalhar rapidamente', 'Conversar'])('leaves "%s" with the plain one', text => {
    expect(subjectIcon(text, ShieldCheck)).toBe(ShieldCheck);
  });
});
