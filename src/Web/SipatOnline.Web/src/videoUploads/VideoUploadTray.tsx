import { useState } from 'react';
import { cn } from '@/lib/utils';
import InterruptedList from './InterruptedList';
import TrayFooter from './TrayFooter';
import TrayHeader from './TrayHeader';
import { trayView } from './trayView';
import UploadRow from './UploadRow';
import { useUploadQueue } from './uploadQueue';

/**
 * The floating card with the progress of the library uploads, on every page of the portal, so the
 * operator keeps working while the videos go up. On a phone it spans the width and starts collapsed.
 */
export default function VideoUploadTray() {
  const { items, interrupted, online } = useUploadQueue();
  const [isOpen, setIsOpen] = useState(() => typeof window === 'undefined' || typeof window.matchMedia !== 'function'
    || !window.matchMedia('(max-width: 640px)').matches);
  if (items.length === 0 && interrupted.length === 0) return null;

  const view = trayView(items, online);

  return (
    <section
      aria-label="Envio de vídeos"
      className={cn(
        'fixed right-4 bottom-4 z-50 grid w-[24rem] overflow-hidden rounded-2xl border border-border bg-card text-foreground shadow-overlay animate-dialog-in',
        'max-[640px]:inset-x-2 max-[640px]:bottom-[max(0.5rem,env(safe-area-inset-bottom))] max-[640px]:w-auto',
      )}
    >
      <TrayHeader isOpen={isOpen} listed={items.length} onToggle={() => setIsOpen((open) => !open)} view={view} />

      {isOpen && (
        <>
          {interrupted.length > 0 && <InterruptedList interrupted={interrupted} />}

          {items.length > 0 && (
            <ul aria-label="Vídeos do envio" className="m-0 grid max-h-[min(20rem,50vh)] list-none overflow-y-auto overscroll-contain p-0 max-[640px]:max-h-[45vh]">
              {view.sorted.map((item) => <UploadRow item={item} key={item.id} />)}
            </ul>
          )}

          {items.length > 0 && <TrayFooter view={view} />}
        </>
      )}
    </section>
  );
}
