import { act, renderHook, waitFor } from '@testing-library/react';
import { afterEach, expect, it, vi } from 'vitest';
import { useServerPage } from './useServerPage';

type Answer = { items: string[]; totalCount: number };
afterEach(() => localStorage.clear());
const explain = () => 'falhou';

it('does not let an answer that arrives late pass over the one of a newer question', async () => {
  let late: (answer: Answer) => void = () => undefined;
  const slow = vi.fn(() => new Promise<Answer>(resolve => { late = resolve; }));
  const fast = vi.fn(async () => ({ items: ['new'], totalCount: 1 }));
  const { result, rerender } = renderHook(({ read }) => useServerPage<Answer>(read, explain), { initialProps: { read: slow as () => Promise<Answer> } });

  rerender({ read: fast });
  await waitFor(() => expect(result.current.answer?.items).toEqual(['new']));
  await act(async () => late({ items: ['old'], totalCount: 1 }));

  expect(result.current.answer?.items).toEqual(['new']);
});
