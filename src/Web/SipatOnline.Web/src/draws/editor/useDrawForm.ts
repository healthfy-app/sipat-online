import { useState } from 'react';
import type { Draw, DrawChances, DrawMode, DrawRule } from '@/api';
import { blankPrize, prizesOf, type Prize } from './drawForm';
import type { When } from './DrawWhen';

/** What is being filled in for a draw: the one being changed comes with its own, a new one with the usual choices. */
export function useDrawForm(draw: Draw | null, dayId: string | null, startsLive: boolean) {
  const [name, setName] = useState(draw?.name ?? '');
  const [list, setList] = useState<Prize[]>(() => (draw ? prizesOf(draw.prizeList) : [blankPrize()]));
  const [mode, setMode] = useState<DrawMode>(draw?.mode ?? 'Company');
  const [rule, setRule] = useState<DrawRule>(draw?.rule ?? 'Completed');
  const [chances, setChances] = useState<DrawChances>(draw?.chances ?? 'One');
  const [when, setWhen] = useState<When>({ now: startsLive, dayId: draw?.day?.id ?? dayId, time: draw?.time ?? '16:00' });
  return { name, setName, list, setList, mode, setMode, rule, setRule, chances, setChances, when, setWhen };
}
