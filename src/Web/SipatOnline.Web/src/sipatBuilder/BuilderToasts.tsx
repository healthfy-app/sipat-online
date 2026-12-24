import { Undo2, X } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { partWord } from '@/trainings/partWord';
import type { DaySlots } from './model';

/** The passing messages at the bottom of the screen, with the way to put back a day just removed. */
// rises from the bottom edge it lives on; for who asked for less movement it only fades in
const toast = 'pointer-events-auto flex items-center gap-3 rounded-xl bg-foreground py-2 pr-2 pl-4 text-sm text-background shadow-overlay motion-safe:animate-builder-undo motion-reduce:animate-builder-undo-fade';

export default function BuilderToasts({ notice, removed, days, onCloseNotice, onUndo, onCloseRemoved }: {
  notice: string; removed: { day: DaySlots; index: number } | null; days: DaySlots[];
  onCloseNotice: () => void; onUndo: () => void; onCloseRemoved: () => void;
}) {
  return (
    <div className="pointer-events-none fixed bottom-6 left-1/2 z-40 grid -translate-x-1/2 justify-items-center gap-2 max-[760px]:right-4 max-[760px]:bottom-[calc(1rem+env(safe-area-inset-bottom,0px))] max-[760px]:left-4 max-[760px]:translate-x-0 max-[760px]:*:w-full max-[760px]:*:justify-between">
      {notice && <div className={toast} role="status">
        <span>{notice}</span>
        <Button aria-label="Fechar aviso" className="text-background/80 hover:bg-background/15 hover:text-background" onClick={onCloseNotice} size="icon-sm" variant="ghost"><X /></Button>
      </div>}
      {removed && <div className={toast} role="status">
        <span>{removed.day.title.trim() ? `"${removed.day.title.trim()}" removido.` : `${partWord(days.map(day => day.date))} ${removed.index + 1} removido.`}</span>
        <Button className="bg-background/15 text-background hover:bg-background/25 hover:text-background" onClick={onUndo} size="sm" variant="ghost"><Undo2 /> Desfazer</Button>
        <Button aria-label="Fechar aviso" className="text-background/80 hover:bg-background/15 hover:text-background" onClick={onCloseRemoved} size="icon-sm" variant="ghost"><X /></Button>
      </div>}
    </div>
  );
}
