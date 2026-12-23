import { afterEach, describe, expect, it, vi } from 'vitest';
import { ApiError } from '@/api/apiError';
import { RETRY, retryLater } from './useRetryLater';

describe('retryLater', () => {
  afterEach(() => { vi.useRealTimers(); vi.restoreAllMocks(); });

  it('reads once more a few seconds later, and a hidden page only when it is back', () => {
    vi.useFakeTimers();
    const hidden = vi.spyOn(document, 'hidden', 'get').mockReturnValue(true);
    const read = vi.fn();

    retryLater(read, new TypeError('sem rede'));
    vi.advanceTimersByTime(RETRY * 3);
    expect(read).not.toHaveBeenCalled();

    hidden.mockReturnValue(false);
    document.dispatchEvent(new Event('visibilitychange'));
    document.dispatchEvent(new Event('visibilitychange'));
    expect(read).toHaveBeenCalledTimes(1);
  });

  it('gives up on a refusal that would come again, not on a server that is failing', () => {
    vi.useFakeTimers();
    const read = vi.fn();
    for (const status of [401, 403, 404]) retryLater(read, new ApiError('não', status));
    vi.advanceTimersByTime(RETRY);
    expect(read).not.toHaveBeenCalled();

    retryLater(read, new ApiError('fora do ar', 503));
    vi.advanceTimersByTime(RETRY);
    expect(read).toHaveBeenCalledTimes(1);
  });
});
