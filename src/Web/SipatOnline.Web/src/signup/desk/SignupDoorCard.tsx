import { useState } from 'react';
import type { SignupDoor } from '@/api';
import { cn } from '@/lib/utils';
import { DoorControls, DoorLine } from './DoorControls';
import { DoorDialog } from './DoorDialog';
import { DoorStatus } from './DoorStatus';
import { floor } from '@/signup/formPieces';
import { useDoorActions } from './useDoorActions';

/**
 * The door of the login page, over the links: who opens the company's address and has no login asks to come in from
 * there, without a key. Everyone waits for a person, so all there is to it is open or closed, and what it asks.
 * The operation changes it; the company's administration sees how it is, and decides who is waiting by it.
 */
export function SignupDoorCard({ door, origin, canChange, onChanged, onWaiting }: {
  door: SignupDoor; /** The company's own address. */ origin: string; /** Whoever looks is of the operation. */ canChange: boolean; onChanged: () => Promise<void>;
  /** Shows who is waiting by it. */
  onWaiting: () => void;
}) {
  const [editing, setEditing] = useState(false);
  const { working, error, busy, run, refuseAll } = useDoorActions(door, onChanged);
  const host = origin.replace(/^https?:\/\//, '');

  return <section aria-label="Cadastro pela tela de login" className={cn('relative isolate grid gap-x-8 gap-y-3 overflow-hidden rounded-xl p-4 text-white shadow-card transition-colors lg:items-center lg:px-5', canChange && 'lg:grid-cols-[minmax(0,1fr)_minmax(20rem,28rem)]', door.isOpen ? 'bg-forest' : 'bg-moss-547')}>
    {floor}
    <DoorStatus canChange={canChange} door={door} host={host} onWaiting={onWaiting} />
    {canChange && <DoorControls busy={busy} door={door} host={host} onEdit={() => setEditing(true)} run={run} />}
    {(error || working) && <p aria-live="polite" className={cn('m-0 rounded-md px-3 py-2 text-sm font-medium lg:col-span-2', error ? 'bg-destructive-soft text-destructive' : 'bg-white/10')} role={error ? 'alert' : 'status'}>{error || working}</p>}
    {door.id && door.waiting > 0 && (door.full || door.waiting >= 20) && <DoorLine busy={busy} full={door.full} onRefuseAll={refuseAll} />}
    {editing && <DoorDialog door={door} onClose={() => setEditing(false)} onSaved={async () => { setEditing(false); await onChanged(); }} />}
  </section>;
}
