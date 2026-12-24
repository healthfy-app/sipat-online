import { renderHook } from '@testing-library/react';
import { afterEach, beforeEach, expect, it, vi } from 'vitest';
import { useWhileSeen } from './useWhileSeen';

let hidden = false;
const turnTo = (seen: boolean) => { hidden = !seen; document.dispatchEvent(new Event('visibilitychange')); };

beforeEach(() => {
  hidden = false;
  vi.useFakeTimers();
  vi.spyOn(document, 'hidden', 'get').mockImplementation(() => hidden);
});
afterEach(() => { vi.useRealTimers(); vi.restoreAllMocks(); });

it('works from time to time while the tab is seen, and at once when it is seen again', () => {
  const work = vi.fn();
  renderHook(() => useWhileSeen(work, 1_000));
  expect(work).not.toHaveBeenCalled();
  vi.advanceTimersByTime(2_000);
  expect(work).toHaveBeenCalledTimes(2);

  turnTo(false);
  vi.advanceTimersByTime(5_000);
  expect(work).toHaveBeenCalledTimes(2);
  turnTo(true);
  expect(work).toHaveBeenCalledTimes(3);
});

it('does the work of the last render, and stops when there is nothing to follow', () => {
  const first = vi.fn();
  const second = vi.fn();
  const { rerender } = renderHook(({ work, every }: { work: () => void; every: number | null }) => useWhileSeen(work, every),
    { initialProps: { work: first, every: 1_000 as number | null } });
  rerender({ work: second, every: 1_000 });
  vi.advanceTimersByTime(1_000);
  expect(first).not.toHaveBeenCalled();
  expect(second).toHaveBeenCalledTimes(1);

  rerender({ work: second, every: null });
  vi.advanceTimersByTime(5_000);
  turnTo(true);
  expect(second).toHaveBeenCalledTimes(1);
});
