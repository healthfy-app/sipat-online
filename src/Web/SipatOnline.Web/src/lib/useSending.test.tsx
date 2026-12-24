import { act, renderHook } from '@testing-library/react';
import { expect, it } from 'vitest';
import { useSending } from './useSending';

it('is busy until all of the work is done, and says it worked', async () => {
  const { result } = renderHook(() => useSending());
  let finish = () => {};
  let worked: Promise<boolean> | undefined;
  act(() => { worked = result.current.send(() => new Promise<void>(done => { finish = done; })); });
  expect(result.current.busy).toBe(true);

  await act(async () => { finish(); expect(await worked).toBe(true); });
  expect(result.current).toMatchObject({ busy: false, error: '' });
});

it('says what was refused, and forgets it when it is sent again', async () => {
  const { result } = renderHook(() => useSending());
  await act(async () => { expect(await result.current.send(() => Promise.reject(new Error('A senha está errada.')))).toBe(false); });
  expect(result.current).toMatchObject({ busy: false, error: 'A senha está errada.' });

  await act(async () => { await result.current.send(() => Promise.reject('sem palavras'), 'Não foi possível salvar a logo.'); });
  expect(result.current.error).toBe('Não foi possível salvar a logo.');
  await act(async () => { await result.current.send(async () => undefined); });
  expect(result.current.error).toBe('');
});
