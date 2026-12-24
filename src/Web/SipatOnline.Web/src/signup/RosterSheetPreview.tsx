import type { SignupRosterResult } from '@/api';
import { whole } from '@/lib/format';
import { counts } from './rosterLines';
import type { RosterRead } from './rosterText';

const columnText = { name: 'Nome', registration: 'Login (matrícula)', unit: 'Unidade', sector: 'Setor' };

/** A whole sheet as it was understood, and what it would do to the list, before anything is written. */
export function RosterSheetPreview({ preview, sheet }: { preview: SignupRosterResult; sheet: RosterRead }) {
  return <div aria-live="polite" className="grid gap-3">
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
  </div>;
}
