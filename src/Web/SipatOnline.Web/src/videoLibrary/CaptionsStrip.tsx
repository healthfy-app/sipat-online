import type { CaptionProgress } from '@/api';
import { pluralize } from '@/courseEditor/courseFormat';
import { cn } from '@/lib/utils';
import { captionsStatus, heldUntil } from './captionsStatus';

/** How far the library's subtitles are: the counts, the bar and what the queue is doing. */
export default function CaptionsStrip({ progress }: { progress: CaptionProgress }) {
  const done = progress.captioned + progress.withoutSpeech;
  const percent = progress.total > 0 ? Math.round((done / progress.total) * 100) : 0;
  const held = heldUntil(progress);

  return <div className="grid min-w-0 flex-[1_1_16rem] gap-1.5">
    <div className="flex items-baseline gap-2">
      <strong className="text-[0.9375rem] font-extrabold tracking-[-0.01em] text-forest">Legendas</strong>
      <CaptionsCounts done={done} progress={progress} />
      <span className="ml-auto text-sm font-semibold tabular-nums text-forest">{percent}%</span>
    </div>
    <div aria-label={`${percent}% dos vídeos com legenda`} aria-valuemax={100} aria-valuemin={0} aria-valuenow={percent}
      className="h-1.5 overflow-hidden rounded-full bg-muted" role="progressbar">
      <div className={cn('h-full rounded-full transition-[width] duration-700 ease-out', progress.paused || held ? 'bg-warning' : 'bg-primary')}
        style={{ width: `${Math.max(percent > 0 ? 2 : 0, percent)}%` }} />
    </div>
    <p aria-live="polite" className="m-0 flex min-w-0 items-center gap-2 text-[0.8125rem] text-muted-foreground">
      {progress.currentVideoId && !progress.paused && <span aria-hidden="true" className="relative flex size-2 shrink-0">
        <span className="absolute inline-flex size-full rounded-full bg-primary/50 motion-safe:animate-ping" />
        <span className="relative inline-flex size-2 rounded-full bg-primary" />
      </span>}
      <span className={cn('min-w-0', held && !progress.paused ? 'font-medium text-warning' : 'truncate')}>{captionsStatus(progress)}</span>
    </p>
  </div>;
}

function CaptionsCounts({ progress, done }: { progress: CaptionProgress; done: number }) {
  // Spanish first: the one language the library is translated to for now
  const spanish = progress.translations.find(item => item.language === 'es');
  // Libras is made by itself for every captioned video: only its count is shown
  const libras = progress.translations.find(item => item.language === 'libras');

  return <span className="text-sm tabular-nums text-muted-foreground">
    {done} de {pluralize(progress.total, 'vídeo', 'vídeos')}
    {progress.withoutSpeech > 0 && <span title="Vídeos só com música: não há fala para legendar"> · {progress.withoutSpeech} sem fala</span>}
    {progress.failed > 0 && <span className="text-destructive"> · {progress.failed} com erro</span>}
    {spanish && (spanish.ready > 0 || spanish.queued > 0) && <span> · {spanish.ready} em espanhol{spanish.queued > 0 && ` (${spanish.queued} na fila)`}</span>}
    {libras && (libras.ready > 0 || libras.queued > 0) && <span> · {libras.ready} em Libras{libras.queued > 0 && ` (${libras.queued} na fila)`}</span>}
    {spanish && spanish.failed > 0 && <span className="text-destructive"> · {spanish.failed} traduções com erro</span>}
  </span>;
}
