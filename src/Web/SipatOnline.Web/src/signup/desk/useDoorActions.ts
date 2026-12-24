import { useState } from 'react';
import { listSignupRequests, refuseSignups, type SignupDoor, type SignupDoorChange } from '@/api';
import { pluralize } from '@/courseEditor/courseFormat';
import { whole } from '@/lib/format';
import { say } from '@/signup/signupText';

/** The door as it is sent back to be changed. */
export const changeOf = ({ isOpen, rosterOnly, askPlace, registration, email, phone, picture, direct }: SignupDoor): SignupDoorChange =>
  ({ isOpen, rosterOnly, askPlace, registration, email, phone, picture, direct });

/** What is done to the door from its card: one thing at a time, told while it goes, and read again however it ends. */
export function useDoorActions(door: SignupDoor, onChanged: () => Promise<void>) {
  const [working, setWorking] = useState('');
  const [error, setError] = useState('');

  const run = async (doing: string, work: () => Promise<unknown>) => {
    setWorking(doing); setError('');
    try { await work(); await onChanged(); } catch (failed) { setError(say(failed)); await onChanged().catch(() => undefined); } finally { setWorking(''); }
  };
  /** Someone filled the line with people who do not exist: all of them out at once, and nobody else's line is touched. */
  const refuseAll = () => {
    if (!window.confirm(`Recusar ${pluralize(door.waiting, 'pessoa que espera', 'pessoas que esperam')} pela tela de login? Os dados e as fotos são apagados na hora.`)) return;
    void run('Recusando…', async () => {
      for (let refused = 0; ;) {
        const { items } = await listSignupRequests({ linkId: door.id });
        if (items.length === 0) return;
        const { done } = await refuseSignups(items.map(item => item.id));
        if (done === 0) return;
        refused += done;
        setWorking(`Recusando ${whole(refused)} de ${whole(Math.max(door.waiting, refused))}…`);
      }
    });
  };

  return { working, error, busy: working !== '', run, refuseAll };
}
