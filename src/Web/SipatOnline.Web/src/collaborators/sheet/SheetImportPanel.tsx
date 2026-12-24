import type { ImportResult } from '@/api';
import type { useUnitScope } from '@/trainings/audience/unitScope';
import { chunksOf } from './collaboratorImport';
import { SheetActions } from './SheetActions';
import { SheetFile } from './SheetFile';
import { SheetOutcome } from './SheetOutcome';
import SheetPreview from './SheetPreview';
import { SheetTemplate } from './SheetTemplate';
import type { useCollaboratorForm } from '@/collaborators/dialogs/useCollaboratorForm';
import type { useSheetImport } from './useSheetImport';
import { getErrorMessage } from '@/lib/errorMessage';

/** Many collaborators from the HR sheet: the model, the file, what it will do, and what was saved. */
export default function SheetImportPanel({ sheet, fields: { registry, activeUnits, mustChoose }, unitScope, result, busy, setError, onClose, onFinish }: {
  sheet: ReturnType<typeof useSheetImport>; fields: ReturnType<typeof useCollaboratorForm>; unitScope: ReturnType<typeof useUnitScope>;
  result: ImportResult | null; busy: boolean; setError: (error: string) => void; onClose: () => void; onFinish: () => void;
}) {
  const { makingTemplate, setMakingTemplate, fileName, fileError, setFileError, preview, savedChunks, stoppedAt, saving, downloaded, destination, downloadCredentials } = sheet;
  const counts = preview?.result;
  const rejected = preview ? [...preview.refused, ...preview.result.rejected].sort((a, b) => a.row - b.row) : [];
  // the people without a unit wait for someone to say where they go, or that it is for later
  const unsaid = !!preview && preview.unplaced > 0 && !unitScope.unitId && destination === '';
  const complete = preview !== null && savedChunks === chunksOf(preview.rows).length;

  return <div className="grid gap-4">
    <SheetTemplate making={makingTemplate} onMaking={setMakingTemplate} onProblem={setFileError} registry={registry} />
    {!result && <SheetFile activeUnits={activeUnits} busy={busy} mustChoose={mustChoose} sheet={sheet} />}
    {fileName && !result && <p className="m-0 text-sm text-muted-foreground" data-no-translate>{fileName}</p>}
    {fileError && <p className="m-0 text-sm font-medium text-destructive" role="alert">{fileError}</p>}
    {preview && !result && <SheetPreview activeUnits={activeUnits} busy={busy} mustChoose={mustChoose} preview={preview} rejected={rejected} sheet={sheet} unitScope={unitScope} />}
    {saving && <p aria-live="polite" className="m-0 text-sm font-medium">Gravando… {saving.saved} de {saving.total}</p>}
    {result && <SheetOutcome busy={busy} complete={complete} downloaded={downloaded} onDownload={() => void downloadCredentials().catch(failure => setError(getErrorMessage(failure)))} result={result} />}
    <SheetActions busy={busy} onClose={onClose} onFinish={onFinish} onSave={() => void sheet.save()} ready={!!counts && counts.created + counts.updated > 0 && !unsaid}
      saved={!!result} stopped={stoppedAt !== null} />
  </div>;
}
