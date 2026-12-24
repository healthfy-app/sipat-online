import DayGameRow from './DayGameRow';
import DayVideoRow from './DayVideoRow';
import { daySteps, maxVideoRows, type Catalog } from '@/sipatBuilder/model';

/** The day in the participant's order: each game right after the video it comes after (before the first, at the top). */
export default function DayContent({ dayIndex, videoIds, games, catalog, editable, gamesEditable, onVideos, onMoveGame, onOpenGame, onRemoveGame }: {
  dayIndex: number; videoIds: string[]; games: { id: string; afterVideo: number }[]; catalog: Catalog; editable: boolean; gamesEditable: boolean;
  /** The new list of videos of the day; only when they are editable. */
  onVideos?: (videoIds: string[]) => void;
  onMoveGame?: (gameId: string, delta: -1 | 1) => void; onOpenGame?: (gameId: string) => void; onRemoveGame?: (gameId: string) => void;
}) {
  const full = videoIds.length >= maxVideoRows;
  const move = (from: number, to: number) => {
    const next = [...videoIds];
    const [item] = next.splice(from, 1);
    next.splice(to, 0, item);
    onVideos!(next);
  };
  const steps = daySteps(videoIds, games);

  return <div aria-label={`Conteúdo do dia ${dayIndex + 1}`} className="grid grid-cols-[minmax(0,1fr)] content-start gap-1 min-[761px]:h-0 min-[761px]:min-h-60 min-[761px]:grow short:min-h-30 overflow-y-auto pr-0.5 [scrollbar-width:thin] max-[760px]:order-2 max-[760px]:gap-1.5 max-[760px]:overflow-visible max-[760px]:pr-0" role="group">
    <ol className="m-0 grid list-none grid-cols-[minmax(0,1fr)] gap-1 p-0">
      {steps.map((step, position) => {
        if (step.kind === 'game') return <DayGameRow dayIndex={dayIndex} editable={gamesEditable} first={position === 0} gameId={step.id} key={step.key} last={position === steps.length - 1}
          onMoveGame={onMoveGame} onOpenGame={onOpenGame} onRemoveGame={onRemoveGame} title={catalog.games.get(step.id)?.title} />;
        const { id, index } = step;
        return <DayVideoRow dayIndex={dayIndex} editable={editable} index={index} key={id} last={index === videoIds.length - 1} onMove={move}
          onRemove={() => onVideos!(videoIds.filter(item => item !== id))} video={catalog.videos.get(id)} />;
      })}
    </ol>
    {editable && full && <p className="m-0 px-1 text-[0.6875rem] text-muted-foreground">Limite de {maxVideoRows} vídeos por dia.</p>}
  </div>;
}
