import { ClipboardPaste, FileSpreadsheet, Search, Trash2, X } from 'lucide-react';
import { useCallback, useEffect, useRef, useState } from 'react';
import { addSignupRoster, clearSignupRoster, listSignupRoster, removeSignupRosterLine, type SignupRosterPage, type SignupRosterResult, type SignupRosterRow } from '@/api';
import { MAX_IMPORT_BYTES, readRecords } from '@/collaborators/importSheet';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { Input, Textarea } from '@/components/ui/input';
import { EmptyState } from '@/components/ui/page';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { cn } from '@/lib/utils';
import LoadingState from '@/LoadingState';
import { pastedRecords, readRoster, ROSTER_CHUNK, type RosterRead } from './rosterText';
import { say, whole } from './signupText';

const pageSize = 100;

/** The HR list: who is on it is in at once when they sign up. Each line lets one person in, once. */
export function SignupRosterPanel({ adding, onAdding, onChanged }: { adding: boolean; onAdding: (open: boolean) => void; onChanged: () => Promise<void> }) {
  const [page, setPage] = useState<SignupRosterPage | null>(null);
  const [query, setQuery] = useState('');
  const [search, setSearch] = useState('');
  const [missing, setMissing] = useState(false);
  const [offset, setOffset] = useState(0);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  useEffect(() => {
    const timer = window.setTimeout(() => { setSearch(query.trim()); setOffset(0); }, 300);
    return () => window.clearTimeout(timer);
  }, [query]);

  const asked = useRef(0);
  const load = useCallback(async () => {
    const turn = ++asked.current;
    try {
      const found = await listSignupRoster({ q: search, missing, offset });
      if (turn === asked.current) { setPage(found); setError(''); }
    } catch (failed) { if (turn === asked.current) setError(say(failed)); }
  }, [search, missing, offset]);
  useEffect(() => { void load(); }, [load]);

  const run = async (work: () => Promise<unknown>, said: string) => {
    setBusy(true); setError(''); setNotice('');
    try { await work(); setNotice(said); await load(); await onChanged(); } catch (failed) { setError(say(failed)); } finally { setBusy(false); }
  };
  const left = page ? page.total - page.claimed : 0;

  return <div className="grid gap-4">
    <p aria-live="polite" className={cn('m-0 rounded-md bg-success-soft px-3 py-2 text-sm font-medium text-success', !notice && 'sr-only')} role="status">{notice}</p>
    {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
    {!page && !error && <LoadingState className="list-state">Carregando a lista...</LoadingState>}
    {page && page.total === 0 && <EmptyState action={<Button onClick={() => onAdding(true)}><ClipboardPaste aria-hidden="true" />Adicionar a lista do RH</Button>}
      description="Cole do Excel a matrícula e o nome de quem trabalha na empresa. Quem estiver na lista entra na hora ao se cadastrar, com o nome escrito como o RH escreveu. Quem não estiver espera você liberar."
      title="A lista do RH está vazia" />}
    {page && page.total > 0 && <>
      <div className="flex flex-wrap items-center gap-3">
        <label className="relative flex min-w-48 flex-1 items-center text-muted-foreground sm:max-w-sm">
          <Search aria-hidden="true" className="pointer-events-none absolute left-3 size-4" />
          <Input aria-label="Buscar na lista por nome ou matrícula" className="pl-9" onChange={event => setQuery(event.target.value)} placeholder="Buscar por nome ou matrícula" type="search" value={query} />
        </label>
        <label className="m-0 flex cursor-pointer items-center gap-2 text-sm text-muted-foreground">
          <input checked={missing} className="size-4 accent-[var(--brand-primary)]" onChange={event => { setMissing(event.target.checked); setOffset(0); }} type="checkbox" />Só quem ainda não entrou
        </label>
        <span className="text-sm text-muted-foreground tabular-nums">{whole(page.claimed)} já entraram · {whole(left)} {left === 1 ? 'falta' : 'faltam'}</span>
        <div className="ml-auto flex flex-wrap gap-2 max-sm:ml-0">
          <Button disabled={busy} onClick={() => onAdding(true)} variant="outline"><ClipboardPaste aria-hidden="true" />Adicionar pessoas</Button>
          <Button disabled={busy} onClick={() => { if (window.confirm('Esvaziar a lista do RH? Quem já entrou continua com acesso. Quem se cadastrar daqui em diante espera você liberar.')) void run(clearSignupRoster, 'A lista foi esvaziada.'); }} variant="destructive"><Trash2 aria-hidden="true" />Esvaziar</Button>
        </div>
      </div>
      {page.items.length === 0 ? <EmptyState title="Ninguém encontrado na lista" /> : <Table aria-label="Lista do RH">
        <TableHeader><TableRow>
          <TableHead scope="col">Nome</TableHead><TableHead scope="col">Matrícula</TableHead><TableHead className="max-md:hidden" scope="col">Unidade e setor</TableHead>
          <TableHead scope="col">Situação</TableHead><TableHead className="w-12" scope="col"><span className="sr-only">Ações</span></TableHead>
        </TableRow></TableHeader>
        <TableBody>{page.items.map(line => <TableRow key={line.id}>
          <TableCell className="font-semibold wrap-anywhere">{line.name}</TableCell>
          <TableCell className="tabular-nums">{line.registration}</TableCell>
          <TableCell className="text-muted-foreground max-md:hidden">{[line.sector, line.unit].filter(Boolean).join(' · ') || '—'}</TableCell>
          <TableCell>{line.claimedAt ? <Badge variant="success">Já entrou</Badge> : <Badge variant="neutral">Falta</Badge>}</TableCell>
          <TableCell className="py-1.5 text-right"><Button aria-label={`Tirar ${line.name} da lista`} disabled={busy} onClick={() => { if (window.confirm(`Tirar ${line.name} da lista do RH?`)) void run(() => removeSignupRosterLine(line.id), `${line.name} saiu da lista.`); }} size="icon-sm" variant="ghost"><X aria-hidden="true" /></Button></TableCell>
        </TableRow>)}</TableBody>
      </Table>}
      {(offset > 0 || page.items.length === pageSize) && <div className="flex justify-end gap-2">
        <Button disabled={offset === 0} onClick={() => setOffset(Math.max(0, offset - pageSize))} size="sm" variant="outline">Anteriores</Button>
        <Button disabled={page.items.length < pageSize} onClick={() => setOffset(offset + pageSize)} size="sm" variant="outline">Próximas</Button>
      </div>}
    </>}
    {adding && <AddDialog onClose={() => onAdding(false)} onSaved={async result => {
      onAdding(false);
      setNotice(`Lista gravada: ${counts(result).map(([count, text]) => `${whole(count)} ${text}`).join(', ') || 'nada mudou'}.`);
      setOffset(0);
      await load();
      await onChanged();
    }} />}
  </div>;
}

const sum = (total: SignupRosterResult | null, part: SignupRosterResult): SignupRosterResult => (total === null ? part : {
  added: total.added + part.added, updated: total.updated + part.updated, unchanged: total.unchanged + part.unchanged, alreadyIn: total.alreadyIn + part.alreadyIn, refused: [...total.refused, ...part.refused],
});
const chunks = (rows: SignupRosterRow[]) => Array.from({ length: Math.ceil(rows.length / ROSTER_CHUNK) }, (_, index) => rows.slice(index * ROSTER_CHUNK, (index + 1) * ROSTER_CHUNK));
/** What the list does, in words, without what it does not do. */
const counts = (result: SignupRosterResult) => ([
  [result.added, 'nova', 'novas'], [result.updated, 'atualizada', 'atualizadas'], [result.unchanged, 'sem mudança', 'sem mudança'],
  [result.alreadyIn, 'já tem acesso', 'já têm acesso'], [result.refused.length, 'recusada', 'recusadas'],
] as [number, string, string][]).filter(([count]) => count > 0).map(([count, one, many]): [number, string] => [count, count === 1 ? one : many]);
const columnText = { name: 'Nome', registration: 'Matrícula', unit: 'Unidade', sector: 'Setor' };

/** The list pasted from Excel or from a file: shown as it was understood, and only then saved. */
function AddDialog({ onClose, onSaved }: { onClose: () => void; onSaved: (result: SignupRosterResult) => Promise<void> }) {
  const [text, setText] = useState('');
  const [fileName, setFileName] = useState('');
  const [read, setRead] = useState<RosterRead | null>(null);
  const [preview, setPreview] = useState<SignupRosterResult | null>(null);
  const [busy, setBusy] = useState('');
  const [error, setError] = useState('');
  const file = useRef<HTMLInputElement>(null);

  async function check(records: string[][]) {
    setError(''); setPreview(null);
    const found = readRoster(records);
    setRead(found);
    if (found.error) { setError(found.error); return; }
    setBusy('Conferindo…');
    try {
      let total: SignupRosterResult | null = null;
      for (const part of chunks(found.rows)) total = sum(total, await addSignupRoster(part, true));
      setPreview(total);
    } catch (failed) { setError(say(failed)); } finally { setBusy(''); }
  }
  async function choose(chosen: File) {
    setFileName(chosen.name); setText('');
    if (chosen.size > MAX_IMPORT_BYTES) { setError('O arquivo excede o limite de 5 MiB.'); return; }
    try { await check(await readRecords(chosen)); } catch (failed) { setError(say(failed)); }
  }
  async function save() {
    if (!read) return;
    const parts = chunks(read.rows);
    let total: SignupRosterResult | null = null;
    try {
      for (let index = 0; index < parts.length; index++) {
        setBusy(`Gravando ${whole(index * ROSTER_CHUNK)} de ${whole(read.rows.length)}…`);
        total = sum(total, await addSignupRoster(parts[index], false));
      }
      if (total) await onSaved(total);
    } catch (failed) { setError(say(failed)); setBusy(''); }
  }

  const useful = preview ? preview.added + preview.updated + preview.alreadyIn : 0;
  return <Dialog busy={busy !== ''} description="Matrícula e nome são obrigatórios; unidade e setor, se a lista tiver, precisam estar cadastrados. Ninguém sai da lista por não estar no que você colar." onClose={onClose} size="lg" title="Adicionar à lista do RH">
    <div className="grid gap-4">
      {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
      {!preview && <>
        <Field hint="Selecione as colunas no Excel, copie e cole aqui. Pode colar com ou sem o cabeçalho." htmlFor="roster-text" label="Cole do Excel">
          <Textarea className="min-h-44 font-mono text-[0.8125rem]" data-autofocus id="roster-text" onChange={event => { setText(event.target.value); setFileName(''); setError(''); }} placeholder={'12345\tMaria das Graças de Souza\n12346\tJoão Pereira'} spellCheck={false} value={text} wrap="off" />
        </Field>
        <div className="flex flex-wrap items-center gap-3 text-sm text-muted-foreground">ou
          <Button disabled={busy !== ''} onClick={() => file.current?.click()} size="sm" variant="outline"><FileSpreadsheet aria-hidden="true" />Escolher planilha (.xlsx ou .csv)</Button>
          {fileName && <span className="wrap-anywhere">{fileName}</span>}
          <input accept=".csv,.xlsx" aria-label="Planilha da lista do RH" className="hidden" onChange={event => { const chosen = event.target.files?.[0]; event.target.value = ''; if (chosen) void choose(chosen); }} ref={file} type="file" />
        </div>
      </>}
      {preview && read && <div aria-live="polite" className="grid gap-3">
        <p className="m-0 flex flex-wrap gap-x-4 gap-y-1 text-sm">{counts(preview).map(([count, text]) => <span key={text}><strong className="tabular-nums">{whole(count)}</strong> {text}</span>)}</p>
        <p className="m-0 text-xs text-muted-foreground">Colunas reconhecidas: {read.columns.map(column => columnText[column]).join(', ')}</p>
        <div className="max-h-44 overflow-auto rounded-md border border-border">
          <table className="w-full border-collapse text-[0.8125rem]"><tbody>{read.rows.slice(0, 30).map(row => <tr className="border-b border-border last:border-0" key={row.row}>
            <td className="px-3 py-1.5 text-muted-foreground tabular-nums">{row.registration || '—'}</td><td className="px-3 py-1.5 font-medium">{row.name || '—'}</td><td className="px-3 py-1.5 text-muted-foreground">{[row.sector, row.unit].filter(Boolean).join(' · ')}</td>
          </tr>)}</tbody></table>
          {read.rows.length > 30 && <p className="m-0 px-3 py-2 text-xs text-muted-foreground">e mais {whole(read.rows.length - 30)}</p>}
        </div>
        {preview.refused.length > 0 && <ul aria-label="Linhas recusadas" className="m-0 grid max-h-36 list-none gap-0.5 overflow-auto rounded-md bg-warning-soft p-3 text-[0.8125rem] text-warning">
          {preview.refused.slice(0, 50).map(item => <li key={`${item.row}-${item.message}`}>Linha {item.row}: {item.message}</li>)}
          {preview.refused.length > 50 && <li>e mais {whole(preview.refused.length - 50)}</li>}
        </ul>}
      </div>}
      {busy && <p aria-live="polite" className="m-0 text-sm font-medium">{busy}</p>}
      <DialogActions>
        <Button disabled={busy !== ''} onClick={preview ? () => { setPreview(null); setError(''); } : onClose} variant="outline">{preview ? 'Voltar' : 'Cancelar'}</Button>
        {preview
          ? <Button disabled={busy !== '' || useful === 0} onClick={() => void save()}>Gravar na lista</Button>
          : <Button disabled={busy !== '' || !text.trim()} onClick={() => void check(pastedRecords(text))}>Conferir</Button>}
      </DialogActions>
    </div>
  </Dialog>;
}
