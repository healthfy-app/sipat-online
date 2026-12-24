import { describe, expect, it } from 'vitest';
import type { DrawLive } from '@/api';
import { betterSample, nextLook, sampleOf } from './drawClock';

const at = Date.parse('2026-12-18T19:00:00.000Z');
const draw = (over: Partial<DrawLive>): DrawLive => ({
  id: 'd', sipatEventId: 's', trainingTitle: 'SIPAT', name: 'Sorteio', status: 'Scheduled', mode: 'Company', rule: 'Completed', chances: 'One',
  now: new Date(at).toISOString(), dayNumber: 1, scheduledAt: new Date(at).toISOString(), revealAt: null, people: 0, urnCode: null,
  prizeList: [], winners: [], faces: [], ...over,
});

describe('o relógio do sorteio', () => {
  it('lê a hora do servidor de uma resposta: a resposta levou metade da viagem para chegar', () => {
    // o aparelho está 2 s atrasado, e a viagem levou 200 ms
    expect(sampleOf('2026-12-18T19:00:00.000Z', 200, at - 2000)).toEqual({ offset: 2100, trip: 200 });
  });

  it('fica com a resposta mais rápida, a não ser que o relógio do aparelho tenha mudado', () => {
    const quick = { offset: 2100, trip: 80 };
    expect(betterSample(null, quick)).toBe(quick);
    expect(betterSample(quick, { offset: 2140, trip: 400 })).toBe(quick);
    expect(betterSample({ offset: 2140, trip: 400 }, quick)).toBe(quick);
    const moved = { offset: -58_000, trip: 400 };
    expect(betterSample(quick, moved)).toBe(moved);
  });

  it('pergunta pouco longe da hora, acerta o relógio perto dela e busca o resultado logo depois', () => {
    expect(nextLook(draw({}), at - 3_600_000, 0)).toBe(60_000);
    // a última olhada antes da hora
    expect(nextLook(draw({}), at - 30_000, 0)).toBe(18_000);
    expect(nextLook(draw({}), at - 30_000, 1)).toBe(16_000);
    // depois dela, a próxima já é o resultado, cada tela na sua fração
    expect(nextLook(draw({}), at - 10_000, 0)).toBe(11_200);
    expect(nextLook(draw({}), at - 10_000, 1)).toBe(13_200);
    expect(nextLook(draw({}), at + 5_000, 0)).toBe(2_000);
    expect(nextLook(draw({}), at + 30_000, 0)).toBe(4_000);
    expect(nextLook(draw({}), at + 3_600_000, 0)).toBe(60_000);
  });

  it('para de perguntar quando nada mais muda, e segue o sorteio feito à mão', () => {
    expect(nextLook(draw({ status: 'Published' }), at, 0)).toBeNull();
    expect(nextLook(draw({ status: 'Cancelled' }), at, 0)).toBeNull();
    expect(nextLook(draw({ status: 'Running', scheduledAt: null }), at, 0)).toBe(5_000);
    expect(nextLook(draw({ status: 'Scheduled', scheduledAt: null }), at, 0)).toBe(60_000);
  });
});
