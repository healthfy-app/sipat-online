import { ExternalLink, X } from 'lucide-react';
import { themeLabel, type Subject } from '@/sipatBuilder/model';
import SubjectCover from './SubjectCover';

/** The head of a day with its assunto; a day of videos that came from an importation says so instead. */
export default function DaySubject({ dayIndex, subject, editable, canEditThemes, onClear }: {
  dayIndex: number; subject: Subject | undefined; editable: boolean; canEditThemes: boolean; onClear: () => void;
}) {
  if (!subject) return !editable && <p className="m-0 rounded-md bg-muted px-2 py-1.5 text-xs text-muted-foreground max-[760px]:px-3 max-[760px]:py-2.5 max-[760px]:text-sm">Vídeos vindos de uma importação. <span className="max-[760px]:hidden">Arraste um assunto para trocar.</span><span className="hidden max-[760px]:inline">Escolha um assunto abaixo para trocar.</span></p>;
  return <div className="flex items-center gap-2.5">
    <SubjectCover className="size-11" subject={subject} />
    <div className="grid min-w-0 flex-1 gap-0.5">
      <strong className="line-clamp-2 text-[0.8125rem] leading-tight max-[760px]:text-base" data-no-translate title={themeLabel(subject)}>{subject.title}{subject.option ? <span className="ml-1 font-normal text-muted-foreground">· {subject.option}</span> : null}</strong>
      {canEditThemes && <a className="inline-flex items-center gap-1 justify-self-start text-xs font-semibold text-primary hover:underline max-[760px]:-my-2 max-[760px]:py-2 max-[760px]:text-[0.8125rem]" href={`/platform/courses/${subject.id}/edit`} rel="noreferrer" target="_blank">
        Editar vídeos e jogos <ExternalLink aria-hidden="true" className="size-3" />
      </a>}
    </div>
    <button aria-label={`Tirar o assunto do dia ${dayIndex + 1}`} className="grid size-7 min-h-0 shrink-0 place-items-center rounded-md border-0 bg-transparent p-0 text-muted-foreground hover:bg-muted" onClick={onClear} type="button"><X className="size-4" /></button>
  </div>;
}
