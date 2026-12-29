import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { insist } from './insist';

describe('what the network did not bring is asked for again', () => {
  beforeEach(() => { vi.useFakeTimers(); });
  afterEach(() => { vi.useRealTimers(); });

  it('answers with the first try that works', async () => {
    const ask = vi.fn().mockRejectedValueOnce(new Error('sem rede')).mockResolvedValue('veio');
    const answer = insist(ask);
    await vi.runAllTimersAsync();
    await expect(answer).resolves.toBe('veio');
    expect(ask).toHaveBeenCalledTimes(2);
  });

  it('gives up with the last failure, after one try for each wait and one more', async () => {
    const ask = vi.fn().mockRejectedValue(new Error('sem rede'));
    const answer = insist(ask, [10, 20]).catch((reason: Error) => reason.message);
    await vi.advanceTimersByTimeAsync(29);
    expect(ask).toHaveBeenCalledTimes(2);
    await vi.advanceTimersByTimeAsync(1);
    expect(ask).toHaveBeenCalledTimes(3);
    await expect(answer).resolves.toBe('sem rede');
  });
});
