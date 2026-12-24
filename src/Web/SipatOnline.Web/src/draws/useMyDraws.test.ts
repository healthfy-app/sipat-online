import { renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { useMyDraws } from './useMyDraws';

const { listMyDraws } = vi.hoisted(() => ({ listMyDraws: vi.fn() }));
vi.mock('@/api', () => ({ listMyDraws }));

describe('useMyDraws', () => {
  it('keeps one answer by person, and not a failed one', async () => {
    listMyDraws.mockRejectedValueOnce(new Error('fora do ar')).mockResolvedValueOnce([{ drawId: 'a' }]).mockResolvedValueOnce([{ drawId: 'b' }]);
    const first = renderHook(() => useMyDraws('ana'));
    await waitFor(() => expect(listMyDraws).toHaveBeenCalledTimes(1));
    first.unmount();
    const again = renderHook(() => useMyDraws('ana'));
    await waitFor(() => expect(again.result.current).toEqual([{ drawId: 'a' }]));
    const other = renderHook(() => useMyDraws('bruno'));
    await waitFor(() => expect(other.result.current).toEqual([{ drawId: 'b' }]));
  });
});
