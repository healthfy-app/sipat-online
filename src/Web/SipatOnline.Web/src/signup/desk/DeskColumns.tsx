import type { ReactNode, Ref } from 'react';
import type { SignupDesk, SignupLink } from '@/api';
import { whole } from '@/lib/format';
import { cn } from '@/lib/utils';
import { SignupLinksPanel } from './SignupLinksPanel';
import { SignupQueuePanel } from './SignupQueuePanel';
import { SignupRosterPanel } from '@/signup/roster/SignupRosterPanel';
import type { DeskColumns as Columns } from './useDeskColumns';

/** One of the three parts of the signup: its name and count stay, and what it has scrolls under them. `marked`: a number has just led to it. */
function Column({ label, count, urgent = false, marked, ref, children }: {
  label: string; count: number; urgent?: boolean; marked: boolean; ref: Ref<HTMLElement>; children: ReactNode;
}) {
  return <section aria-label={label} className="flex min-w-0 scroll-mt-6 flex-col outline-none xl:min-h-0" ref={ref} tabIndex={-1}>
    <h2 className={cn('m-0 flex shrink-0 items-center gap-2 border-b pb-2.5 text-[0.9375rem] leading-snug font-semibold transition-colors duration-300', marked ? 'border-primary text-primary' : 'border-border')}>
      {label} <span className={cn('min-w-6 rounded-full px-1.5 py-px text-center text-xs tabular-nums', urgent ? 'bg-signal font-bold text-on-signal' : 'bg-muted font-medium text-muted-foreground')}>{whole(count)}</span>
    </h2>
    {/* the room around it is for the shadow of the cards, that the scroll would cut */}
    <div className="-mx-1 grid flex-1 grid-cols-[minmax(0,1fr)] px-1 pt-4 pb-2 xl:min-h-0 xl:overflow-y-auto xl:[scrollbar-width:thin]">{children}</div>
  </section>;
}

/** The links, who is waiting and the HR list, side by side. */
export function DeskColumns({ desk, mine, columns: { refs, marked, onlyOpen, wayIn, missing, show }, identity, origin, creating, onCreating, adding, onAdding, load, onChanged, onWaiting, onPlaces }: {
  desk: SignupDesk; mine: boolean;
  /** What each one is showing. */
  columns: Columns;
  /** Whose badge and poster it is. */
  identity: { company: string; logo: string | null };
  /** The company's own address. */
  origin: string;
  creating: boolean; onCreating: (open: boolean) => void; adding: boolean; onAdding: (open: boolean) => void;
  load: () => Promise<void>;
  /** Reads again and tells who else counts the ones waiting. */
  onChanged: () => Promise<void>;
  /** Shows who is waiting by a link, and who took its places (only who administrates the company). */
  onWaiting: (link: SignupLink) => void; onPlaces?: (link: SignupLink) => void;
}) {
  return <div className={cn('grid gap-x-6 gap-y-8 xl:min-h-0 xl:flex-1 xl:grid-rows-[minmax(0,1fr)]', mine ? 'xl:grid-cols-2' : 'xl:grid-cols-3')}>
    <Column count={desk.links.length} label="Links" marked={marked === 'links'} ref={refs.links}>
      <SignupLinksPanel color={desk.primaryColor} company={identity.company} creating={creating} desk={desk} logo={identity.logo} onAll={() => show('links')} onChanged={onChanged}
        onCreating={onCreating} onlyOpen={onlyOpen} onPlaces={onPlaces} onWaiting={onWaiting} origin={origin} />
    </Column>
    <Column count={desk.waiting} label="Esperando" marked={marked === 'queue'} ref={refs.queue} urgent={desk.waiting > 0}>
      <SignupQueuePanel color={desk.primaryColor} company={identity.company} logo={identity.logo} onChanged={() => void load()} onEveryone={() => show('queue')} wayIn={wayIn} />
    </Column>
    {!mine && <Column count={desk.rosterTotal} label="Lista do RH" marked={marked === 'list'} ref={refs.list}>
      <SignupRosterPanel adding={adding} missing={missing} onAdding={onAdding} onChanged={load} onMissing={which => show('list', { missing: which })} />
    </Column>}
  </div>;
}
