import { useReducedMotion } from 'motion/react';
import { useCallback, useEffect, useState } from 'react';
import { getDraw, pickDrawWinner, type Draw } from '@/api';
import { getErrorMessage } from '@/lib/errorMessage';

const SUSPENSE_MS = 1800;

/** A draw being run: what the server says of it, and each thing done with it, with the suspense before a winner. */
export function useDrawRun(id: string) {
  const reduced = useReducedMotion();
  const [draw, setDraw] = useState<Draw | null>(null);
  const [rolling, setRolling] = useState(false);
  const [shown, setShown] = useState<number | null>(null);
  const [state, setState] = useState<{ busy: boolean; failure: string }>({ busy: false, failure: '' });

  const load = useCallback(() => { getDraw(id).then(read => { setDraw(read); setState(current => ({ ...current, failure: '' })); }, failure => setState({ busy: false, failure: getErrorMessage(failure, 'Não foi possível abrir o sorteio.') })); }, [id]);
  useEffect(load, [load]);

  // true when it went through; a refusal is said and the draw is read again
  const act = async (action: () => Promise<unknown>): Promise<boolean> => {
    setState({ busy: true, failure: '' });
    try {
      const next = await action();
      if (next && typeof next === 'object' && 'rounds' in next) setDraw(next as Draw);
      setState({ busy: false, failure: '' });
      return true;
    } catch (failure) { setState({ busy: false, failure: getErrorMessage(failure, 'Não foi possível concluir.') }); load(); return false; }
  };
  const pick = async (round: number, absent?: string) => {
    if (!draw) return;
    setRolling(true); setShown(round);
    const started = Date.now();
    const done = await act(() => pickDrawWinner(draw.id, round, absent));
    const wait = done && !reduced ? Math.max(0, SUSPENSE_MS - (Date.now() - started)) : 0;
    window.setTimeout(() => setRolling(false), wait);
  };

  return { draw, load, state, rolling, shown, setShown, act, pick };
}
