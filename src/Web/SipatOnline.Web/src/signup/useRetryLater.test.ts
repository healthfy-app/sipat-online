import { afterEach, describe, expect, it, vi } from 'vitest';
import { RETRY, retryLater } from './useRetryLater';

describe('retryLater', () => {
  afterEach(() => { vi.useRealTimers(); vi.restoreAllMocks(); });

  it('reads once more a few seconds later, and a hidden page only when it is back', () => {
    vi.useFakeTimers();
    const hidden = vi.spyOn(document, 'hidden', 'get').mockReturnValue(true);
    const read = vi.fn();

    retryLater(read);
    vi.advanceTimersByTime(RETRY * 3);
    expect(read).not.toHaveBeenCalled();

    hidden.mockReturnValue(false);
    document.dispatchEvent(new Event('visibilitychange'));
    document.dispatchEvent(new Event('visibilitychange'));
    expect(read).toHaveBeenCalledTimes(1);
  });
});
