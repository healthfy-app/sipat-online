import { cn } from '@/lib/utils';
import { themeLabel, type Subject } from '@/sipatBuilder/model';
import { phoneSelect } from './phoneSelect';

/** The assunto of the day, picked from a list: the phone's way, and the computer's where nothing else says it. */
export default function DaySubjectChooser({ dayIndex, editable, empty, subject, themes, onChoose }: {
  dayIndex: number; editable: boolean; empty: boolean; subject: Subject | undefined; themes: Subject[]; onChoose: (title: string) => void;
}) {
  return <select aria-label={editable ? `Filtrar os vídeos do dia ${dayIndex + 1} por assunto` : `Assunto do dia ${dayIndex + 1}`} className={cn('h-9 w-full rounded-md border border-input bg-background px-2 text-sm', phoneSelect, 'max-[760px]:order-1',
    editable && !subject && 'min-[761px]:hidden',
    empty ? 'max-[760px]:border-[1.5px] max-[760px]:border-primary max-[760px]:bg-accent max-[760px]:font-bold max-[760px]:text-primary' : 'max-[760px]:border-border max-[760px]:bg-card max-[760px]:font-semibold max-[760px]:text-foreground')} onChange={event => onChoose(event.target.value)} value={subject?.id ?? ''}>
    <option value="">{editable ? (subject ? 'Todos os assuntos' : 'Filtrar por assunto') : subject ? 'Trocar assunto' : 'Escolher assunto'}</option>
    {themes.map(item => <option key={item.id} value={item.id}>{themeLabel(item)}</option>)}
  </select>;
}
