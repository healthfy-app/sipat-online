import { OnlyThese } from './OnlyThese';
import type { WayIn } from './useDeskColumns';

/** The way in whose people the queue is showing only of, and the way back to everyone. */
export function OnlyByWayIn({ wayIn, onEveryone }: { wayIn: WayIn | null; onEveryone: () => void }) {
  if (!wayIn) return null;
  return <OnlyThese onAll={onEveryone}>{wayIn.name === null ? 'Pela tela de login' : <>Pelo link{' '}<span data-no-translate>{wayIn.name}</span></>}</OnlyThese>;
}
