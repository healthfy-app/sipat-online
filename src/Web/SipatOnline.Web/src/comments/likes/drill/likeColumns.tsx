import { PersonName } from '@/collaborators/person/PersonName';
import type { RecordColumn } from '@/drill/RecordTable';
import { brasiliaShortMoment, whole } from '@/lib/format';

/** Whose a line is. Without a name, the account is gone. */
interface Someone { person: string | null; login: string | null; company: string | null }

const gone = 'Pessoa removida';

/** Who a line is about; where many companies are together, each one says whose they are. */
export const whoColumn = (many: boolean): RecordColumn<Someone, 'name'> => ({
  key: 'name', label: 'Colaborador', by: row => row.person ?? gone,
  show: row => (row.person === null ? <span className="text-muted-foreground">{gone}</span>
    : <PersonName login={[row.login, many && row.company].filter(Boolean).join(' · ')} name={row.person} />),
});

/** When it was, in Brasília; the latest first. */
export const whenColumn = <Row, Key extends string>(key: Key, label: string, of: (row: Row) => string, className?: string): RecordColumn<Row, Key> => ({
  key, label, by: row => Date.parse(of(row)), show: row => brasiliaShortMoment(of(row)), first: 'descending', className: `whitespace-nowrap text-right tabular-nums ${className ?? ''}`,
});

export const countColumn = <Row, Key extends string>(key: Key, label: string, of: (row: Row) => number): RecordColumn<Row, Key> => ({
  key, label, by: of, show: row => whole(of(row)), first: 'descending', className: 'text-right tabular-nums',
});

/** What somebody wrote, and the video it is about when the list is of more than one. */
export function Quote({ words, video }: { words: string | null; video?: string }) {
  return (
    <span className="grid min-w-0 gap-0.5">
      {words && <span className="line-clamp-4 leading-relaxed whitespace-pre-wrap [overflow-wrap:anywhere]" data-no-translate>“{words}”</span>}
      {video && <span className="text-xs text-muted-foreground [overflow-wrap:anywhere]" data-no-translate>{video}</span>}
    </span>
  );
}
