import { noLocks, type EditorLocks } from './CourseOutlinePanel';
import { Clock, Gamepad2, X } from 'lucide-react';
import { useEffect, useState, type ReactNode } from 'react';
import { Button } from '@/components/ui/button';
import { Field } from '@/components/ui/field';
import { Input, Textarea } from '@/components/ui/input';
import { cn } from '@/lib/utils';
import { editorPanel } from './CourseOutlinePanel';
import { isExternal, isExtra } from '@/api';
import { durationLabel, pluralize } from './courseFormat';
import ExtraBadge from './ExtraBadge';
import { gameTypeLabel, type LessonGroup, type TrackItem } from './courseTrack';

export interface PropertiesActions {
  onRenameVideo: (videoId: string, title: string | null) => void;
  onRenameLesson: (lessonId: string, title: string) => void;
  onDescribeLesson: (lessonId: string, description: string) => void;
  onAddVideo: (lessonId: string) => void;
  onRemoveVideo: (videoId: string) => void;
  onManageActivities: () => void;
  onAddActivity: (afterVideoCount: number) => void;
  onAddCheckpoint: (videoId: string) => void;
  onRemoveCheckpoint: (videoId: string, index: number) => void;
}

export default function CoursePropertiesPanel({
  item,
  lesson,
  lessonIndex,
  position,
  total,
  busy,
  actions,
  locks = noLocks,
}: {
  item: TrackItem | undefined;
  lesson: LessonGroup | undefined;
  lessonIndex: number;
  position: number;
  total: number;
  busy: boolean;
  actions: PropertiesActions;
  locks?: EditorLocks;
}) {
  const kind = lesson ? 'AULA' : item?.kind === 'activity' ? 'ATIVIDADE' : 'VÍDEO';
  return (
    <aside aria-label="Propriedades do conteúdo" className={cn(editorPanel, 'max-[1180px]:col-span-full max-[1180px]:border-t max-[1180px]:border-border max-[1180px]:shadow-none')}>
      <header className="flex items-center justify-between gap-2 border-b border-border p-4 text-xs">
        <span className="flex items-center gap-2"><span className="text-[0.6875rem] font-bold tracking-[0.08em] text-primary">{kind}</span>{!lesson && item?.kind === 'video' && isExtra(item.video) && <ExtraBadge />}</span>
        {lesson ? (
          <span className="font-medium tabular-nums text-muted-foreground">{lessonIndex + 1}ª aula</span>
        ) : item && <span className="font-medium tabular-nums text-muted-foreground">{position + 1} de {total}</span>}
      </header>

      <div className="grid content-start gap-4 p-4 max-[1180px]:grid-cols-[repeat(auto-fit,minmax(min(100%,16rem),1fr))]">
        {!item && !lesson && <p className="m-0 text-sm leading-relaxed text-muted-foreground">Crie uma aula e adicione vídeos para começar a montar o treinamento.</p>}

        {lesson && <>
          <CommitField
            disabled={busy || locks.grid}
            id="prop-lesson-title"
            label="Nome da aula"
            onCommit={(value) => value.trim() && actions.onRenameLesson(lesson.id, value.trim())}
            value={lesson.title}
          />
          <CommitField
            disabled={busy || locks.grid}
            id="prop-lesson-description"
            label="Descrição"
            multiline
            onCommit={(value) => actions.onDescribeLesson(lesson.id, value)}
            value={lesson.description ?? ''}
          />
          <Button className="w-full" disabled={busy || locks.grid} onClick={() => actions.onAddVideo(lesson.id)} variant="outline">Adicionar vídeo à aula</Button>
        </>}

        {!lesson && item?.kind === 'video' && <>
          <CommitField
            disabled={busy || locks.grid}
            hint={item.video.libraryTitle && item.video.libraryTitle !== item.title
              ? `Título original na biblioteca: ${item.video.libraryTitle}`
              : 'Muda só neste treinamento; o título da biblioteca continua o mesmo.'}
            id="prop-video-title"
            label="Título do vídeo"
            onCommit={(value) => {
              const next = value.trim();
              if (!next) return;
              actions.onRenameVideo(item.video.id, next === item.video.libraryTitle ? null : next);
            }}
            value={item.title}
          />
          {item.video.libraryTitle && item.video.libraryTitle !== item.title && (
            <Button disabled={busy || locks.grid} onClick={() => actions.onRenameVideo(item.video.id, null)} size="sm" variant="outline">Restaurar título original</Button>
          )}
          <div className="grid grid-cols-2 gap-3">
            <PropField label="Duração">{durationLabel(item.video)}</PropField>
            {!isExternal(item.video) && <PropField label="Jogos no vídeo">{item.checkpoints.length}</PropField>}
          </div>
          {isExternal(item.video)
            ? <p className="m-0 text-xs leading-relaxed text-muted-foreground">{isExtra(item.video)
              ? 'Vídeo extra: sem duração, não conta no progresso nem no certificado.'
              : `Vídeo do ${item.video.provider}: conta no progresso e no certificado.`}</p>
            : null}
          <section aria-label="Jogos deste vídeo" className="grid gap-2 rounded-lg bg-muted/60 p-3">
            <h3 className="m-0 text-[0.8125rem] font-semibold">Jogos deste vídeo</h3>
            {item.checkpoints.length > 0 && (
              <ul className="m-0 grid list-none gap-1 p-0">
                {item.checkpoints.map((checkpoint, index) => (
                  <li className="flex items-center gap-2 rounded-md bg-card px-2 py-1.5 text-[0.8125rem] motion-safe:animate-arrive" key={checkpoint.id}>
                    <span className="shrink-0 rounded bg-accent px-1.5 py-0.5 font-mono text-xs font-semibold tabular-nums text-accent-foreground">{momentLabel(checkpoint.timeMilliseconds)}</span>
                    <span className="min-w-0 flex-1 truncate" title={checkpoint.module.title}>{checkpoint.module.title}</span>
                    <Button aria-label={`Tirar ${checkpoint.module.title} do vídeo`} disabled={busy || locks.activities} onClick={() => actions.onRemoveCheckpoint(item.video.id, index)} size="icon-sm" title="Tirar do vídeo" variant="ghost"><X /></Button>
                  </li>
                ))}
              </ul>
            )}
            <div className="grid grid-cols-2 gap-2">
              {!isExternal(item.video) && <Button disabled={busy || locks.activities} onClick={() => actions.onAddCheckpoint(item.video.id)} size="sm" variant="outline"><Clock /> No meio</Button>}
              <Button className={cn(isExternal(item.video) && 'col-span-2')} disabled={busy || locks.activities} onClick={() => actions.onAddActivity(item.videoIndex + 1)} size="sm" variant="outline"><Gamepad2 /> Depois</Button>
            </div>
            <p className="m-0 text-xs leading-relaxed text-muted-foreground">
              {isExternal(item.video) ? 'O jogo aparece quando o vídeo termina.' : 'No meio, o vídeo pausa no momento escolhido. Depois, o jogo aparece quando o vídeo termina.'}
            </p>
          </section>
          <Button disabled={busy || locks.grid} onClick={() => actions.onRemoveVideo(item.video.id)} variant="ghost">Remover do treinamento</Button>
        </>}

        {!lesson && item?.kind === 'activity' && <>
          <PropField label="Título">{item.module.title}</PropField>
          <div className="grid grid-cols-2 gap-3">
            <PropField label="Tipo">{gameTypeLabel(item.module)}</PropField>
            <PropField label="Posição">
              {item.afterVideoCount === 0 ? 'Antes do 1º vídeo' : `Após o ${item.afterVideoCount}º vídeo`}
            </PropField>
          </div>
          {item.module.questions.length > 0 && (
            <PropField label="Conteúdo">{pluralize(item.module.questions.length, 'pergunta', 'perguntas')}</PropField>
          )}
          <Button disabled={busy || locks.activities} onClick={actions.onManageActivities} variant="outline">Editar atividade</Button>
        </>}

      </div>
    </aside>
  );
}

const momentLabel = (milliseconds: number) => {
  const total = Math.floor(milliseconds / 1000);
  return `${String(Math.floor(total / 60)).padStart(2, '0')}:${String(total % 60).padStart(2, '0')}`;
};

/** Campo que salva ao sair (blur); Esc desfaz. */
function CommitField({ id, label, value, hint, multiline = false, disabled, onCommit }: {
  id: string;
  label: string;
  value: string;
  hint?: string;
  multiline?: boolean;
  disabled: boolean;
  onCommit: (value: string) => void;
}) {
  const [draft, setDraft] = useState(value);
  useEffect(() => { setDraft(value); }, [value]);
  const commit = () => {
    if (draft !== value) onCommit(draft);
  };
  const Control = multiline ? Textarea : Input;
  return (
    <Field hint={hint} htmlFor={id} label={label}>
      <Control
        disabled={disabled}
        id={id}
        maxLength={multiline ? 2000 : 200}
        onBlur={commit}
        onChange={(event) => setDraft(event.target.value)}
        onKeyDown={(event) => {
          if (event.key === 'Escape') setDraft(value);
          if (event.key === 'Enter' && !multiline) event.currentTarget.blur();
        }}
        value={draft}
      />
    </Field>
  );
}

/** Valor somente leitura com o rótulo em aba (assinatura visual do editor). */
function PropField({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div className="flex min-w-0 flex-col items-start">
      <span className="rounded-t-sm border border-b-0 border-input bg-card px-1.5 py-px text-[0.6875rem] font-bold uppercase leading-snug tracking-[0.06em]">
        {label}
      </span>
      <span className="min-h-10 self-stretch rounded-b-sm rounded-tr-sm border border-input px-3.5 pb-1.5 pt-2 text-[0.9375rem] leading-normal tabular-nums [overflow-wrap:anywhere]">
        {children}
      </span>
    </div>
  );
}
