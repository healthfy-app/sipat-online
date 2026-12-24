import { renderHook } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { useLastMoment } from './useLastMoment';

describe('useLastMoment', () => {
  it('does right away what was waiting when the game is closed', () => {
    const act = vi.fn();
    const { result, unmount } = renderHook(() => useLastMoment());
    result.current(act, 10_000);
    unmount();
    expect(act).toHaveBeenCalledOnce();
  });
});
