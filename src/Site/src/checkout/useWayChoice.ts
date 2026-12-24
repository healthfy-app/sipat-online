import { useState } from 'react';
import { usePayments } from './usePayments';
import { waysOf, type Way } from './ways';

/** The way to pay among the ones the platform takes now: Pix until the buyer chooses another. */
export function useWayChoice() {
  const { payments, unreachable, retry } = usePayments();
  const [chosen, setChosen] = useState<Way>('pix');
  const ways = waysOf(payments);
  const way = ways.includes(chosen) ? chosen : ways[0] ?? 'pix';
  return { payments, unreachable, retry, ways, way, setChosen };
}
