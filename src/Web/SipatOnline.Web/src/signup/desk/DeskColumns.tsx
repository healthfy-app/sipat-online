import type { ReactNode, Ref } from 'react';
import type { SignupDesk } from '@/api';
import { whole } from '@/lib/format';
import { cn } from '@/lib/utils';
import { SignupLinksPanel } from './SignupLinksPanel';
import { SignupQueuePanel } from './SignupQueuePanel';
import { SignupRosterPanel } from '@/signup/roster/SignupRosterPanel';

/** One of the three parts of the signup: its name and count stay, and what it has scrolls under them. */
function Column({ label, count, urgent = false, ref, children }: { label: string; count: number; urgent?: boolean; ref?: Ref<HTMLElement>; children: ReactNode }) {
  return <section aria-label={label} className="flex min-w-0 scroll-mt-6 flex-col xl:min-h-0" ref={ref}>
    <h2 className="m-0 flex shrink-0 items-center gap-2 border-b border-border pb-2.5 text-[0.9375rem] leading-snug font-semibold">
      {label} <span className={cn('min-w-6 rounded-full px-1.5 py-px text-center text-xs tabular-nums', urgent ? 'bg-signal font-bold text-on-signal' : 'bg-muted font-medium text-muted-foreground')}>{whole(count)}</span>
    </h2>
    {/* the room around it is for the shadow of the cards, that the scroll would cut */}
    <div className="-mx-1 grid flex-1 grid-cols-[minmax(0,1fr)] px-1 pt-4 pb-2 xl:min-h-0 xl:overflow-y-auto xl:[scrollbar-width:thin]">{children}</div>
  </section>;
}

/** The links, who is waiting and the HR list, side by side. */
export function DeskColumns({ desk, mine, identity, origin, creating, onCreating, adding, onAdding, load, onChanged, linksRef, listRef }: {
  desk: SignupDesk; mine: boolean;
  /** Whose badge and poster it is. */
  identity: { company: string; logo: string | null };
  /** The company's own address. */
  origin: string;
  creating: boolean; onCreating: (open: boolean) => void; adding: boolean; onAdding: (open: boolean) => void;
  load: () => Promise<void>;
  /** Reads again and tells who else counts the ones waiting. */
  onChanged: () => Promise<void>;
  linksRef: Ref<HTMLElement>; listRef: Ref<HTMLElement>;
}) {
  return <div className={cn('grid gap-x-6 gap-y-8 xl:min-h-0 xl:flex-1 xl:grid-rows-[minmax(0,1fr)]', mine ? 'xl:grid-cols-2' : 'xl:grid-cols-3')}>
    <Column count={desk.links.length} label="Links" ref={linksRef}><SignupLinksPanel color={desk.primaryColor} company={identity.company} creating={creating} desk={desk} logo={identity.logo} onChanged={onChanged} onCreating={onCreating} origin={origin} /></Column>
    <Column count={desk.waiting} label="Esperando" urgent={desk.waiting > 0}><SignupQueuePanel color={desk.primaryColor} company={identity.company} logo={identity.logo} onChanged={() => void load()} /></Column>
    {!mine && <Column count={desk.rosterTotal} label="Lista do RH" ref={listRef}><SignupRosterPanel adding={adding} onAdding={onAdding} onChanged={load} /></Column>}
  </div>;
}
