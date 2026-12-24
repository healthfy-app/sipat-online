import { describe, expect, it } from 'vitest';
import type { DrawFace } from '@/api';
import { STEPS, momentAt, pace, reelOf, sameMoment, stepEnds, timeLeft } from './drawTimeline';

const urn = (size: number): DrawFace[] => Array.from({ length: size }, (_, index) => ({ personId: `p${index}`, name: `Pessoa ${index}`, unitName: null, picture: null }));

describe('a linha do tempo do sorteio', () => {
  it('passa os rostos cada vez mais devagar e para no ganhador ao fim do giro', () => {
    const ends = stepEnds(6000);
    expect(ends).toHaveLength(STEPS);
    expect(ends.every((end, index) => index === 0 || end > ends[index - 1])).toBe(true);
    expect(ends[1] - ends[0]).toBeLessThan(ends[STEPS - 1] - ends[STEPS - 2]);
    expect(ends[STEPS - 1]).toBeCloseTo(6000, 6);
  });

  it('diz o mesmo momento para o mesmo instante, em qualquer tela', () => {
    const { spin, hold } = pace(3);
    expect(momentAt(-1500, 3)).toEqual({ kind: 'before', left: 1500 });
    expect(momentAt(0, 3)).toEqual({ kind: 'turn', turn: 0, step: 0 });
    expect(momentAt(spin - 1, 3)).toEqual({ kind: 'turn', turn: 0, step: STEPS - 1 });
    expect(momentAt(spin, 3)).toEqual({ kind: 'turn', turn: 0, step: null });
    // quem chega no meio do segundo prêmio está onde os outros estão
    expect(momentAt(spin + hold + spin + 10, 3)).toEqual({ kind: 'turn', turn: 1, step: null });
    expect(momentAt(3 * (spin + hold), 3)).toEqual({ kind: 'over' });
    expect(momentAt(10, 0)).toEqual({ kind: 'over' });
  });

  it('encurta a vez de cada um quando há muitos ganhadores', () => {
    const turn = (winners: number) => pace(winners).spin + pace(winners).hold;
    expect(turn(15)).toBeLessThan(turn(3));
    expect(turn(2)).toBe(14_000);
  });

  it('só muda a tela quando o momento muda', () => {
    expect(sameMoment({ kind: 'before', left: 2900 }, { kind: 'before', left: 2100 })).toBe(true);
    expect(sameMoment({ kind: 'before', left: 2100 }, { kind: 'before', left: 1900 })).toBe(false);
    expect(sameMoment({ kind: 'turn', turn: 1, step: 4 }, { kind: 'turn', turn: 1, step: 4 })).toBe(true);
    expect(sameMoment({ kind: 'turn', turn: 1, step: 4 }, { kind: 'turn', turn: 1, step: null })).toBe(false);
    expect(sameMoment({ kind: 'turn', turn: 1, step: null }, { kind: 'over' })).toBe(false);
  });

  it('passa os mesmos rostos em todas as telas, sem o ganhador e sem repetir em seguida', () => {
    const faces = urn(9);
    const reel = reelOf('draw-1', 2, faces, 'p3');
    expect(reel).toHaveLength(STEPS);
    expect(reelOf('draw-1', 2, [...faces], 'p3')).toEqual(reel);
    expect(reel.some(face => face.personId === 'p3')).toBe(false);
    expect(reel.every((face, index) => index === 0 || face.personId !== reel[index - 1].personId)).toBe(true);
    // outro prêmio, outra ordem
    expect(reelOf('draw-1', 3, faces, 'p3').map(face => face.personId)).not.toEqual(reel.map(face => face.personId));
    expect(reelOf('draw-1', 0, urn(2), 'p0')).toEqual([]);
  });

  it('conta o que falta em dias, horas, minutos e segundos', () => {
    const at = Date.parse('2026-12-18T19:00:00.000Z');
    expect(timeLeft(at, at / 1000 - 3725)).toEqual({ total: 3725, days: 0, hours: 1, minutes: 2, seconds: 5 });
    expect(timeLeft(at, at / 1000 - 2 * 86_400 - 1)).toMatchObject({ days: 2, hours: 0, minutes: 0, seconds: 1 });
    expect(timeLeft(at, at / 1000 + 30).total).toBe(0);
  });
});
