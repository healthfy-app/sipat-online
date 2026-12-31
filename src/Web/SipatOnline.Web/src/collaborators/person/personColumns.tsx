import type { RecordColumn } from '@/drill/RecordTable';
import { PersonName } from './PersonName';

/** Whose a line is. Without a name, the account is gone; a list that does not have the logins says only the names. */
interface Someone { person: string | null; login?: string | null; company?: string | null }

const gone = 'Pessoa removida';

/** Who a line is about; where many companies are together, each one says whose they are. */
export const whoColumn = (many = false): RecordColumn<Someone, 'name'> => ({
  key: 'name', label: 'Colaborador', by: row => row.person ?? gone,
  show: row => (row.person === null ? <span className="text-muted-foreground">{gone}</span>
    : <PersonName login={[row.login, many && row.company].filter(Boolean).join(' · ')} name={row.person} />),
});

/** How much of what they were given they have done, whoever has done the most first. */
export const progressColumn: RecordColumn<{ progressPercentage: number }, 'progress'> = {
  key: 'progress', label: 'Progresso', by: row => row.progressPercentage, show: row => `${row.progressPercentage}%`, first: 'descending', className: 'text-right tabular-nums',
};

/** Where they are, by the name the company gave it. */
export const unitColumn: RecordColumn<{ unit: string | null }, 'unit'> = {
  key: 'unit', label: 'Unidade', by: row => row.unit, show: row => <span data-no-translate>{row.unit}</span>, className: 'max-sm:hidden',
};
export const sectorColumn: RecordColumn<{ sector: string | null }, 'sector'> = {
  key: 'sector', label: 'Setor', by: row => row.sector, show: row => <span data-no-translate>{row.sector}</span>, className: 'max-sm:hidden',
};
