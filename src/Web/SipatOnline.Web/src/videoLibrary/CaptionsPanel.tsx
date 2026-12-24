import { Captions, ChevronDown, Languages, Pause, Play } from 'lucide-react';
import { useState } from 'react';
import { Button } from '@/components/ui/button';
import { cn } from '@/lib/utils';
import CaptionsBreakdown from './CaptionsBreakdown';
import { heldUntil } from './captionsStatus';
import CaptionsStrip from './CaptionsStrip';
import { useCaptionQueue } from './useCaptionQueue';

/**
 * The subtitles of the library, for the operation: one quiet strip with how many videos already have them, the one
 * being made now and a button to pause the queue. The queue goes one video at a time, slowly; `refresh` changes
 * when a video is put in it from the page, so the strip follows right away.
 */
export default function CaptionsPanel({ refresh }: { refresh: number }) {
  // the breakdown below the strip, video by video
  const [open, setOpen] = useState(false);
  const { progress, error, busy, loads, load, togglePause, translate } = useCaptionQueue(refresh);

  if (!progress) return error ? <p className="m-0 text-sm text-muted-foreground">Legendas: {error}</p> : null;

  const spanish = progress.translations.find(item => item.language === 'es');
  const toTranslate = Math.max(0, progress.captioned - (spanish ? spanish.ready + spanish.queued : 0));

  return <section aria-label="Legendas dos vídeos" className="flex flex-wrap items-center gap-x-4 gap-y-3 rounded-2xl border border-edge bg-card px-4 py-3 shadow-[0_1px_2px_--alpha(var(--color-forest)/5%)]">
    <span className={cn('grid size-10 shrink-0 place-items-center rounded-xl', progress.configured && !progress.paused && !heldUntil(progress) ? 'bg-accent text-primary' : 'bg-muted text-muted-foreground')}>
      <Captions aria-hidden="true" className="size-5" />
    </span>
    <CaptionsStrip progress={progress} />
    <div className="flex gap-2 max-sm:w-full">
      <Button aria-expanded={open} className="max-sm:flex-1" onClick={() => setOpen(value => !value)} size="sm" variant="ghost">
        Detalhes <ChevronDown className={cn('transition-transform duration-200', open && 'rotate-180')} />
      </Button>
      {progress.configured && toTranslate > 0 && <Button className="max-sm:flex-1" disabled={busy} onClick={() => void translate()} size="sm" title="Traduz para espanhol as legendas em português que ainda não têm tradução" variant="outline">
        <Languages /> Traduzir para espanhol
      </Button>}
      {progress.configured && <Button className="max-sm:flex-1" disabled={busy} onClick={() => void togglePause()} size="sm" variant="outline">
        {progress.paused ? <><Play /> Retomar</> : <><Pause /> Pausar</>}
      </Button>}
    </div>
    {open && <div className="basis-full border-t border-edge pt-3">
      <CaptionsBreakdown onAsked={() => void load()} refresh={loads} />
    </div>}
  </section>;
}
