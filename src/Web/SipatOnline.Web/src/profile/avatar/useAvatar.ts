import { useEffect, useState } from 'react';
import { getMyProfile, saveAvatar } from '@/api';
import { findLook, nameOf, plainLook } from '@/learning/buddy/look';
import type { Look } from '@/learning/buddy/traits/fields';
import { getErrorMessage } from '@/lib/errorMessage';

const say = (error: unknown): string => getErrorMessage(error, 'Não foi possível salvar. Tente de novo.');
/** how many changes can be undone */
const remembered = 60;

/** The character of the person signed in: as it is kept on the account, and as they are changing it. */
export function useAvatar() {
  // undefined until the account answers; null for who never saved one
  const [saved, setSaved] = useState<string | null | undefined>(undefined);
  // null until there is one: who never saved a character starts from the ones already made
  const [look, setLook] = useState<Look | null>(null);
  const [past, setPast] = useState<Look[]>([]);
  const [failure, setFailure] = useState('');
  const [attempt, setAttempt] = useState(0);
  const [busy, setBusy] = useState(false);
  const [note, setNote] = useState<{ text: string; failed: boolean } | null>(null);

  useEffect(() => {
    let current = true;
    setFailure('');
    getMyProfile().then(profile => {
      if (!current) return;
      const mine = profile.avatar ? findLook(profile.avatar) : null;
      setSaved(mine && nameOf(mine));
      setLook(mine);
    }, (error: unknown) => { if (current) setFailure(say(error)); });
    return () => { current = false; };
  }, [attempt]);

  const name = look && nameOf(look);
  return {
    look: look ?? plainLook, failure, busy, note,
    opened: saved !== undefined,
    /** there is no character yet */
    none: !look,
    changed: name !== null && saved !== name,
    canUndo: past.length > 0,
    change(next: Look) {
      if (nameOf(next) === name) return;
      // the first of all has nothing before it to go back to
      if (look) setPast([...past.slice(1 - remembered), look]);
      setLook(next);
      setNote(null);
    },
    undo() {
      const before = past.at(-1);
      if (!before) return;
      setPast(past.slice(0, -1));
      setLook(before);
      setNote(null);
    },
    retry: () => setAttempt(attempt + 1),
    /** true when it was kept */
    async save(): Promise<boolean> {
      if (name === null) return false;
      setBusy(true);
      setNote(null);
      try {
        const { avatar } = await saveAvatar(name);
        setSaved(avatar);
        setNote({ text: 'Pronto! É assim que você aparece no ranking.', failed: false });
        return true;
      } catch (error) {
        setNote({ text: say(error), failed: true });
        return false;
      } finally { setBusy(false); }
    },
  };
}
