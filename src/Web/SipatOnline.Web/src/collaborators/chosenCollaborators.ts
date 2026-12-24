import type { ParticipantAccount } from '@/api';
import { may } from './levels';

/** What the selection bar offers about the ones chosen: each button is there when somebody of them can take it. */
export function offeredFor(chosen: ParticipantAccount[], { delegable, canPlace, canAppoint }: {
  delegable: (person: ParticipantAccount) => boolean;
  /** Who is where could be read, so units and sectors can be chosen. */
  canPlace: boolean;
  canAppoint: boolean;
}) {
  return {
    count: chosen.length,
    removable: chosen.filter(person => person.isActive && may(person, 'Account')).length,
    canDelegate: chosen.some(delegable),
    canPlace: canPlace && chosen.some(person => may(person, 'Record')),
    canPromote: canAppoint && chosen.length > 0 && chosen.every(person => person.isActive && person.level !== 'Administrator'),
    canReactivate: chosen.some(person => !person.isActive && may(person, 'Account')),
  };
}
