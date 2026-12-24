import { useState } from 'react';
import { changeUserStatus, type ParticipantAccount } from '@/api';
import { pluralize } from '@/courseEditor/courseFormat';
import { may } from './levels';

/** Gives or takes away the access of the ones selected, one by one, and tells who could not be changed. */
export function useStatusChange({ people, selected, setSelected, closed, setError, setNotice, reload }: {
  people: ParticipantAccount[] | null; selected: ReadonlySet<string>; setSelected: (selected: Set<string>) => void;
  /** Says why nothing can be changed, when nothing can; false when changes go. */
  closed: () => boolean;
  setError: (error: string) => void; setNotice: (notice: string) => void; reload: () => Promise<void>;
}) {
  const [busy, setBusy] = useState(false);

  async function setStatus(active: boolean) {
    if (closed()) return;
    const targets = (people ?? []).filter(person => selected.has(person.id) && person.isActive !== active && may(person, 'Account'));
    if (targets.length === 0) { setNotice(active ? 'As pessoas escolhidas já estão ativas.' : 'As pessoas escolhidas já estão inativas.'); return; }
    const coordinating = active ? 0 : targets.filter(person => person.level === 'Coordinator').length;
    const also = coordinating > 0 ? ` ${pluralize(coordinating, 'pessoa deixa', 'pessoas deixam')} de coordenar a unidade.` : '';
    if (!active && !window.confirm(`Inativar ${pluralize(targets.length, 'colaborador', 'colaboradores')}? Eles deixam de entrar na plataforma, mas o histórico é mantido.${also}`)) return;
    setBusy(true); setError(''); setNotice('');
    const failed: string[] = [];
    for (const person of targets) {
      try { await changeUserStatus(person.id, active); } catch { failed.push(person.displayName); }
    }
    setBusy(false); setSelected(new Set());
    const done = targets.length - failed.length;
    setNotice(`${pluralize(done, 'colaborador', 'colaboradores')} ${active ? (done === 1 ? 'reativado' : 'reativados') : (done === 1 ? 'inativado' : 'inativados')}.`);
    if (failed.length > 0) setError(`Não foi possível alterar: ${failed.join(', ')}.`);
    await reload();
  }

  return { busy, setStatus };
}
