import { act, renderHook, waitFor } from '@testing-library/react';
import { useCallback } from 'react';
import { expect, it, vi } from 'vitest';
import { useKeptAnswers } from './useKeptAnswers';

/** A server that answers each day only when the test lets it. */
function server() {
  const waiting = new Map<string, ((answer: { day: string; turn: number }) => void)[]>();
  let turns = 0;
  return {
    read: vi.fn((day: string) => new Promise<{ day: string; turn: number }>(answer => { waiting.set(day, [...(waiting.get(day) ?? []), answer]); })),
    answer: (day: string) => act(async () => { waiting.get(day)?.shift()?.({ day, turn: ++turns }); }),
  };
}

const show = (read: (day: string) => Promise<{ day: string; turn: number }>) =>
  renderHook(({ day }) => useKeptAnswers(day, useCallback(() => read(day), [day])), { initialProps: { day: 'monday' } });

it('leaves the last answer on the screen until the one of the new question comes', async () => {
  const { read, answer } = server();
  const { result, rerender } = show(read);
  expect(result.current).toMatchObject({ answer: null, behind: false });

  await answer('monday');
  expect(result.current).toMatchObject({ answer: { day: 'monday' }, behind: false });

  rerender({ day: 'tuesday' });
  expect(result.current).toMatchObject({ answer: { day: 'monday' }, behind: true });
  await answer('tuesday');
  expect(result.current).toMatchObject({ answer: { day: 'tuesday' }, behind: false });
});

it('shows at once what was already seen, and reads it again', async () => {
  const { read, answer } = server();
  const { result, rerender } = show(read);
  await answer('monday');
  rerender({ day: 'tuesday' });
  await answer('tuesday');

  rerender({ day: 'monday' });
  expect(result.current).toMatchObject({ answer: { day: 'monday', turn: 1 }, behind: false });
  expect(read).toHaveBeenCalledTimes(3);
  await answer('monday');
  expect(result.current.answer).toEqual({ day: 'monday', turn: 3 });
});

it('keeps an answer that comes after the person moved on, and says why a reading failed', async () => {
  const { read, answer } = server();
  const { result, rerender } = show(read);
  rerender({ day: 'tuesday' });
  await answer('monday');
  // the answer of the day that was left is not the one on the screen
  expect(result.current.answer).toBeNull();
  rerender({ day: 'monday' });
  expect(result.current).toMatchObject({ answer: { day: 'monday' }, behind: false });

  read.mockRejectedValueOnce(new Error('O servidor não respondeu.'));
  rerender({ day: 'friday' });
  await waitFor(() => expect(result.current.down).toBe('O servidor não respondeu.'));
  expect(result.current).toMatchObject({ answer: { day: 'monday' }, behind: true });
  rerender({ day: 'monday' });
  expect(result.current.down).toBe('');
});
