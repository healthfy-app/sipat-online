import type { ReactNode } from 'react';
import { CountUp } from '@/components/ui/count-up';
import { DrillText } from './DrillNumber';

/** A number at the top of a page and what it counts, one line of `HeroStats`: the two together open it. */
export function DrillStat({ value, children, onOpen, says, className }: { value: number; children: ReactNode; onOpen: () => void; says?: string; className?: string }) {
  const said = <><strong><CountUp value={value} /></strong> {children}</>;
  return (
    <li className={className}>
      {value === 0 ? said : <DrillText className="inline-flex items-center gap-[0.35rem] text-inherit [&_strong]:text-primary!" onOpen={onOpen} says={says}>{said}</DrillText>}
    </li>
  );
}
