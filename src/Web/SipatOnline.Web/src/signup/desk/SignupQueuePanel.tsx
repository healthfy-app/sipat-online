import { useState } from 'react';
import type { SignupWaiting } from '@/api';
import { Button } from '@/components/ui/button';
import { cn } from '@/lib/utils';
import LoadingState from '@/components/LoadingState';
import { DoneNote, ErrorNote } from '@/components/ui/note';
import { useUnitScope } from '@/trainings/audience/unitScope';
import { cascade } from '@/ui/motion';
import CorrectDialog from './CorrectSignupDialog';
import { NobodyWaiting } from './NobodyWaiting';
import { OnlyByWayIn } from './OnlyByWayIn';
import { QueueToolbar } from './QueueToolbar';
import { SelectedSignups } from './SelectedSignups';
import type { WayIn } from './useDeskColumns';
import { useSignupDecisions } from './useSignupDecisions';
import { useSignupQueue } from './useSignupQueue';
import BadgeDialog from './WaitingBadgeDialog';
import { WaitingCard } from './WaitingCard';
import { whole } from '@/lib/format';

/**
 * The people who signed up and wait to be let in, the first to come first. Who matches what the company knows goes in
 * with one button; who does not shows why, and is decided one by one. New people show up by themselves. A coordinator has
 * the ones who said one of their units, and hands back to the administration who is not of it.
 */
export function SignupQueuePanel({ company, logo, color, onChanged, wayIn, onEveryone }: {
  company: string; logo: string | null; color: string | null; onChanged: () => void;
  /** Only who is waiting by one way in, and the way back to everyone. */
  wayIn: WayIn | null; onEveryone: () => void;
}) {
  const { place, mine } = useUnitScope();
  const linkId = wayIn?.id;
  const [working, setWorking] = useState('');
  const [looking, setLooking] = useState<SignupWaiting | null>(null);
  const [correcting, setCorrecting] = useState<SignupWaiting | null>(null);
  const { query, setQuery, search, queue, offset, setOffset, selected, setSelected, error, setError, load } = useSignupQueue({ place, working, linkId });
  const { notice, setNotice, approve, refuse, notMine, approveClean } = useSignupDecisions({ place, linkId, queue, setWorking, setSelected, setError, load, onChanged });

  const items = queue?.items ?? [];
  const chosen = items.filter(item => selected.has(item.id));
  const busy = working !== '';
  const select = (id: string, on: boolean) => setSelected(current => { const next = new Set(current); if (on) next.add(id); else next.delete(id); return next; });

  return <div className="grid content-start gap-4">
    <OnlyByWayIn onEveryone={onEveryone} wayIn={wayIn} />
    <QueueToolbar busy={busy} chosen={chosen.length} onApproveClean={() => void approveClean()} onSearch={setQuery}
      onSelectAll={on => setSelected(on ? new Set(items.map(item => item.id)) : new Set())} query={query} queue={queue} search={search} />
    {queue && !queue.listed && queue.total > 0 && <p className="m-0 text-sm text-muted-foreground">
      Sem a lista do RH não há com o que conferir: olhe cada pessoa antes de liberar.
    </p>}

    <DoneNote standing>{working || notice}</DoneNote>
    <ErrorNote>{error}</ErrorNote>

    {chosen.length > 0 && <SelectedSignups busy={busy} count={chosen.length} mine={mine} onApprove={() => void approve(chosen)} onClear={() => setSelected(new Set())}
      onNotMine={() => void notMine(chosen)} onRefuse={() => void refuse(chosen)} />}

    {!queue && !error && <LoadingState>Carregando quem está esperando...</LoadingState>}
    {queue && queue.total === 0 && <NobodyWaiting color={color} searched={search !== ''} />}

    {items.length > 0 && <ul className={cn('m-0 grid list-none grid-cols-[repeat(auto-fill,minmax(min(100%,20rem),1fr))] gap-3 p-0', cascade)}>
      {items.map(item => <WaitingCard approve={(who, withoutPicture) => void approve(who, withoutPicture)} busy={busy} item={item} key={item.id} mine={mine}
        notMine={who => void notMine(who)} onCorrect={() => setCorrecting(item)} onLook={() => setLooking(item)} onSelect={on => select(item.id, on)}
        refuse={who => void refuse(who)} selected={selected.has(item.id)} />)}
    </ul>}

    {queue && queue.total > items.length && <div className="flex flex-wrap items-center justify-between gap-3 text-sm text-muted-foreground">
      <span>{`${whole(offset + 1)} a ${whole(offset + items.length)} de ${whole(queue.total)}`}</span>
      <div className="flex gap-2">
        <Button disabled={offset === 0 || busy} onClick={() => setOffset(Math.max(0, offset - 60))} size="sm" variant="outline">Anteriores</Button>
        <Button disabled={offset + items.length >= queue.total || busy} onClick={() => setOffset(offset + items.length)} size="sm" variant="outline">Próximas</Button>
      </div>
    </div>}

    {looking && <BadgeDialog color={color} company={company} logo={logo} onApprove={() => approve([looking])} onClose={() => setLooking(null)} onRefuse={() => refuse([looking])} person={looking} />}
    {correcting && <CorrectDialog onClose={() => setCorrecting(null)} onSaved={async () => { setCorrecting(null); setNotice('Dados corrigidos.'); await load(true); }} person={correcting} />}
  </div>;
}
