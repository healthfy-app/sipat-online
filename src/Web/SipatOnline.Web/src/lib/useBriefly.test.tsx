import { act, renderHook } from '@testing-library/react';
import { afterEach, beforeEach, expect, it, vi } from 'vitest';
import { useBriefly } from './useBriefly';

beforeEach(() => { vi.useFakeTimers(); });
afterEach(() => { vi.useRealTimers(); });

it('takes back what was said after a while, counted from the last thing said', () => {
  const { result } = renderHook(() => useBriefly('', 1_000));
  act(() => result.current[1]('Salvo.'));
  act(() => { vi.advanceTimersByTime(900); });
  act(() => result.current[1]('Copiado.'));
  act(() => { vi.advanceTimersByTime(900); });
  expect(result.current[0]).toBe('Copiado.');
  act(() => { vi.advanceTimersByTime(100); });
  expect(result.current[0]).toBe('');
});
