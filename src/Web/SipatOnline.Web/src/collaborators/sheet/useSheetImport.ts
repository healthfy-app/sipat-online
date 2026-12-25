import { useState, type ChangeEvent } from 'react';
import { brasiliaToday } from '@/access/dates';
import { importParticipants, type ImportResult } from '@/api';
import { askCompanyAddress } from '@/companies/insideCompanyAddress';
import { serializeCredentialCsv } from '@/collaborators/participantCsv';
import type { useUnitScope } from '@/trainings/audience/unitScope';
import { chunksOf, later, stopMessage, sum, type Preview } from './collaboratorImport';
import { downloadCsv } from './csvFile';
import { IMPORT_SAVE_CHUNK, MAX_IMPORT_BYTES, missingInRow, readSheet } from './importSheet';
import { getErrorMessage } from '@/lib/errorMessage';

/**
 * The load of the HR sheet: read and previewed on the server, then saved in chunks. What is busy, the error and what was
 * saved belong to the dialog, which the form of one person shares.
 */
export function useSheetImport({ companyId, unitScope, mustChoose, result, setResult, setBusy, setError }: {
  companyId: string | undefined; unitScope: ReturnType<typeof useUnitScope>; mustChoose: boolean;
  result: ImportResult | null; setResult: (result: ImportResult) => void; setBusy: (busy: boolean) => void; setError: (error: string) => void;
}) {
  const [makingTemplate, setMakingTemplate] = useState(false);
  const [fileName, setFileName] = useState('');
  const [fileError, setFileError] = useState('');
  const [preview, setPreview] = useState<Preview | null>(null);
  const [savedChunks, setSavedChunks] = useState(0);
  const [stoppedAt, setStoppedAt] = useState<number | null>(null);
  const [saving, setSaving] = useState<{ saved: number; total: number } | null>(null);
  const [passwords, setPasswords] = useState<Map<number, string>>(new Map());
  const [downloaded, setDownloaded] = useState(false);
  const scopeUnit = unitScope.unit?.name ?? null;
  const [scopeNote, setScopeNote] = useState<{ filled: number; other: number } | null>(null);
  // where the people the sheet leaves without a unit go: one of them, none for now (said), or nothing chosen yet
  const [destination, setDestination] = useState('');
  const defaultUnitId = unitScope.unitId ?? (destination === '' || destination === later ? null : destination);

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
    downloadCsv(`acessos-colaboradores-${brasiliaToday()}.csv`, serializeCredentialCsv(entries, `${await askCompanyAddress()}/login`));
    setDownloaded(true); setError(stoppedAt === null ? '' : stopMessage(stoppedAt));
  }

  return {
    makingTemplate, setMakingTemplate, fileName, fileError, setFileError, preview, savedChunks, stoppedAt, saving, downloaded,
    scopeUnit, scopeNote, destination, chooseFile, choose, save, downloadCredentials,
  };
}
