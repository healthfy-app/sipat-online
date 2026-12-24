import { ClipboardPaste, Download, FileSpreadsheet, Plus } from 'lucide-react';
import { useEffect, useRef, useState, type ClipboardEvent } from 'react';
import { addSignupRoster, type CompanyRegistry, type SignupRosterResult } from '@/api';
import { MAX_IMPORT_BYTES, readRecords } from '@/collaborators/sheet/importSheet';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { cn } from '@/lib/utils';
import { downloadRosterTemplate } from './rosterTemplate';
import { RosterLineRow } from './RosterLineRow';
import { asRegistered, blank, chunks, isBlank, MOST_LINES, rowsOf, sum, withRoom, type Line } from './rosterLines';
import { RosterSheetPreview } from './RosterSheetPreview';
import { pastedRecords, readRoster, ROSTER_CHUNK, type RosterRead } from './rosterText';
import { say } from '@/signup/signupText';
import { companyRegistry } from '@/collaborators/companyPeople';
import { ErrorNote } from '@/components/ui/note';
import { whole } from '@/lib/format';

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
    const rows = rowsOf(filled);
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
            {lines.map((line, index) => <RosterLineRow busy={busyNow} columns={columns} index={index} key={line.key} line={line} onChange={part => change(line.key, part)}
              onNext={() => reach(index + 1)} onRemove={() => remove(line.key)} registry={registry} units={units} />)}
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

      {preview && sheet && <RosterSheetPreview preview={preview} sheet={sheet} />}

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
