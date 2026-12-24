import { describe, expect, it } from 'vitest';
import type { DrawTraining } from '@/api';
import { drawMoment } from './drawWords';

describe('drawMoment', () => {
  // the training ends at the UTC midnight after its last day, 07/12
  const training = { endsAt: '2026-12-08T00:00:00Z', draws: [] } as unknown as DrawTraining;
  it('counts the days of Brasília, wherever it is opened', () => {
    expect(drawMoment([training], new Date('2026-12-07T23:00:00-03:00'))?.kind).toBe('today');
    expect(drawMoment([training], new Date('2026-12-08T00:30:00-03:00'))?.kind).toBe('due');
  });
});
