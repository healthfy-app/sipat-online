import { X } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { DoneNote } from '@/components/ui/note';

/** What was done, and what was refused, over the list while the person goes down it. */
export function EntryNotices({ notice, refusal, onDismiss }: { notice: string; refusal: string; onDismiss: () => void }) {
  // there before there is anything to tell, so that it is read aloud when there is
  return <div className={notice || refusal ? 'sticky top-3 z-20 grid gap-2 max-[860px]:top-[4.5rem]' : 'sr-only'}>
    <DoneNote className="shadow-card" standing>{notice}</DoneNote>
    {refusal && <div className="flex items-start gap-2 rounded-md bg-destructive-soft py-1 pr-1 pl-3 shadow-card" role="alert">
      <p className="m-0 min-w-0 flex-1 py-1.5 text-sm font-medium text-destructive">{refusal}</p>
      <Button aria-label="Fechar o aviso" className="text-destructive hover:bg-destructive/10 hover:text-destructive" onClick={onDismiss} size="icon-sm" variant="ghost"><X aria-hidden="true" /></Button>
    </div>}
  </div>;
}
