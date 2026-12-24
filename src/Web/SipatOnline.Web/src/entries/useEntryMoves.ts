import { useState } from 'react';
import { changeEntry, sayEntryPayment, type EntryRow } from '@/api';
import { useBriefly } from '@/lib/useBriefly';
import { say } from '@/signup/signupText';
import { statusId } from './EntryCard';
import { entriesChanged, placeOf } from './entryStatus';
import { tabOf, tabs, type Tab } from './entryGroups';
import { askingOf, doneOf, type EntryChange } from './entryWords';

const noticeFor = 10_000;

type Screen = {
  tab: Tab;
  /** What the server answered of one line takes the place of the old one. */
  replace: (line: EntryRow) => void;
  load: (quiet?: boolean) => Promise<void>;
  /** The status the keyboard goes on from, once the list shows the change. */
  follow: (status: string) => void;
};

/** What is done to the companies of the list, and what is told of it. */
export function useEntryMoves({ tab, replace, load, follow }: Screen) {
  // what was done is told for a while; what went wrong stays to be read
  const [notice, setNotice] = useBriefly('', noticeFor);
  const [refusal, setRefusal] = useState('');
  const [working, setWorking] = useState<string[]>([]);
  const [doubtful, setDoubtful] = useState<EntryChange | null>(null);

  /** Makes the change, and what came back takes the place of what was there. */
  async function make(change: EntryChange) {
    const { id } = change.row;
    setWorking(now => [...now, id]); setNotice(''); setRefusal('');
    try {
      const line = change.what === 'entry' ? await changeEntry(change.row.id, change.to) : await sayEntryPayment(change.row.id, change.to);
      follow(statusId(line, change.what));
      replace(line);
      void load(true);
      // the question of another company may have been opened meanwhile
      setDoubtful(now => (now === change ? null : now));
      const place = tabOf[placeOf(line)];
      setNotice(`${doneOf(change)}${place === tab ? '' : ` Agora está na aba ${tabs[place]}.`}`);
      window.dispatchEvent(new Event(entriesChanged));
    } catch (failure) {
      // somebody else, or the bank, was faster: the screen goes back to how things are
      void load(true);
      throw failure;
    } finally { setWorking(now => now.filter(item => item !== id)); }
  }
  /** The order became another SIPAT of an existing company: the line the server answered takes the place of the old one. */
  const joined = (line: EntryRow, company: string) => {
    replace(line);
    void load(true);
    setRefusal('');
    setNotice(`O pedido ${line.number} agora é outra SIPAT da ${company}.`);
    window.dispatchEvent(new Event(entriesChanged));
  };
  const change = (wanted: EntryChange) => {
    if (askingOf(wanted)) setDoubtful(wanted);
    else make(wanted).catch((failure: unknown) => setRefusal(say(failure)));
  };
  const copy = (row: EntryRow) => void navigator.clipboard.writeText(row.boleto?.text ?? '')
    .then(() => { setRefusal(''); setNotice(`Linha do boleto da ${row.company} copiada.`); }, () => setRefusal('Não foi possível copiar. Confira se o navegador deixa copiar.'));

  return { notice, refusal, dismiss: () => setRefusal(''), working, doubtful, close: () => setDoubtful(null), make, change, joined, copy };
}
