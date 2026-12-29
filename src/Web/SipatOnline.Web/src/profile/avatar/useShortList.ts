import { useState } from 'react';
import type { Choice } from '@/learning/buddy/traits/choice';
import { usual, type Chosen } from './subjects';

/** What is seen of a list before "Ver mais": the most usual, and before them the one the person came with. */
function fewOf(list: Choice[], field: Chosen, came: string): Choice[] {
  const known = usual[field];
  if (!known) return list;
  // in the order of the most usual, and not in the one of the list, which cannot change (look.ts)
  const few = known.flatMap(id => list.find(choice => choice.id === id) ?? []);
  const theirs = list.find(choice => choice.id === came && !known.includes(came));
  return theirs ? [theirs, ...few.slice(0, -1)] : few;
}

/** A long list is seen in part: `rest` says there is more of it, and `everything` that all of it is in sight. */
export function useShortList(list: Choice[], field: Chosen, picked: string) {
  const [everything, setEverything] = useState(false);
  const [came, setCame] = useState(picked);
  const few = fewOf(list, field, came);
  const has = (some: Choice[]) => some.some(choice => choice.id === picked);
  // the chosen one is not among them (it came back with "Desfazer", or from the whole list): now it is theirs
  if (!everything && picked !== came && has(list) && !has(few)) setCame(picked);
  return { shown: everything ? list : few, rest: few.length < list.length, everything, toggle: () => setEverything(!everything) };
}
