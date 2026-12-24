import { AlertCircle, Check, ChevronDown, CloudUpload, History, Pause, Play, WifiOff, X } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { cn } from '@/lib/utils';
import type { TrayView } from './trayView';
import { clearFinishedUploads, pauseAllUploads, resumeAllUploads } from './uploadQueue';

/** The head of the panel: what is going on, pause or continue all, open or close the list, and the bar of the whole queue. */
export default function TrayHeader({ view, listed, isOpen, onToggle }: {
  view: TrayView;
  /** How many uploads the list has. */
  listed: number;
  isOpen: boolean; onToggle: () => void;
}) {
  const { active, moving, overall, allPaused, title, detail, tone } = view;
  return (
    <>
      <header className="flex items-center gap-3 py-3 pr-2 pl-4">
        <span className={cn(
          'grid size-9 shrink-0 place-items-center rounded-full',
          tone === 'warning' ? 'bg-warning-soft text-warning' : tone === 'error' ? 'bg-destructive-soft text-destructive' : 'bg-accent text-primary',
        )}>
          {tone === 'warning' ? <WifiOff aria-hidden="true" className="size-[1.125rem]" />
            : tone === 'error' ? <AlertCircle aria-hidden="true" className="size-[1.125rem]" />
              : listed === 0 ? <History aria-hidden="true" className="size-[1.125rem]" />
                : active > 0 ? <CloudUpload aria-hidden="true" className={cn('size-[1.125rem]', moving > 0 && 'animate-pulse')} />
                  : <Check aria-hidden="true" className="size-[1.125rem]" />}
        </span>
        <button
          aria-expanded={isOpen}
          className="grid min-w-0 flex-1 cursor-pointer gap-0.5 border-0 bg-transparent p-0 text-left text-foreground"
          onClick={onToggle}
          type="button"
        >
          <strong aria-live="polite" className="truncate text-sm leading-tight">{title}</strong>
          <span className="truncate text-xs text-muted-foreground tabular-nums">{detail}</span>
        </button>
        {active > 0 && (
          <Button aria-label={allPaused ? 'Continuar todos os envios' : 'Pausar todos os envios'} className="max-[640px]:size-10"
            onClick={allPaused ? resumeAllUploads : pauseAllUploads} size="icon-sm" variant="ghost">
            {allPaused ? <Play /> : <Pause />}
          </Button>
        )}
        <Button aria-expanded={isOpen} aria-label={isOpen ? 'Recolher lista de envios' : 'Mostrar lista de envios'}
          className="max-[640px]:size-10" onClick={onToggle} size="icon-sm" variant="ghost">
          <ChevronDown className={cn('transition-transform duration-200', !isOpen && 'rotate-180')} />
        </Button>
        {active === 0 && listed > 0 && (
          <Button aria-label="Fechar painel de envios" className="max-[640px]:size-10" onClick={clearFinishedUploads} size="icon-sm" variant="ghost">
            <X />
          </Button>
        )}
      </header>

      {listed > 0 && (
        <div aria-hidden="true" className="h-1 bg-border/60">
          <div className={cn(
            'h-full transition-[width] duration-500 ease-out',
            tone === 'warning' || allPaused ? 'bg-signal' : tone === 'error' ? 'bg-destructive' : 'bg-primary',
          )} style={{ width: `${overall}%` }} />
        </div>
      )}
    </>
  );
}
