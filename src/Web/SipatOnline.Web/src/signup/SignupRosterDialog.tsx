import { ClipboardPaste, Download, FileSpreadsheet, Plus, X } from 'lucide-react';
import { useEffect, useRef, useState, type ClipboardEvent, type KeyboardEvent } from 'react';
import { addSignupRoster, type CompanyRegistry, type SignupRosterResult, type SignupRosterRow } from '@/api';
import { MAX_IMPORT_BYTES, readRecords } from '@/collaborators/importSheet';
import { sectorsOfUnit } from '@/collaborators/unitSectors';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { Input, NativeSelect } from '@/components/ui/input';
import { plain } from '@/lib/search';
import { cn } from '@/lib/utils';
import { downloadRosterTemplate } from './rosterTemplate';
import { pastedRecords, readRoster, ROSTER_CHUNK, type RosterRead } from './rosterText';
import { say } from './signupText';
import { companyRegistry } from '@/collaborators/companyPeople';
import { ErrorNote } from '@/components/ui/note';
import { whole } from '@/lib/format';
import { limits } from '@/lib/limits';

/** Up to here the people are shown in fields, to be read and put right one by one; more than this is a sheet. */
const MOST_LINES = 50;

interface Line { key: number; registration: string; name: string; unit: string; sector: string; error: string }
let drawn = 0;
const blank = (): Line => ({ key: ++drawn, registration: '', name: '', unit: '', sector: '', error: '' });
const isBlank = (line: Line) => !line.registration.trim() && !line.name.trim() && !line.unit && !line.sector;
/** There is always an empty line at the end, for the next person. */
const withRoom = (lines: Line[]): Line[] => (lines.length < MOST_LINES && (lines.length === 0 || !isBlank(lines[lines.length - 1])) ? [...lines, blank()] : lines);

/** The unit or the sector as it is registered, however it was written; what is not registered stays as it came, for the server to say so. */
const asRegistered = (items: { name: string }[], written: string | undefined) => (written ? items.find(item => plain(item.name.trim()) === plain(written.trim()))?.name ?? written : '');

const sum = (total: SignupRosterResult | null, part: SignupRosterResult): SignupRosterResult => (total === null ? part : {
  added: total.added + part.added, updated: total.updated + part.updated, unchanged: total.unchanged + part.unchanged, alreadyIn: total.alreadyIn + part.alreadyIn, refused: [...total.refused, ...part.refused],
});
const chunks = (rows: SignupRosterRow[]) => Array.from({ length: Math.ceil(rows.length / ROSTER_CHUNK) }, (_, index) => rows.slice(index * ROSTER_CHUNK, (index + 1) * ROSTER_CHUNK));
/** What the list does, in words, without what it does not do. */
export const counts = (result: SignupRosterResult) => ([
  [result.added, 'nova', 'novas'], [result.updated, 'atualizada', 'atualizadas'], [result.unchanged, 'sem mudança', 'sem mudança'],
  [result.alreadyIn, 'já tem acesso', 'já têm acesso'], [result.refused.length, 'recusada', 'recusadas'],
] as [number, string, string][]).filter(([count]) => count > 0).map(([count, one, many]): [number, string] => [count, count === 1 ? one : many]);
const columnText = { name: 'Nome', registration: 'Login (matrícula)', unit: 'Unidade', sector: 'Setor' };

/**
 * People for the HR list: each in their own fields, one line per person, so a name of many words is never taken apart.
 * What is copied from Excel, pasted into any field, fills the lines; a whole sheet is shown as it was understood first.
 */
export function SignupRosterDialog({ onClose, onSaved }: { onClose: () => void; onSaved: (result: SignupRosterResult) => Promise<void> }) {
  const [lines, setLines] = useState<Line[]>(() => [blank(), blank(), blank()]);
  const [registry, setRegistry] = useState<CompanyRegistry | null>(null);
  const [sheet, setSheet] = useState<RosterRead | null>(null);
  const [preview, setPreview] = useState<SignupRosterResult | null>(null);
  const [busy, setBusy] = useState('');
  const [error, setError] = useState('');
  const file = useRef<HTMLInputElement>(null);
  const list = useRef<HTMLUListElement>(null);
  useEffect(() => { companyRegistry().then(setRegistry, () => undefined); }, []);

  const units = registry?.units.filter(unit => unit.isActive) ?? [];
  const filled = lines.filter(line => !isBlank(line));
  const change = (key: number, part: Partial<Line>) => setLines(current => withRoom(current.map(line => (line.key === key ? { ...line, ...part, error: '' } : line))));
  const remove = (key: number) => setLines(current => withRoom(current.filter(line => line.key !== key)));
  /** The field of a line, by its place: where "Enter" and a new line take the person. */
  const reach = (index: number) => window.setTimeout(() => list.current?.querySelectorAll<HTMLInputElement>('[data-first]')[index]?.focus(), 0);

  async function check(found: RosterRead) {
    setSheet(found);
    setBusy('Conferindo…');
    try {
      let total: SignupRosterResult | null = null;
      for (const part of chunks(found.rows)) total = sum(total, await addSignupRoster(part, true));
      setPreview(total);
    } catch (failed) { setError(say(failed)); } finally { setBusy(''); }
  }
  /** What came from Excel: a few people fill the lines, many are shown as a sheet. */
  async function take(records: string[][]) {
    setError('');
    const found = readRoster(records);
    if (found.error) { setError(found.error); return; }
    if (filled.length + found.rows.length > MOST_LINES) { await check(found); return; }
    const sectors = registry?.sectors ?? [];
    setLines(withRoom([...filled, ...found.rows.map(row => ({ ...blank(), registration: row.registration, name: row.name, unit: asRegistered(units, row.unit), sector: asRegistered(sectors, row.sector) }))]));
  }
  const paste = (event: ClipboardEvent) => {
    const text = event.clipboardData.getData('text');
    // one cell is just text for that field; more than one is a piece of a sheet
    if (!/[\t\n]/.test(text.trim())) return;
    event.preventDefault();
    void take(pastedRecords(text));
  };
  async function choose(chosen: File) {
    if (chosen.size > MAX_IMPORT_BYTES) { setError('O arquivo excede o limite de 5 MiB.'); return; }
    try { await take(await readRecords(chosen)); } catch (failed) { setError(say(failed)); }
  }

  async function addLines() {
    const rows = filled.map((line, index): SignupRosterRow => ({
      row: index + 1, name: line.name.trim(), registration: line.registration.trim(), ...(line.unit ? { unit: line.unit } : {}), ...(line.sector ? { sector: line.sector } : {}),
    }));
    setError('');
    setBusy('Conferindo…');
    try {
      const { refused } = await addSignupRoster(rows, true);
      if (refused.length > 0) {
        const why = new Map(refused.map(item => [item.row, item.message]));
        setLines(current => current.map(line => ({ ...line, error: why.get(filled.findIndex(item => item.key === line.key) + 1) ?? '' })));
        setError(refused.length === 1 ? 'Uma linha precisa de ajuste. Nada foi gravado ainda.' : `${whole(refused.length)} linhas precisam de ajuste. Nada foi gravado ainda.`);
        setBusy('');
        return;
      }
      setBusy('Gravando…');
      await onSaved(await addSignupRoster(rows, false));
    } catch (failed) { setError(say(failed)); setBusy(''); }
  }
  async function saveSheet() {
    if (!sheet) return;
    const pieces = chunks(sheet.rows);
    let total: SignupRosterResult | null = null;
    try {
      for (let index = 0; index < pieces.length; index++) {
        setBusy(`Gravando ${whole(index * ROSTER_CHUNK)} de ${whole(sheet.rows.length)}…`);
        total = sum(total, await addSignupRoster(pieces[index], false));
      }
      if (total) await onSaved(total);
    } catch (failed) { setError(say(failed)); setBusy(''); }
  }

  const busyNow = busy !== '';
  const useful = preview ? preview.added + preview.updated + preview.alreadyIn : 0;
  const columns = units.length > 0 ? 'sm:grid-cols-[8.5rem_minmax(0,1.5fr)_minmax(0,1fr)_minmax(0,1fr)_2rem]' : 'sm:grid-cols-[10rem_minmax(0,1fr)_2rem]';

  return <Dialog busy={busyNow} className="sm:w-[min(56rem,calc(100vw-2rem))]" description="Uma linha por pessoa. Copiou do Excel? Cole em qualquer campo e as linhas se preenchem sozinhas." onClose={onClose} size="lg" title="Adicionar à lista do RH">
    <div className="grid gap-4">
      <ErrorNote>{error}</ErrorNote>
      {!preview && <>
        <div className="grid gap-1.5" onPaste={paste}>
          <div aria-hidden="true" className={cn('hidden gap-2 px-1 text-xs font-semibold text-muted-foreground sm:grid', columns)}>
            <span>Login (matrícula)</span><span>Nome completo</span>{units.length > 0 && <><span>Unidade</span><span>Setor</span></>}<span />
          </div>
          <ul className="m-0 grid max-h-[min(24rem,46dvh)] list-none gap-2 overflow-y-auto overscroll-contain p-1 max-sm:gap-3" ref={list}>
            {lines.map((line, index) => {
              const unit = units.find(item => item.name === line.unit);
              const sectors = sectorsOfUnit(registry, unit?.id ?? null);
              const place = `pessoa ${index + 1}`;
              return <li className="grid gap-1 motion-safe:animate-arrive" key={line.key}>
                <div className={cn('grid items-center gap-2 max-sm:grid-cols-2 max-sm:rounded-lg max-sm:bg-muted/60 max-sm:p-3', columns)}>
                  <Input aria-invalid={line.error ? true : undefined} aria-label={`Login (matrícula) da ${place}`} autoComplete="off" className="tabular-nums max-sm:col-span-2" data-autofocus={index === 0 ? true : undefined} data-first
                    maxLength={limits.registration} onChange={event => change(line.key, { registration: event.target.value })} placeholder="Login (matrícula)" spellCheck={false} value={line.registration} />
                  <Input aria-invalid={line.error ? true : undefined} aria-label={`Nome completo da ${place}`} autoComplete="off" className="max-sm:col-span-2" maxLength={limits.personName} onChange={event => change(line.key, { name: event.target.value })}
                    onKeyDown={(event: KeyboardEvent) => { if (event.key === 'Enter') { event.preventDefault(); reach(index + 1); } }} placeholder="Nome completo" spellCheck={false} value={line.name} />
                  {units.length > 0 && <>
                    <NativeSelect aria-label={`Unidade da ${place}`} onChange={event => change(line.key, { unit: event.target.value, sector: '' })} value={line.unit}>
                      <option value="">Unidade</option>
                      {line.unit && !unit && <option value={line.unit}>{line.unit} (não cadastrada)</option>}
                      {units.map(item => <option data-no-translate key={item.id} value={item.name}>{item.name}</option>)}
                    </NativeSelect>
                    <NativeSelect aria-label={`Setor da ${place}`} disabled={sectors.length === 0 && !line.sector} onChange={event => change(line.key, { sector: event.target.value })} value={line.sector}>
                      <option value="">Setor</option>
                      {line.sector && !sectors.some(item => item.name === line.sector) && <option data-no-translate value={line.sector}>{line.sector}</option>}
                      {sectors.map(item => <option data-no-translate key={item.id} value={item.name}>{item.name}</option>)}
                    </NativeSelect>
                  </>}
                  <Button aria-label={`Tirar a ${place}`} className={cn('rounded-full max-sm:col-span-2 max-sm:justify-self-end', isBlank(line) && 'invisible max-sm:hidden')} disabled={busyNow} onClick={() => remove(line.key)} size="icon-sm" variant="ghost"><X aria-hidden="true" /></Button>
                </div>
                {line.error && <p className="m-0 px-1 text-[0.8125rem] leading-snug font-medium text-destructive" role="alert">{line.error}</p>}
              </li>;
            })}
          </ul>
        </div>
        <div className="flex flex-wrap items-center gap-2">
          <Button disabled={busyNow || lines.length >= MOST_LINES} onClick={() => { setLines(current => (current.length < MOST_LINES ? [...current, blank()] : current)); reach(lines.length); }} size="sm" variant="outline"><Plus aria-hidden="true" />Mais uma linha</Button>
          <Button disabled={busyNow} onClick={() => file.current?.click()} size="sm" variant="outline"><FileSpreadsheet aria-hidden="true" />Enviar planilha</Button>
          <Button disabled={busyNow || !registry} onClick={() => { if (registry) { setError(''); downloadRosterTemplate(registry).catch(() => setError('Não foi possível gerar o modelo. Tente de novo.')); } }} size="sm" variant="outline"><Download aria-hidden="true" />Baixar modelo</Button>
          <span className="inline-flex items-center gap-1.5 text-xs text-muted-foreground"><ClipboardPaste aria-hidden="true" className="size-3.5" />Do Excel: copie as colunas e cole em qualquer campo.</span>
          <input accept=".csv,.xlsx" aria-label="Planilha da lista do RH" className="hidden" onChange={event => { const chosen = event.target.files?.[0]; event.target.value = ''; if (chosen) void choose(chosen); }} ref={file} type="file" />
        </div>
      </>}

      {preview && sheet && <div aria-live="polite" className="grid gap-3">
        <p className="m-0 flex flex-wrap gap-x-4 gap-y-1 text-sm">{counts(preview).map(([count, text]) => <span key={text}><strong className="tabular-nums">{whole(count)}</strong> {text}</span>)}</p>
        <p className="m-0 text-xs text-muted-foreground">Colunas reconhecidas: {sheet.columns.map(column => columnText[column]).join(', ')}</p>
        <div className="max-h-56 overflow-auto rounded-md border border-border">
          <table className="w-full border-collapse text-[0.8125rem]"><tbody>{sheet.rows.slice(0, 30).map(row => <tr className="border-b border-border last:border-0" key={row.row}>
            <td className="px-3 py-1.5 text-muted-foreground tabular-nums">{row.registration || '—'}</td><td className="px-3 py-1.5 font-medium" data-no-translate>{row.name || '—'}</td><td className="px-3 py-1.5 text-muted-foreground" data-no-translate>{[row.sector, row.unit].filter(Boolean).join(' · ')}</td>
          </tr>)}</tbody></table>
          {sheet.rows.length > 30 && <p className="m-0 px-3 py-2 text-xs text-muted-foreground">{`e mais ${whole(sheet.rows.length - 30)}`}</p>}
        </div>
        {preview.refused.length > 0 && <ul aria-label="Linhas recusadas" className="m-0 grid max-h-36 list-none gap-0.5 overflow-auto rounded-md bg-warning-soft p-3 text-[0.8125rem] text-warning">
          {preview.refused.slice(0, 50).map(item => <li key={`${item.row}-${item.message}`}>Linha {item.row}: {item.message}</li>)}
          {preview.refused.length > 50 && <li>{`e mais ${whole(preview.refused.length - 50)}`}</li>}
        </ul>}
      </div>}

      <div className="flex min-h-5 items-center justify-between gap-3 text-sm">
        <span aria-live="polite" className="font-medium" role="status">{busy}</span>
        {!preview && filled.length > 0 && <span className="text-muted-foreground tabular-nums">{filled.length === 1 ? '1 pessoa' : `${whole(filled.length)} pessoas`}</span>}
      </div>
      <DialogActions className="mt-0">
        <Button disabled={busyNow} onClick={preview ? () => { setPreview(null); setSheet(null); setError(''); } : onClose} variant="outline">{preview ? 'Voltar' : 'Cancelar'}</Button>
        {preview
          ? <Button disabled={busyNow || useful === 0} onClick={() => void saveSheet()}>Gravar na lista</Button>
          : <Button disabled={busyNow || filled.length === 0} onClick={() => void addLines()}>Adicionar à lista</Button>}
      </DialogActions>
    </div>
  </Dialog>;
}
