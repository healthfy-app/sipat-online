import { CirclePlus } from 'lucide-react';
import { useState, type Ref } from 'react';
import type { PlatformCourse, PlatformCourseStatus } from '@/api';
import { Button } from '@/components/ui/button';
import { cn } from '@/lib/utils';
import { metalButton } from '@/plans/metal';
import { planOf, whereItIs } from '@/plans/offers';
import { formatDuration, houseVideos, pluralize } from './courseFormat';
import { gamesIn, type LessonGroup } from './courseTrack';
import { noLocks, type EditorLocks, type OutlineActions } from './outlineContract';
import OutlineGroup from './OutlineGroup';
import OutlineHeader from './OutlineHeader';

const editorPanel = 'relative z-[1] flex min-h-0 min-w-0 flex-col overflow-y-auto bg-card shadow-panel max-[1180px]:min-h-auto max-[1180px]:overflow-visible';

/**
 * The training as a list: its títulos, and in each the videos and the games in the order the participant gets them.
 * It is where things go in and out and change places; what the item in hand has inside is over the preview.
 */
export default function CourseOutlinePanel({
  course,
  status,
  title,
  headingRef,
  groups,
  selectedKey,
  busy,
  actions,
  week = false,
  locks = noLocks,
  onCover,
  onRename,
}: {
  course: PlatformCourse;
  status: PlatformCourseStatus;
  title: string;
  headingRef: Ref<HTMLHeadingElement>;
  groups: LessonGroup[];
  selectedKey: string | null;
  busy: boolean;
  actions: OutlineActions;
  /** The week of a SIPAT: no status to publish and nothing to duplicate, each título is a day. */
  week?: boolean;
  /** What the company's plan does not let it change here; the operation has no locks. */
  locks?: EditorLocks;
  /** Opens the cover of the training (a company's training has no Configurar step to change it in). */
  onCover?: () => void;
  /** Keeps a new name of a company's training, changed in its title. */
  onRename?: (title: string) => Promise<void>;
}) {
  const house = houseVideos(course.videos);
  const totalMilliseconds = house.reduce((total, video) => total + video.durationMilliseconds, 0);
  const flatItems = groups.flatMap((group) => group.items);
  const gameCount = gamesIn(flatItems);
  const flatVideoIds = flatItems.flatMap((item) => (item.kind === 'video' ? [item.video.id] : []));
  const [collapsed, setCollapsed] = useState<ReadonlySet<string>>(() => new Set());
  const toggleGroup = (key: string) => setCollapsed((current) => {
    const next = new Set(current);
    if (next.has(key)) next.delete(key); else next.add(key);
    return next;
  });

  const tasting = locks.grid && !!locks.onLocked;
  const gridBusy = busy || (locks.grid && !tasting);
  const actBusy = busy || locks.activities;
  // one line saying what the plan leaves out, instead of a note on every disabled control
  const lockNote = locks.grid
    ? 'Neste plano o treinamento é só para visualizar.'
    : locks.activities ? `Perguntas, atividades e jogos estão disponíveis ${whereItIs('games')}.` : '';
  return (
    <section aria-labelledby="ce-track-title" className={editorPanel}>
      <OutlineHeader actions={actions} busy={busy} course={course} headingRef={headingRef} locks={locks} onCover={onCover} onRename={onRename} status={status} title={title} week={week} />

      <div className="flex flex-wrap items-baseline justify-between gap-x-3 gap-y-0.5 border-b border-border px-4 py-2.5 text-xs text-muted-foreground">
        <h2 className="m-0 text-xs font-medium text-muted-foreground" id="ce-track-title">Vídeos do treinamento</h2>
        {flatItems.length > 0 && (
          <span className="tabular-nums">
            {pluralize(groups.length, 'título', 'títulos')} · {formatDuration(totalMilliseconds)}{gameCount > 0 && ` · ${pluralize(gameCount, 'jogo', 'jogos')}`}
          </span>
        )}
      </div>

      {tasting && <div className="grid justify-items-start gap-2.5 border-b border-border bg-forest-deep bg-[radial-gradient(120%_160%_at_100%_0%,var(--color-forest-glow)_0%,var(--color-forest)_46%,var(--color-forest-deep)_100%)] px-4 py-3.5 text-white" role="status">
        <p className="m-0 text-sm leading-snug font-semibold">Este conteúdo está disponível {whereItIs('grid')}</p>
        <p className="m-0 text-xs leading-snug text-white/75">Pode mexer à vontade: é uma demonstração, e nada fica salvo.</p>
        <button className={cn('m-0 inline-flex min-h-9 cursor-pointer items-center rounded-lg border-0 px-3.5 text-[0.8125rem] font-bold focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-white', metalButton[planOf('grid')])} onClick={() => locks.onLocked?.('grid')} type="button">Fazer upgrade para o {planOf('grid')}</button>
      </div>}
      {lockNote && !tasting && <p className="m-0 border-b border-border bg-muted px-4 py-2 text-xs leading-snug text-muted-foreground" role="status">{lockNote}</p>}
      {flatItems.length === 0 ? (
        <div className="m-4 grid justify-items-start gap-3 rounded-md border border-dashed border-input p-4 text-sm leading-relaxed text-muted-foreground">
          <p className="m-0">Este treinamento ainda não tem vídeos. Escolha os vídeos do dia na biblioteca.</p>
          <Button disabled={gridBusy} onClick={() => actions.onAddVideo('')} size="sm">Adicionar vídeo</Button>
        </div>
      ) : (
        <div className="grid gap-2 p-3">
          {groups.map((group, groupIndex) => {
            const groupKey = group.id || String(groupIndex);
            return <OutlineGroup actBusy={actBusy} actions={actions} busy={busy} flatItems={flatItems} flatVideoIds={flatVideoIds} gridBusy={gridBusy} group={group} groupCount={groups.length}
              groupIndex={groupIndex} isCollapsed={collapsed.has(groupKey)} key={groupKey} locks={locks} onToggle={() => toggleGroup(groupKey)} selectedKey={selectedKey} />;
          })}
          <Button className="justify-self-start" disabled={gridBusy} onClick={actions.onAddLesson} size="sm" variant="outline">
            <CirclePlus /> Novo título
          </Button>
        </div>
      )}

      {!week && <footer className="mt-auto flex border-t border-border px-4 py-3">
        <Button disabled={busy} onClick={actions.onDuplicate} size="sm" variant="outline">Duplicar treinamento</Button>
      </footer>}
    </section>
  );
}
