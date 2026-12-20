import { FileSpreadsheet } from 'lucide-react';
import { useEffect, useState, type ChangeEvent, type FormEvent } from 'react';
import { getCompanyRegistry, importParticipants, type CompanyRegistry, type ImportResult, type ImportRow } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { Input, NativeSelect } from '@/components/ui/input';
import { askCompanyAddress } from '@/companies/insideCompanyAddress';
import { getErrorMessage, pluralize } from '@/courseEditor/courseFormat';
import { passwordMinLength, passwordRulesHint } from '@/lib/passwordRules';
import { serializeCredentialCsv } from '@/participantCsv';
import { cn } from '@/lib/utils';
import { useUnitScope } from '@/trainings/unitScope';
import { downloadCsv } from './csvFile';
import { sectorsOfUnit } from './unitSectors';
import { downloadTemplate, IMPORT_SAVE_CHUNK, MAX_IMPORT_BYTES, MAX_IMPORT_ROWS, missingInRow, readSheet } from './importSheet';

const emptyForm = { name: '', registrationNumber: '', login: '', email: '', phone: '', unit: '', sector: '', password: '' };
type Mode = 'single' | 'sheet';
/** "Definir depois": who is added has no unit because it was said, never because nobody was asked. */
const later = 'later';
/**
 * `rows` are the lines sent to the server; `result.rejected` also lists the lines refused here (a required cell empty).
 * `unplaced`: how many people the sheet leaves without a unit, before anything is chosen for them.
 */
type Preview = { rows: ImportRow[]; columns: (keyof ImportRow)[]; refused: ImportResult['rejected']; result: ImportResult; unplaced: number };

const columnLabels: Partial<Record<keyof ImportRow, string>> = {
  login: 'Login', password: 'Senha', name: 'Nome completo', registrationNumber: 'Matrícula', email: 'E-mail', phone: 'Telefone',
  unit: 'Unidade empresarial', sector: 'Setor',
};

const chunksOf = (rows: ImportRow[]) =>
  Array.from({ length: Math.ceil(rows.length / IMPORT_SAVE_CHUNK) }, (_, index) => rows.slice(index * IMPORT_SAVE_CHUNK, (index + 1) * IMPORT_SAVE_CHUNK));

const stopMessage = (row: number) =>
  `A carga parou na linha ${row}. As pessoas já gravadas estão no arquivo de acessos. Tente de novo para gravar o restante.`;

const sum = (total: ImportResult | null, part: ImportResult): ImportResult => total === null ? part : {
  created: total.created + part.created, updated: total.updated + part.updated, unchanged: total.unchanged + part.unchanged,
  rejected: [...total.rejected, ...part.rejected], credentials: [...total.credentials, ...part.credentials],
  newUnits: [...(total.newUnits ?? []), ...(part.newUnits ?? [])], newSectors: [...(total.newSectors ?? []), ...(part.newSectors ?? [])],
  passwordsChanged: (total.passwordsChanged ?? 0) + (part.passwordsChanged ?? 0),
};

/**
 * Adds collaborators: one at a time, or many from the HR sheet (CSV or Excel) with a preview before saving.
 * `companyId` is set when the platform operator adds them to a company from the operation portal.
 */
export default function AddCollaboratorsDialog({ onClose, onCreated, companyId, initialMode = 'single' }: {
  onClose: () => void; onCreated: (message: string) => Promise<void>; companyId?: string; initialMode?: Mode;
}) {
  const [mode, setMode] = useState<Mode>(initialMode);
  const [registry, setRegistry] = useState<CompanyRegistry | null>(null);
  const [form, setForm] = useState(emptyForm);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [makingTemplate, setMakingTemplate] = useState(false);
  const [fileName, setFileName] = useState('');
  const [fileError, setFileError] = useState('');
  const [preview, setPreview] = useState<Preview | null>(null);
  // one person: the outcome; the sheet: what the chunks confirmed so far (all of it once `savedChunks` reaches the end)
  const [result, setResult] = useState<ImportResult | null>(null);
  const [savedChunks, setSavedChunks] = useState(0);
  const [stoppedAt, setStoppedAt] = useState<number | null>(null);
  const [saving, setSaving] = useState<{ saved: number; total: number } | null>(null);
  const [passwords, setPasswords] = useState<Map<number, string>>(new Map());
  const [singleMessage, setSingleMessage] = useState('');
  const [downloaded, setDownloaded] = useState(false);
  // with a unit chosen at the top, whoever is added here goes into it: the form starts on it, and who the sheet leaves
  // without a unit takes it (a line that names another keeps its own, and the preview says how many)
  const unitScope = useUnitScope();
  const scopeUnit = unitScope.unit?.name ?? null;
  const [scopeNote, setScopeNote] = useState<{ filled: number; other: number } | null>(null);
  useEffect(() => { if (scopeUnit) setForm(current => current.unit ? current : { ...current, unit: scopeUnit }); }, [scopeUnit, registry]);
  // where the people the sheet leaves without a unit go: one of them, none for now (said), or nothing chosen yet
  const [destination, setDestination] = useState('');
  const defaultUnitId = unitScope.unitId ?? (destination === '' || destination === later ? null : destination);

  useEffect(() => { void getCompanyRegistry(companyId).then(setRegistry, () => undefined); }, [companyId]);

  const field = (key: keyof typeof emptyForm) => ({
    onChange: (event: ChangeEvent<HTMLInputElement | HTMLSelectElement>) => setForm(current => ({ ...current, [key]: event.target.value })),
    value: form[key],
  });
  const activeUnits = registry?.units.filter(unit => unit.isActive) ?? [];
  // who looks after one unit has nothing to choose
  const onlyUnit = unitScope.mine && activeUnits.length === 1 ? activeUnits[0] : null;
  useEffect(() => { if (onlyUnit) setForm(current => current.unit === onlyUnit.name ? current : { ...current, unit: onlyUnit.name }); }, [onlyUnit]);
  // the units of who looks after several: a sheet that names none needs one of them before it is read
  const mustChoose = unitScope.mine && activeUnits.length > 1 && !unitScope.unitId;
  // the sectors offered are the ones of the unit chosen: with no unit, there is none to choose
  const formUnitId = activeUnits.find(unit => unit.name === form.unit)?.id ?? null;
  const activeSectors = sectorsOfUnit(registry, formUnitId);
  // a sector the new unit does not have does not follow the choice of another unit
  useEffect(() => {
    setForm(current => current.sector && !sectorsOfUnit(registry, formUnitId).some(sector => sector.name === current.sector) ? { ...current, sector: '' } : current);
  }, [formUnitId, registry]);

  async function createOne(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setBusy(true); setError('');
    const row: ImportRow = { row: 1, password: form.password };
    (['name', 'login', 'registrationNumber', 'email', 'phone', 'unit', 'sector'] as const).forEach(key => {
      const value = form[key].trim();
      if (value && !(key === 'unit' && value === later)) row[key] = value;
    });
    try {
      // the form creates: someone who already exists is refused, never overwritten
      const outcome = await importParticipants(false, [row], { createOnly: true, companyId });
      if (outcome.rejected.length) { setError(outcome.rejected[0].message); return; }
      const created = outcome.credentials[0];
      if (!created) { setError('Não foi possível adicionar o colaborador. Tente de novo.'); return; }
      setSingleMessage(`${created.name} foi adicionada. Login: ${created.login}.`);
      setResult(outcome);
    } catch (failure) {
      setError(getErrorMessage(failure));
    } finally { setBusy(false); }
  }

  async function chooseFile(event: ChangeEvent<HTMLInputElement>) {
    const file = event.currentTarget.files?.[0];
    if (!file) return;
    setFileName(file.name); setPreview(null); setFileError(''); setError('');
    if (!mustChoose) setDestination('');
    if (file.size > MAX_IMPORT_BYTES) { setFileError('O arquivo excede o limite de 5 MiB.'); return; }
    setBusy(true);
    try {
      const sheet = await readSheet(file);
      if (sheet.fatalError) { setFileError(sheet.fatalError); return; }
      // login, password and full name are required on every line: one left empty is refused here, with the reason
      const refused = sheet.rows.flatMap(row => {
        const message = missingInRow(row);
        return message ? [{ row: row.row, login: row.login ?? null, message }] : [];
      });
      const rows = sheet.rows.filter(row => !missingInRow(row));
      const sameUnit = (name: string) => name.trim().toLocaleLowerCase('pt-BR') === scopeUnit?.toLocaleLowerCase('pt-BR');
      setScopeNote(scopeUnit ? { filled: rows.filter(row => !row.unit?.trim()).length, other: rows.filter(row => row.unit?.trim() && !sameUnit(row.unit)).length } : null);
      setPasswords(new Map(rows.map(row => [row.row, row.password ?? ''] as const)));
      const checked: ImportResult = rows.length > 0
        ? await importParticipants(true, rows, { companyId, defaultUnitId: unitScope.unitId ?? (mustChoose ? defaultUnitId : null) })
        : { created: 0, updated: 0, unchanged: 0, rejected: [], credentials: [] };
      setPreview({ rows, columns: sheet.columns, refused, result: checked, unplaced: checked.unplaced ?? 0 });
    } catch (failure) {
      setFileError(getErrorMessage(failure));
    } finally { setBusy(false); }
  }

  /** The sheet read again with where the ones without a unit go: the numbers of the preview are the ones that will be saved. */
  async function choose(value: string) {
    setDestination(value);
    if (!preview) return;
    setBusy(true); setError('');
    try {
      const checked = await importParticipants(true, preview.rows, { companyId, defaultUnitId: value === '' || value === later ? null : value });
      setPreview({ ...preview, result: checked });
    } catch (failure) { setError(getErrorMessage(failure)); } finally { setBusy(false); }
  }

  /**
   * Saves the sheet in chunks, one after the other, so each call fits the server's timeout. A chunk that fails stops the
   * load: what was saved stays (and its accesses can be downloaded), and trying again sends only the chunks not confirmed.
   */
  async function save() {
    if (!preview) return;
    const chunks = chunksOf(preview.rows);
    setBusy(true); setError(''); setStoppedAt(null);
    let total = result;
    let index = savedChunks;
    try {
      for (; index < chunks.length; index++) {
        setSaving({ saved: index * IMPORT_SAVE_CHUNK, total: preview.rows.length });
        const part = await importParticipants(false, chunks[index], { companyId, defaultUnitId });
        total = sum(total, part);
        setResult(total);
        setSavedChunks(index + 1);
        // a file downloaded before these people were saved does not have their passwords
        if (part.credentials.length > 0) setDownloaded(false);
      }
    } catch (failure) {
      // nothing saved yet: the same as a single call failing, and "Confirmar carga" tries again
      if (index === 0) setError(getErrorMessage(failure));
      else {
        const row = chunks[index][0].row;
        setStoppedAt(row);
        setError(stopMessage(row));
      }
    } finally { setBusy(false); setSaving(null); }
  }

  async function downloadCredentials() {
    if (!result) return;
    const entries = result.credentials.map(credential => ({
      displayName: credential.name, loginIdentifier: credential.login, initialPassword: passwords.get(credential.row) ?? '',
    }));
    downloadCsv(`acessos-colaboradores-${new Date().toISOString().slice(0, 10)}.csv`, serializeCredentialCsv(entries, `${await askCompanyAddress()}/login`));
    setDownloaded(true); setError(stoppedAt === null ? '' : stopMessage(stoppedAt));
  }

  async function finish() {
    // the passwords came from the sheet itself: the file of accesses is a convenience, not the only copy
    await onCreated(mode === 'single' ? singleMessage : `${result?.created ?? 0} colaboradores adicionados, ${result?.updated ?? 0} atualizados.`);
  }

  const tab = (value: Mode, label: string) => <button aria-pressed={mode === value}
    className={cn('min-h-9 rounded-md border-0 px-3 text-sm font-semibold', mode === value ? 'bg-card shadow-sm' : 'bg-transparent text-muted-foreground')}
    disabled={busy || result !== null} onClick={() => { setMode(value); setError(''); }} type="button">{label}</button>;

  const counts = preview?.result;
  const rejected = preview ? [...preview.refused, ...preview.result.rejected].sort((a, b) => a.row - b.row) : [];
  // the people without a unit wait for someone to say where they go, or that it is for later
  const unsaid = !!preview && preview.unplaced > 0 && !unitScope.unitId && destination === '';
  const complete = mode === 'single' || (preview !== null && savedChunks === chunksOf(preview.rows).length);

  return <Dialog busy={busy} description="Cada colaborador entra com o login e a senha que você definir aqui." onClose={result ? () => void finish() : onClose} size="lg" title="Adicionar colaboradores">
    <div className="grid gap-4">
      <div className="inline-flex gap-1 justify-self-start rounded-lg bg-muted p-1" role="group">{tab('single', 'Um colaborador')}{tab('sheet', 'Importar planilha')}</div>
      {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}

      {mode === 'single'
        ? (result
          ? <div className="grid gap-4">
            <p className="m-0 text-sm font-medium text-success" role="status">{singleMessage}</p>
            <DialogActions><Button onClick={() => void finish()}>Concluir</Button></DialogActions>
          </div>
          : <form className="grid gap-4" onSubmit={createOne}>
            <Field htmlFor="add-name" label="Nome">
              <Input autoComplete="off" data-autofocus id="add-name" maxLength={200} required {...field('name')} />
            </Field>
            <Field htmlFor="add-registration" label="Matrícula (opcional)">
              <Input autoComplete="off" id="add-registration" maxLength={64} {...field('registrationNumber')} />
            </Field>
            <Field hint="Se ficar em branco, usamos a matrícula ou criamos um login." htmlFor="add-login" label="Login (opcional)">
              <Input autoCapitalize="none" autoComplete="off" id="add-login" maxLength={128} {...field('login')} />
            </Field>
            <Field htmlFor="add-email" label="E-mail">
              <Input autoComplete="off" id="add-email" maxLength={200} type="email" {...field('email')} />
            </Field>
            <Field htmlFor="add-phone" label="Telefone">
              <Input autoComplete="off" id="add-phone" inputMode="tel" maxLength={30} {...field('phone')} />
            </Field>
            {activeUnits.length > 0 && <Field htmlFor="add-unit" label="Unidade"
              hint={form.unit === later ? 'Sem unidade, a pessoa não aparece para nenhum coordenador e só recebe o que é da empresa inteira.' : undefined}>
              <NativeSelect disabled={onlyUnit !== null} id="add-unit" required {...field('unit')}>
                <option value="">Escolha a unidade</option>
                {activeUnits.map(unit => <option key={unit.id} value={unit.name}>{unit.name}</option>)}
                {!unitScope.mine && <option value={later}>Definir depois</option>}
              </NativeSelect>
            </Field>}
            {activeUnits.length > 0 && <Field hint={!formUnitId ? 'Escolha a unidade para ver os setores dela.' : activeSectors.length === 0 ? `Esta unidade ainda não tem setores. Crie em ${unitScope.mine ? '“Setores”, no nome da unidade.' : 'Cadastro.'}` : undefined} htmlFor="add-sector" label="Setor">
              <NativeSelect disabled={activeSectors.length === 0} id="add-sector" {...field('sector')}>
                <option value="">Sem setor</option>
                {activeSectors.map(sector => <option key={sector.id} value={sector.name}>{sector.name}</option>)}
              </NativeSelect>
            </Field>}
            <Field hint={passwordRulesHint} htmlFor="add-password" label="Senha inicial">
              <Input autoComplete="new-password" id="add-password" minLength={passwordMinLength} required type="password" {...field('password')} />
            </Field>
            <DialogActions>
              <Button disabled={busy} onClick={onClose} type="button" variant="outline">Cancelar</Button>
              <Button disabled={busy} type="submit">{busy ? 'Criando...' : 'Adicionar colaborador'}</Button>
            </DialogActions>
          </form>)
        : <div className="grid gap-4">
          <div className="flex flex-wrap items-start justify-between gap-3 rounded-lg bg-muted/60 p-3 text-sm">
            <p className="m-0 max-w-prose">
              Use uma planilha Excel (.xlsx) ou CSV. <strong>Login, Senha e Nome completo</strong> são obrigatórios;
              e-mail, matrícula, setor e unidade empresarial são opcionais. Até {MAX_IMPORT_ROWS} linhas.
              Antes de gravar, mostramos o que vai acontecer.
            </p>
            <Button disabled={!registry || makingTemplate} onClick={() => {
              if (!registry) return;
              setMakingTemplate(true); setFileError('');
              downloadTemplate(registry)
                .catch(() => setFileError('Não foi possível gerar o modelo. Recarregue a página e tente de novo.'))
                .finally(() => setMakingTemplate(false));
            }} size="sm" variant="outline"><FileSpreadsheet /> {makingTemplate ? 'Gerando…' : 'Baixar modelo'}</Button>
          </div>
          {!result && mustChoose && <Field htmlFor="add-destination" label="Quem não tem unidade na planilha entra em">
            <NativeSelect disabled={busy} id="add-destination" onChange={event => void choose(event.target.value)} value={destination}>
              <option value="">Escolha a unidade</option>
              {activeUnits.map(unit => <option key={unit.id} value={unit.id}>{unit.name}</option>)}
            </NativeSelect>
          </Field>}
          {!result && <Field hint="Quem já está cadastrado é atualizado com a planilha, inclusive a senha. Célula vazia não apaga o que já está cadastrado." htmlFor="add-sheet" label="Planilha">
            <input accept=".csv,.xlsx" disabled={busy || (mustChoose && destination === '')} id="add-sheet" onChange={event => void chooseFile(event)} type="file" />
          </Field>}
          {fileName && !result && <p className="m-0 text-sm text-muted-foreground">{fileName}</p>}
          {fileError && <p className="m-0 text-sm font-medium text-destructive" role="alert">{fileError}</p>}
          {counts && !result && <div aria-live="polite" className="grid gap-2">
            {/* a column the sheet has but we did not recognize (a header saved in another encoding, a new name) shows by its absence */}
            <p className="m-0 text-xs text-muted-foreground">Colunas reconhecidas: {preview.columns.map(column => columnLabels[column]).join(', ')}</p>
            <p className="m-0 text-sm">
              <strong>{counts.created}</strong> serão criados · <strong>{counts.updated}</strong> atualizados · <strong>{counts.unchanged}</strong> sem mudança · <strong>{rejected.length}</strong> recusados
            </p>
            {/* a sheet of people who already exist is an update: it changes their data, and their password, on confirming */}
            {counts.updated > 0 && <div className="grid gap-1 rounded-md border border-warning/40 bg-warning-soft px-3 py-2 text-sm" role="alert">
              <strong>Atenção: esta planilha altera colaboradores já cadastrados.</strong>
              <span>
                {pluralize(counts.updated, 'colaborador já existe e será atualizado', 'colaboradores já existem e serão atualizados')} com os dados da planilha
                {(counts.passwordsChanged ?? 0) > 0 && <>; {pluralize(counts.passwordsChanged!, 'terá', 'terão')} a senha trocada pela da planilha e {counts.passwordsChanged === 1 ? 'passa' : 'passam'} a entrar só com ela</>}.
                {' '}Confira antes de confirmar.
              </span>
            </div>}
            {preview.unplaced > 0 && !unitScope.unitId && !mustChoose && <div className="grid gap-1.5 rounded-md border border-warning/40 bg-warning-soft px-3 py-2 text-sm">
              <label className="m-0 flex flex-wrap items-center gap-2" htmlFor="add-destination">
                <strong>{pluralize(preview.unplaced, 'pessoa sem unidade', 'pessoas sem unidade')}:</strong>
                <NativeSelect className="w-auto min-w-48" disabled={busy} id="add-destination" onChange={event => void choose(event.target.value)} value={destination}>
                  <option value="">Escolha o que fazer</option>
                  {activeUnits.map(unit => <option key={unit.id} value={unit.id}>Colocar em {unit.name}</option>)}
                  <option value={later}>Deixar para depois</option>
                </NativeSelect>
              </label>
              {destination === later && <span className="text-xs text-muted-foreground">Elas não aparecem para nenhum coordenador e só recebem o que é da empresa inteira, até alguém colocá-las em uma unidade.</span>}
            </div>}
            {scopeNote && scopeNote.filled + scopeNote.other > 0 && <p className="m-0 rounded-md bg-accent px-3 py-2 text-sm" role="note">
              {scopeNote.filled > 0 && <>{pluralize(scopeNote.filled, 'linha sem unidade', 'linhas sem unidade')}: quem ainda não tem uma entra em <strong>{scopeUnit}</strong>{unitScope.mine ? '. ' : ', a escolhida no topo. '}</>}
              {scopeNote.other > 0 && <>{pluralize(scopeNote.other, 'linha é de outra unidade e fica', 'linhas são de outra unidade e ficam')} na unidade da planilha.</>}
            </p>}
            {(counts.newUnits?.length ?? 0) > 0 && <p className="m-0 text-sm text-muted-foreground">
              {counts.newUnits!.length === 1 ? 'Unidade nova, será criada' : `${counts.newUnits!.length} unidades novas serão criadas`}: <strong className="text-foreground">{counts.newUnits!.join(', ')}</strong>
            </p>}
            {(counts.newSectors?.length ?? 0) > 0 && <p className="m-0 text-sm text-muted-foreground">
              {counts.newSectors!.length === 1 ? 'Setor novo, será criado' : `${counts.newSectors!.length} setores novos serão criados`}: <strong className="text-foreground">{counts.newSectors!.join(', ')}</strong>
            </p>}
            {rejected.length > 0 && <ul className="m-0 grid max-h-32 list-none gap-0.5 overflow-auto p-0 text-xs text-warning">
              {rejected.slice(0, 8).map(item => <li key={item.row}>Linha {item.row}{item.login ? ` · ${item.login}` : ''}: {item.message}</li>)}
              {rejected.length > 8 && <li>e mais {rejected.length - 8}</li>}
            </ul>}
          </div>}
          {saving && <p aria-live="polite" className="m-0 text-sm font-medium">Gravando… {saving.saved} de {saving.total}</p>}
          {result && <div className="grid gap-3" role="status">
            <p className={cn('m-0 text-sm font-medium', complete ? 'text-success' : 'text-foreground')}>
              {complete ? '' : 'Gravados até agora: '}{result.created} criados · {result.updated} atualizados · {result.unchanged} sem mudança · {result.rejected.length} recusados.
              {(result.passwordsChanged ?? 0) > 0 && ` ${pluralize(result.passwordsChanged!, 'senha trocada', 'senhas trocadas')}.`}
            </p>
            {result.credentials.length > 0 && <div className="grid gap-2 rounded-lg bg-warning-soft p-3 text-sm">
              <p className="m-0">Se quiser, baixe a lista de acessos (nome, login, senha e endereço) para entregar aos colaboradores.</p>
              <Button className="justify-self-start" disabled={busy} onClick={() => void downloadCredentials().catch(failure => setError(getErrorMessage(failure)))}>{downloaded ? 'Baixar o arquivo de acessos novamente' : 'Baixar o arquivo de acessos'}</Button>
            </div>}
          </div>}
          <DialogActions>
            <Button disabled={busy} onClick={result ? () => void finish() : onClose} variant="outline">{result ? 'Concluir' : 'Cancelar'}</Button>
            {!result && <Button disabled={busy || !counts || counts.created + counts.updated === 0 || unsaid} onClick={() => void save()}>
              {busy ? 'Aguarde...' : 'Confirmar carga'}
            </Button>}
            {stoppedAt !== null && <Button disabled={busy} onClick={() => void save()}>Tentar de novo</Button>}
          </DialogActions>
        </div>}
    </div>
  </Dialog>;
}
