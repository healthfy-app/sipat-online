import { FileSpreadsheet } from 'lucide-react';
import type { ImportResult } from '@/api';
import { Button } from '@/components/ui/button';
import { DialogActions } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { NativeSelect } from '@/components/ui/input';
import { pluralize } from '@/courseEditor/courseFormat';
import { cn } from '@/lib/utils';
import type { useUnitScope } from '@/trainings/unitScope';
import { chunksOf } from './collaboratorImport';
import { MAX_IMPORT_ROWS } from './importSheet';
import { downloadTemplate } from './importTemplate';
import SheetPreview from './SheetPreview';
import type { useCollaboratorForm } from './useCollaboratorForm';
import type { useSheetImport } from './useSheetImport';
import { getErrorMessage } from '@/lib/errorMessage';

/** Many collaborators from the HR sheet: the model, the file, what it will do, and what was saved. */
export default function SheetImportPanel({ sheet, fields: { registry, activeUnits, mustChoose }, unitScope, result, busy, setError, onClose, onFinish }: {
  sheet: ReturnType<typeof useSheetImport>; fields: ReturnType<typeof useCollaboratorForm>; unitScope: ReturnType<typeof useUnitScope>;
  result: ImportResult | null; busy: boolean; setError: (error: string) => void; onClose: () => void; onFinish: () => void;
}) {
  const {
    makingTemplate, setMakingTemplate, fileName, fileError, setFileError, preview, savedChunks, stoppedAt, saving, downloaded,
    destination, chooseFile, choose, downloadCredentials,
  } = sheet;
  const counts = preview?.result;
  const rejected = preview ? [...preview.refused, ...preview.result.rejected].sort((a, b) => a.row - b.row) : [];
  // the people without a unit wait for someone to say where they go, or that it is for later
  const unsaid = !!preview && preview.unplaced > 0 && !unitScope.unitId && destination === '';
  const complete = preview !== null && savedChunks === chunksOf(preview.rows).length;

  return <div className="grid gap-4">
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
        {activeUnits.map(unit => <option data-no-translate key={unit.id} value={unit.id}>{unit.name}</option>)}
      </NativeSelect>
    </Field>}
    {!result && <Field hint="Quem já está cadastrado é atualizado com a planilha, inclusive a senha. Célula vazia não apaga o que já está cadastrado." htmlFor="add-sheet" label="Planilha">
      <input accept=".csv,.xlsx" disabled={busy || (mustChoose && destination === '')} id="add-sheet" onChange={event => void chooseFile(event)} type="file" />
    </Field>}
    {fileName && !result && <p className="m-0 text-sm text-muted-foreground" data-no-translate>{fileName}</p>}
    {fileError && <p className="m-0 text-sm font-medium text-destructive" role="alert">{fileError}</p>}
    {preview && !result && <SheetPreview activeUnits={activeUnits} busy={busy} mustChoose={mustChoose} preview={preview} rejected={rejected} sheet={sheet} unitScope={unitScope} />}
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
      <Button disabled={busy} onClick={result ? () => onFinish() : onClose} variant="outline">{result ? 'Concluir' : 'Cancelar'}</Button>
      {!result && <Button disabled={busy || !counts || counts.created + counts.updated === 0 || unsaid} onClick={() => void sheet.save()}>
        {busy ? 'Aguarde...' : 'Confirmar carga'}
      </Button>}
      {stoppedAt !== null && <Button disabled={busy} onClick={() => void sheet.save()}>Tentar de novo</Button>}
    </DialogActions>
  </div>;
}
