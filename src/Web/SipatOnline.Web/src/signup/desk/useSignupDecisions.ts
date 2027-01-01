import { useState } from 'react';
import { approveSignups, listCleanSignups, refuseSignups, signupsNotMine, type SignupOutcome, type SignupQueue, type SignupWaiting } from '@/api';
import { pluralize } from '@/courseEditor/courseFormat';
import { whole } from '@/lib/format';
import { alertText, say, signupChanged } from '@/signup/signupText';
import { limits } from '@/lib/limits';

/** The server decides about up to a hundred at a time. */
const chunk = limits.signupDecisions;
const people = (count: number) => pluralize(count, 'pessoa', 'pessoas');

/** Letting in, refusing and handing back who is waiting: asked about first, done in pieces, and told how it went. */
export function useSignupDecisions({ place, linkId, queue, setWorking, setSelected, setError, load, onChanged }: {
  place: string | null; /** Only who waits by this link. */ linkId?: string; queue: SignupQueue | null; setWorking: (doing: string) => void; setSelected: (selected: Set<string>) => void;
  setError: (error: string) => void; load: (quiet?: boolean) => Promise<void>; onChanged: () => void;
}) {
  const [notice, setNotice] = useState('');

  const told = (outcome: SignupOutcome, verb: [one: string, many: string]) => {
    setNotice(outcome.done > 0 ? `${people(outcome.done)} ${outcome.done === 1 ? verb[0] : verb[1]}.` : '');
    setError(outcome.left.map(item => `${item.name}: ${item.reason}`).join(' '));
  };
  /** Decides about many, in pieces, telling how far it got; what a piece refuses (the contracted limit) stops it there. */
  async function decide(ids: string[], doing: string, verb: [one: string, many: string], act: (ids: string[]) => Promise<SignupOutcome>): Promise<boolean> {
    setNotice(''); setError('');
    let complete = false;
    const total: SignupOutcome = { done: 0, left: [] };
    try {
      for (let at = 0; at < ids.length; at += chunk) {
        setWorking(ids.length > chunk ? `${doing} ${whole(at)} de ${whole(ids.length)}…` : `${doing}…`);
        const part = await act(ids.slice(at, at + chunk));
        total.done += part.done;
        total.left.push(...part.left);
      }
      told(total, verb);
      complete = total.done === ids.length;
    } catch (failed) {
      told(total, verb);
      setError(say(failed));
    }
    setWorking('');
    setSelected(new Set());
    await load(true);
    onChanged();
    window.dispatchEvent(new Event(signupChanged));
    return complete;
  }
  /** Lets in who was chosen, asking again when something is against one of them. Null is who thought better of it. */
  const approve = async (items: SignupWaiting[], withoutPicture = false): Promise<boolean | null> => {
    const doubtful = items.filter(item => item.alerts.length > 0);
    if (doubtful.length > 0 && !window.confirm(items.length === 1
      ? `${items[0].name}: ${items[0].alerts.map(alert => alertText(alert, items[0])).join('. ')}.\n\nLiberar mesmo assim?`
      : `${people(doubtful.length)} ${doubtful.length === 1 ? 'tem' : 'têm'} alerta. Você conhece todas? Quem for liberado passa a acessar os treinamentos da empresa.`)) return null;
    return decide(items.map(item => item.id), 'Liberando', ['liberada', 'liberadas'], ids => approveSignups(ids, withoutPicture));
  };
  const refuse = async (items: SignupWaiting[]): Promise<boolean | null> => {
    if (!window.confirm(`Recusar ${items.length === 1 ? items[0].name : people(items.length)}? Os dados e a foto são apagados na hora.`)) return null;
    return decide(items.map(item => item.id), 'Recusando', ['recusada', 'recusadas'], refuseSignups);
  };
  const notMine = async (items: SignupWaiting[]): Promise<void> => {
    if (!window.confirm(`Tirar ${items.length === 1 ? items[0].name : people(items.length)} da sua fila? O pedido fica sem unidade, e quem decide é o administrador da empresa.`)) return;
    await decide(items.map(item => item.id), 'Passando ao administrador', ['passada ao administrador', 'passadas ao administrador'], signupsNotMine);
  };
  async function approveClean() {
    if (!queue || !window.confirm(`Liberar ${people(queue.clean)}? Quem for liberado passa a acessar os treinamentos da empresa. Quem tem alerta fica para você decidir um a um.`)) return;
    setWorking('Conferindo…');
    try { await decide((await listCleanSignups(place, linkId)).ids, 'Liberando', ['liberada', 'liberadas'], ids => approveSignups(ids)); } catch (failed) { setError(say(failed)); setWorking(''); }
  }

  return { notice, setNotice, approve, refuse, notMine, approveClean };
}
