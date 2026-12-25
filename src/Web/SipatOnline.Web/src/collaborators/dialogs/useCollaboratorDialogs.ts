import { useState } from 'react';
import type { MovedCoordinator, ParticipantAccount } from '@/api';
import { usePlan } from '@/plans/PlanContext';

export type AccountAction = 'promote' | 'delete' | 'delegate' | 'password';

/**
 * Which dialog of the page is open, and about whom. The SIPAT is over (`readOnly`): the people are read, not changed, and
 * what would change them says why instead of opening.
 */
export function useCollaboratorDialogs() {
  const [editing, setEditing] = useState<ParticipantAccount | null>(null);
  const [viewing, setViewing] = useState<ParticipantAccount | null>(null);
  const [adding, setAdding] = useState(false);
  const { readOnly, explain } = usePlan();
  const [placing, setPlacing] = useState(false);
  const [accountAction, setAccountActionNow] = useState<AccountAction | null>(null);
  // who changed unit and coordinates another: asked about before the page goes on
  const [moved, setMoved] = useState<{ people: MovedCoordinator[]; message: string } | null>(null);

  /** Says why, and answers true, when nothing can be changed. */
  const closed = () => { if (readOnly) explain('closed'); return readOnly; };
  return {
    readOnly, closed,
    editing, setEditing, viewing, setViewing, adding, setAdding, placing, setPlacing, accountAction, moved, setMoved,
    // the one and the many, by hand or by sheet, come in the same dialog
    add: () => { if (!closed()) setAdding(true); },
    edit: (person: ParticipantAccount) => { if (!closed()) setEditing(person); },
    place: () => { if (!closed()) setPlacing(true); },
    // no account is deleted, promoted or has its password reset; the lock says why
    setAccountAction: (action: AccountAction | null) => { if (!action || !closed()) setAccountActionNow(action); },
  };
}
