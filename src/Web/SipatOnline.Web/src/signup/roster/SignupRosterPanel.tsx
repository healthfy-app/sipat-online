import { Search, Trash2, UserPlus, X } from 'lucide-react';
import { useCallback, useEffect, useState } from 'react';
import { clearSignupRoster, listSignupRoster, removeSignupRosterLine, type SignupRosterPage } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { EmptyState } from '@/components/ui/page';
import LoadingState from '@/components/LoadingState';
import { DoneNote, ErrorNote } from '@/components/ui/note';
import { DrillNumber } from '@/drill/DrillNumber';
import { latestOnly } from '@/lib/latestOnly';
import { counts } from './rosterLines';
import { SignupRosterDialog } from './SignupRosterDialog';
import { say, signupChanged } from '@/signup/signupText';
import { whole } from '@/lib/format';
import { useDebounced } from '@/lib/useDebounced';
import { useResetOn } from '@/lib/useResetOn';

const pageSize = 100;

/** The HR list: what the company checks who signs up against. Each line is for one person, once. */
export function SignupRosterPanel({ adding, onAdding, onChanged, missing, onMissing }: {
  adding: boolean; onAdding: (open: boolean) => void; onChanged: () => Promise<void>;
  /** Only who has not come in yet or, false, only who has. */
  missing: boolean | undefined; onMissing: (missing: boolean | undefined) => void;
}) {
  const [page, setPage] = useState<SignupRosterPage | null>(null);
  const [query, setQuery] = useState('');
  const search = useDebounced(query.trim(), 300);
  const [offset, setOffset] = useState(0);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  useResetOn([search, missing], () => setOffset(0));

  const [reads] = useState(latestOnly);
  const load = useCallback(async () => {
    const isLatest = reads.ask();
    try {
      const found = await listSignupRoster({ q: search, missing, offset });
      if (isLatest()) { setPage(found); setError(''); }
    } catch (failed) { if (isLatest()) setError(say(failed)); }
  }, [search, missing, offset, reads]);
  useEffect(() => { void load(); }, [load]);
  // who is let in, in the column beside, takes their line here
  useEffect(() => {
    const refresh = () => void load();
    window.addEventListener(signupChanged, refresh);
    return () => window.removeEventListener(signupChanged, refresh);
  }, [load]);

  const run = async (work: () => Promise<unknown>, said: string) => {
    setBusy(true); setError(''); setNotice('');
    try { await work(); setNotice(said); await load(); await onChanged(); } catch (failed) { setError(say(failed)); } finally { setBusy(false); }
  };
  const left = page ? page.total - page.claimed : 0;
  /** The numbers of the list show only who they count, and everyone again. */
  const only = (which: boolean) => ({ onOpen: () => onMissing(missing === which ? undefined : which), pressed: missing === which });

  return <div className="grid content-start gap-4">
    <DoneNote standing>{notice}</DoneNote>
    <ErrorNote>{error}</ErrorNote>
    {!page && !error && <LoadingState>Carregando a lista...</LoadingState>}
    {page && page.total === 0 && <EmptyState action={<Button data-write onClick={() => onAdding(true)}><UserPlus aria-hidden="true" />Adicionar a lista do RH</Button>}
      description="O login (matrícula) e o nome de quem trabalha na empresa. Com a lista, cada cadastro é conferido sozinho: quem bate é liberado de uma vez, e quem não bate aparece com o motivo."
      title="A lista do RH está vazia" />}
    {page && page.total > 0 && <>
      <div className="flex flex-wrap items-center gap-3">
        <label className="relative flex min-w-48 flex-1 items-center text-muted-foreground">
          <Search aria-hidden="true" className="pointer-events-none absolute left-3 size-4" />
          <Input aria-label="Buscar na lista por nome ou matrícula" className="pl-9" onChange={event => setQuery(event.target.value)} placeholder="Buscar por nome ou matrícula" type="search" value={query} />
        </label>
        <label className="m-0 flex cursor-pointer items-center gap-2 text-sm text-muted-foreground">
          <input checked={missing === true} className="size-4 accent-primary" onChange={event => onMissing(event.target.checked || undefined)} type="checkbox" />Só quem ainda não entrou
        </label>
        <span className="text-sm text-muted-foreground tabular-nums">
          <DrillNumber {...only(false)} value={page.claimed}>{`${whole(page.claimed)} já ${page.claimed === 1 ? 'entrou' : 'entraram'}`}</DrillNumber>
          {' · '}
          <DrillNumber {...only(true)} value={left}>{`${whole(left)} ${left === 1 ? 'falta' : 'faltam'}`}</DrillNumber>
        </span>
        <div className="flex w-full flex-wrap gap-2 *:flex-1">
          <Button data-write disabled={busy} onClick={() => onAdding(true)} variant="outline"><UserPlus aria-hidden="true" />Adicionar pessoas</Button>
          <Button data-write disabled={busy} onClick={() => { if (window.confirm('Esvaziar a lista do RH? Quem já entrou continua com acesso. Quem se cadastrar daqui em diante espera você liberar.')) void run(clearSignupRoster, 'A lista foi esvaziada.'); }} variant="destructive"><Trash2 aria-hidden="true" />Esvaziar</Button>
        </div>
      </div>
      {page.items.length === 0 ? <EmptyState title="Ninguém encontrado na lista" /> : <ul aria-label="Lista do RH" className="m-0 grid list-none divide-y divide-border rounded-lg bg-card p-0 shadow-card">
        {page.items.map(line => <li className="flex items-center gap-3 py-2 pr-2 pl-4" key={line.id}>
          <div className="grid min-w-0 flex-1 gap-0.5">
            <strong className="text-sm leading-snug font-semibold wrap-anywhere" data-no-translate>{line.name}</strong>
            <span className="text-[0.8125rem] leading-snug text-muted-foreground wrap-anywhere" data-no-translate>{[line.registration, line.sector, line.unit].filter(Boolean).join(' · ')}</span>
          </div>
          <Badge variant={line.claimedAt ? 'success' : 'neutral'}>{line.claimedAt ? 'Já entrou' : 'Falta'}</Badge>
          <Button data-write aria-label={`Tirar ${line.name} da lista`} disabled={busy} onClick={() => { if (window.confirm(`Tirar ${line.name} da lista do RH?`)) void run(() => removeSignupRosterLine(line.id), `${line.name} saiu da lista.`); }} size="icon-sm" variant="ghost"><X aria-hidden="true" /></Button>
        </li>)}
      </ul>}
      {(offset > 0 || page.items.length === pageSize) && <div className="flex justify-end gap-2">
        <Button disabled={offset === 0} onClick={() => setOffset(Math.max(0, offset - pageSize))} size="sm" variant="outline">Anteriores</Button>
        <Button disabled={page.items.length < pageSize} onClick={() => setOffset(offset + pageSize)} size="sm" variant="outline">Próximas</Button>
      </div>}
    </>}
    {adding && <SignupRosterDialog onClose={() => onAdding(false)} onSaved={async result => {
      onAdding(false);
      setNotice(`Lista gravada: ${counts(result).map(([count, text]) => `${whole(count)} ${text}`).join(', ') || 'nada mudou'}.`);
      setOffset(0);
      await load();
      await onChanged();
    }} />}
  </div>;
}
