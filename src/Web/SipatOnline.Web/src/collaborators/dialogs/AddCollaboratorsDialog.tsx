import { useState, type FormEvent } from 'react';
import { importParticipants, type ImportResult, type ImportRow } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { ErrorNote } from '@/components/ui/note';
import { cn } from '@/lib/utils';
import { useUnitScope } from '@/trainings/audience/unitScope';
import { later, type Mode } from '@/collaborators/sheet/collaboratorImport';
import SheetImportPanel from '@/collaborators/sheet/SheetImportPanel';
import SingleCollaboratorForm from './SingleCollaboratorForm';
import { useCollaboratorForm } from './useCollaboratorForm';
import { useSheetImport } from '@/collaborators/sheet/useSheetImport';
import { getErrorMessage } from '@/lib/errorMessage';

/**
 * Adds collaborators: one at a time, or many from the HR sheet (CSV or Excel) with a preview before saving.
 * `companyId` is set when the platform operator adds them to a company from the operation portal.
 */
export default function AddCollaboratorsDialog({ onClose, onCreated, companyId, initialMode = 'single' }: {
  onClose: () => void; onCreated: (message: string) => Promise<void>; companyId?: string; initialMode?: Mode;
}) {
  const [mode, setMode] = useState<Mode>(initialMode);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  // one person: the outcome; the sheet: what the chunks confirmed so far (all of it once `savedChunks` reaches the end)
  const [result, setResult] = useState<ImportResult | null>(null);
  const [singleMessage, setSingleMessage] = useState('');
  // with a unit chosen at the top, whoever is added here goes into it: the form starts on it, and who the sheet leaves
  // without a unit takes it (a line that names another keeps its own, and the preview says how many)
  const unitScope = useUnitScope();
  const fields = useCollaboratorForm(companyId, unitScope);
  const { form, mustChoose } = fields;
  const sheet = useSheetImport({ companyId, unitScope, mustChoose, result, setResult, setBusy, setError });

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

  async function finish() {
    // the passwords came from the sheet itself: the file of accesses is a convenience, not the only copy
    await onCreated(mode === 'single' ? singleMessage : `${result?.created ?? 0} colaboradores adicionados, ${result?.updated ?? 0} atualizados.`);
  }

  const tab = (value: Mode, label: string) => <button aria-pressed={mode === value}
    className={cn('min-h-9 rounded-md border-0 px-3 text-sm font-semibold', mode === value ? 'bg-card shadow-sm' : 'bg-transparent text-muted-foreground')}
    disabled={busy || result !== null} onClick={() => { setMode(value); setError(''); }} type="button">{label}</button>;

  return <Dialog busy={busy} description="Cada colaborador entra com o login e a senha que você definir aqui." onClose={result ? () => void finish() : onClose} size="lg" title="Adicionar colaboradores">
    <div className="grid gap-4">
      <div className="inline-flex gap-1 justify-self-start rounded-lg bg-muted p-1" role="group">{tab('single', 'Um colaborador')}{tab('sheet', 'Importar planilha')}</div>
      <ErrorNote>{error}</ErrorNote>

      {mode === 'single'
        ? (result
          ? <div className="grid gap-4">
            <p className="m-0 text-sm font-medium text-success" role="status">{singleMessage}</p>
            <DialogActions><Button onClick={() => void finish()}>Concluir</Button></DialogActions>
          </div>
          : <SingleCollaboratorForm busy={busy} fields={fields} mine={unitScope.mine} onClose={onClose} onSubmit={createOne} />)
        : <SheetImportPanel busy={busy} fields={fields} onClose={onClose} onFinish={() => void finish()} result={result} setError={setError} sheet={sheet} unitScope={unitScope} />}
    </div>
  </Dialog>;
}
