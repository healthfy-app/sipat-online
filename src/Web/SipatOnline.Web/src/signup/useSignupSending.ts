import { useRef, useState } from 'react';
import { ApiError, sendSignup, type SignupOpening } from '@/api';
import { keepSent, type Draft, type Sent } from './draft';
import { drawReceipt } from './signupKey';
import { fieldRefused, type Errors, type Step } from './signupSteps';
import { breath, isPassing, say } from './signupTalk';

/** The form as the server takes it: what the company does not ask does not go. */
function signupOf(opening: SignupOpening, draft: Draft, password: string) {
  return {
    name: draft.name.trim(), registration: opening.registration === 'none' ? null : draft.registration.trim() || null,
    email: opening.email === 'none' ? null : draft.email.trim() || null, phone: opening.phone === 'none' ? null : draft.phone.trim() || null,
    unitId: opening.unit?.id ?? draft.unitId, sectorId: opening.sector?.id ?? draft.sectorId, password,
    pictureBase64: draft.picture ? draft.picture.slice(draft.picture.indexOf(',') + 1) : null,
  };
}

/**
 * Sends the form, again by itself while the server does not answer. `busy` while it goes, and in `note` what there is to
 * tell beside the button.
 */
export function useSignupSending({ linkKey, slot, opening, draft, password, steps, onSent, onClosed, onWrong }: {
  linkKey: string | null; slot: string; opening: SignupOpening | null; draft: Draft; password: string; steps: Step[];
  onSent: (sent: Sent) => void; onClosed: (why: string) => void; onWrong: (wrong: Errors) => void;
}) {
  const [busy, setBusy] = useState(false);
  const [note, setNote] = useState('');
  const receipt = useRef<string | null>(null);

  /** Why it did not get in, said where the person can put it right. */
  function refused(error: unknown, asked: SignupOpening) {
    const code = error instanceof ApiError ? error.code : undefined;
    const wrong = fieldRefused(code, asked, steps);
    if (code?.startsWith('signup.link.') || code === 'signup.door.closed') onClosed(say(error));
    else if (wrong) onWrong({ [wrong]: say(error) });
    else { setNote(say(error)); if (code === 'signup.receipt.invalid') receipt.current = null; }
  }

  async function send() {
    if (!opening) return;
    setBusy(true);
    setNote('');
    for (let tries = 0; ; tries++) {
      try {
        const answer = await sendSignup({ key: linkKey, receipt: (receipt.current ??= drawReceipt()), ...signupOf(opening, draft, password) });
        const kept: Sent = { receipt: receipt.current, login: answer.login ?? '', name: answer.name ?? draft.name, unit: answer.unit, sector: answer.sector };
        keepSent(slot, kept);
        onSent(kept);
        break;
      } catch (error) {
        // the same form goes again, and the receipt makes it the same person
        if (isPassing(error) && tries < 6) {
          setNote('Está demorando mais que o normal. Enviando de novo…');
          await breath(tries);
          continue;
        }
        refused(error, opening);
        break;
      }
    }
    setBusy(false);
  }

  /** For the next person: another receipt, and nothing said. */
  const reset = () => { receipt.current = null; setNote(''); };

  return { busy, note, setNote, send, reset };
}
