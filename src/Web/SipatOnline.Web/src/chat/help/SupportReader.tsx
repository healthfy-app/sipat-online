import { Headset } from 'lucide-react';
import { useCallback, useRef, useState } from 'react';
import { listSupportDesk, type HelpArticleDraft, type HelpRow, type HelpStatus } from '@/api';
import { useBriefly } from '@/lib/useBriefly';
import { useDebounced } from '@/lib/useDebounced';
import { useWhileSeen } from '@/lib/useWhileSeen';
import { cn } from '@/lib/utils';
import { draftOf, FaqDialog } from './FaqDialog';
import { HelpConversation } from './HelpConversation';
import { operationTalk } from './kinds';
import { supportChanged } from './SupportBadge';
import { SupportQueue, type SupportView } from './SupportQueue';
import { SupportStrip } from './SupportStrip';
import { useHelpList } from './useHelpList';

const EVERY = 20_000;
/**
 * The support of every company, on a wide screen: who waits for the operation, the longest first, and the conversation.
 * What the people of the companies ask their own administration is here to be read: it is where the frequent questions come from.
 */
export function SupportReader() {
  const [view, setView] = useState<SupportView>('waiting');
  const [status, setStatus] = useState<HelpStatus | ''>('');
  const [companyId, setCompanyId] = useState('');
  const [query, setQuery] = useState('');
  const search = useDebounced(query.trim(), 300);
  const [open, setOpen] = useState<HelpRow | null>(null);
  const [draft, setDraft] = useState<HelpArticleDraft | null>(null);
  const [notice, setNotice] = useBriefly('', 4000);
  const drafts = useRef(new Map<string, string>()).current;

  const list = useHelpList(useCallback((offset: number) =>
    listSupportDesk({ view, status: view === 'participants' ? status : '', companyId, q: search, offset }), [view, status, companyId, search]));
  const { load, clear } = list;
  // what arrives meanwhile comes by itself
  useWhileSeen(() => load(0, true), EVERY);

  const choose = (next: SupportView) => { if (next !== view) { setView(next); clear(); setOpen(null); setStatus(''); } };
  const changed = () => { load(0, true); window.dispatchEvent(new Event(supportChanged)); };
  return (
    <section aria-label="Suporte às empresas" className="grid h-[calc(100dvh-16.5rem)] min-h-128 grid-cols-[24rem_minmax(0,1fr)] overflow-hidden rounded-xl bg-card shadow-card max-[980px]:h-[calc(100dvh-13rem)] max-[980px]:grid-cols-1">
      <SupportQueue companyId={companyId} list={list} onCompany={next => { setCompanyId(next); clear(); setOpen(null); }} onOpen={setOpen} onQuery={setQuery}
        onStatus={next => { setStatus(next); clear(); }} onView={choose} open={open} query={query} search={search} status={status} view={view} />
      <div className={cn('flex min-h-0 min-w-0 flex-col', !open && 'max-[980px]:hidden')}>
        {open
          ? <HelpConversation drafts={drafts} id={open.id} key={open.id} onChanged={changed} talk={operationTalk}>
              {(thread, act, busy) => <SupportStrip busy={busy} notice={notice} onBack={() => setOpen(null)} onClose={() => void act(operationTalk.close)} onFaq={() => setDraft(draftOf(thread))} thread={thread} />}
            </HelpConversation>
          : <div className="m-auto grid max-w-72 justify-items-center gap-3 px-4 text-center">
              <span aria-hidden="true" className="grid size-14 place-items-center rounded-full bg-forest text-signal"><Headset className="size-6" /></span>
              <p className="m-0 text-sm leading-relaxed text-muted-foreground">Escolha um pedido para ler a conversa. Você responde como Equipe SIPAT Online.</p>
            </div>}
      </div>
      {draft && <FaqDialog draft={draft} onClose={() => setDraft(null)} onSaved={() => { setDraft(null); setNotice('Pergunta frequente guardada.'); changed(); }} />}
    </section>
  );
}
