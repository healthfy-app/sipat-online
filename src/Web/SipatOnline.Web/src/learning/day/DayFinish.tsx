import { useRef, type ComponentProps } from 'react';
import { DayDone } from './DayParts';

/**
 * The card of a finished day, which knows whether the day was finished now. A day that was already complete when the
 * page opened gets the quiet card; one whose last video ends in this visit gets the moment of the brand. Give it the
 * day as `key`, so that going to another day starts the count again.
 */
export function DayFinish({ complete, ...card }: { complete: boolean } & Omit<ComponentProps<typeof DayDone>, 'live'>) {
  const openedComplete = useRef(complete);
  return complete ? <DayDone {...card} live={!openedComplete.current} /> : null;
}
