import type { CSSProperties, ReactNode } from 'react';
import { Input } from '@/components/ui/input';
import { limits } from '@/lib/limits';
import { cn } from '@/lib/utils';
import { type PlanLock, whereItIs } from '@/plans/offers';
import { LockTag } from '@/plans/PlanPieces';
import { columnArrival, phoneCell, phoneField } from '@/sipatBuilder/board/boardCells';
import DayHeadBar from './DayHeadBar';
import { OpeningMark } from '@/sipatBuilder/Opening';
import { isGenericDayTitle, shortDate, type DaySlots } from '@/sipatBuilder/model';
import { subjectColor } from './subjectColors';

/** The head of a day's column: its date and name, what is missing on it and its draws. */
export default function DayHead({ day, index, word, held, undated, locked, readOnly, opensByDay, onlyDay, issues: dayIssues, draws, onDate, onTitle, onRemove, onEdit, onLocked }: {
  day: DaySlots; index: number; word: string; held: boolean; undated: boolean; locked: boolean; readOnly: boolean; opensByDay: boolean; onlyDay: boolean;
  /** What is missing on the day. */
  issues: string[] | undefined;
  draws: ReactNode;
  onDate: (date: string) => void; onTitle: (title: string) => void; onRemove: () => void; onEdit?: () => void; onLocked?: (lock: PlanLock) => void;
}) {
  const color = subjectColor(day.subject);
  const lower = word.toLowerCase();
  const name = `${lower} ${index + 1}`;
  return <div className={cn(columnArrival, '@container grid grid-cols-[minmax(0,1fr)] content-start gap-2 border-r border-b border-border px-1.5 py-2 short:gap-1 short:py-1', phoneCell, 'max-[760px]:mt-4 max-[760px]:gap-3 max-[760px]:border max-[760px]:border-b-0 max-[760px]:rounded-t-2xl max-[760px]:px-4 max-[760px]:py-3 max-[760px]:first:mt-0', dayIssues ? 'bg-destructive-soft' : 'max-[760px]:bg-card')}
    data-day-issue={dayIssues ? true : undefined} data-part="head" role="columnheader"
    style={{ '--i': index, '--order': index * 3, borderTop: `4px solid ${dayIssues ? 'var(--color-destructive)' : color}`, gridColumn: index + 1, gridRow: 1 } as CSSProperties}>
    <DayHeadBar color={color} day={day} held={held} index={index} locked={locked} onDate={onDate} onEdit={onEdit} onLocked={onLocked} onlyDay={onlyDay} onRemove={onRemove}
      readOnly={readOnly} undated={undated} word={word} />
    {held && !undated && <button className={cn('m-0 flex h-9 min-h-9 w-full cursor-pointer items-center gap-2 rounded-md border border-input bg-muted/60 px-3 text-left text-sm tabular-nums text-foreground transition-colors hover:border-primary', phoneField)}
      onClick={() => onLocked?.('stage')} title={`Mudar a data do dia (${whereItIs('stage')})`} type="button"><span className="min-w-0 flex-1 truncate">{shortDate(day.date) || 'Sem data'}</span><LockTag compact lock="stage" /></button>}
    {opensByDay && !undated && <OpeningMark date={day.date} />}
    {held && <button className={cn('m-0 flex min-h-9 w-full cursor-pointer items-center gap-2 rounded-md border border-input bg-muted/60 px-3 py-1.5 text-left text-sm leading-snug font-medium text-foreground transition-colors hover:border-primary', phoneField)}
      onClick={() => onLocked?.('grid')} title={`Mudar o nome do dia (${whereItIs('grid')})`} type="button"><span className="min-w-0 flex-1 break-words" data-no-translate="name">{day.title}</span><LockTag compact lock="grid" /></button>}
    {!held && <Input aria-describedby={dayIssues ? `day-issues-${day.key}` : undefined} aria-invalid={!!dayIssues && !day.title.trim()}
      disabled={readOnly} aria-label={`Título do ${name}`} className={cn('font-medium short:h-8 short:min-h-8', phoneField)} maxLength={limits.dayTitle}
      onChange={event => onTitle(event.target.value)} placeholder={`Slogan do ${lower}`}
      value={isGenericDayTitle(day.title) && day.title.trim() ? `${word} ${index + 1}` : day.title} />}
    {dayIssues && <ul className="m-0 grid list-none gap-0.5 p-0 text-xs font-semibold text-destructive" id={`day-issues-${day.key}`}>
      {dayIssues.map(text => <li key={text}>{text}</li>)}
    </ul>}
    {draws}
  </div>;
}
