import { act, renderHook } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { useShownSelection } from './useShownSelection';

describe('useShownSelection', () => {
  it('keeps only what is on screen, and forgets when the list on screen is another one', () => {
    const { result, rerender } = renderHook(({ ids, page }) => useShownSelection(ids, [page]), { initialProps: { ids: ['a', 'b'], page: 0 } });
    act(() => result.current.setSelected(new Set(['a', 'b'])));

    rerender({ ids: ['b'], page: 0 });
    expect([...result.current.selected]).toEqual(['b']);

    rerender({ ids: ['c'], page: 1 });
    rerender({ ids: ['a', 'b'], page: 0 });
    expect([...result.current.selected]).toEqual([]);
  });
});
