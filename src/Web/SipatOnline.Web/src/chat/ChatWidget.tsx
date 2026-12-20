import { ArrowLeft, Bell, BellOff, ChevronRight, Flag, Headset, LifeBuoy, MessageCircle, MoreHorizontal, ShieldCheck, Trash2, VolumeX, X } from 'lucide-react';
import { useCallback, useEffect, useLayoutEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { Link } from 'react-router-dom';
import {
  acceptChatNotice, dismissChatReport, getChatMessages, getChatState, listChatAudit, listChatMuted, listChatReports, markChatRead,
  partnerActing, readsChatOnly, removeChatMessage, reportChatMessage, sendChatMessage, setChatMuted,
  type ChatAuditLine, type ChatGroup, type ChatMessage, type ChatMuted, type ChatReport, type ChatState, type HelpThread,
} from '@/api';
import { Button } from '@/components/ui/button';
import { cn } from '@/lib/utils';
import { useChatSound } from './chatSound';
import { AskedConversation, AskHome, NewRequest } from './help/AskChannel';
import { DeskConversation, DeskHome } from './help/DeskChannel';
import { plural } from './help/helpText';
import { mark } from './help/HelpPieces';
import { askKind, coordinatorAskKind, supportKind } from './help/kinds';
import { subjectOf, supportSubject } from './help/subjects';
import { Bubble, Composer, DayMark, ground, sameDay, sayError as message } from './parts';
import { hidesAtOnce, kindName, reportKinds } from './reportKinds';

const CLOSED_EVERY = 60_000;
const OPEN_EVERY = 4_000;
/** How many messages back each look asks again, so one saved out of order is not skipped; repeated ones merge by id. */
const OVERLAP = 20;
const MAXIMUM = 2000;

const moment = new Intl.DateTimeFormat('pt-BR', { day: '2-digit', month: '2-digit', hour: '2-digit', minute: '2-digit' });

const auditWords: Record<string, string> = {
  'chat.enabled': 'ligou o chat da empresa',
  'chat.disabled': 'desligou o chat da empresa',
  'chat.unit.enabled': 'ligou o grupo de uma unidade',
  'chat.unit.disabled': 'desligou o grupo de uma unidade',
  'chat.notice.accepted': 'confirmou o aviso do chat',
  'chat.message.removed': 'removeu uma mensagem',
  'chat.message.removed_by_author': 'apagou a própria mensagem',
  'chat.message.reported': 'denunciou uma mensagem',
  'chat.message.refused': 'teve recusada uma mensagem com link ou texto que trava o celular',
  'chat.message.blocked': 'tentou enviar palavra bloqueada',
  'chat.exported': 'exportou conversas',
  'chat.exported_and_preserved': 'exportou e preservou conversas',
  'chat.preservation.released': 'encerrou a preservação de mensagens',
  'chat.report.dismissed': 'analisou uma denúncia e manteve a mensagem',
  'chat.person.muted': 'silenciou',
  'chat.person.unmuted': 'voltou a liberar',
  'chat.group.opened_by_operation': 'entrou num grupo',
};

/** Where one is inside the chat: each place that opens goes over the one before, and "voltar" takes it out. */
type Place =
  | { at: 'list' }
  | { at: 'group'; group: ChatGroup }
  | { at: 'moderation' }
  | { at: 'ask' }
  | { at: 'support' }
  | { at: 'desk' }
  | { at: 'new'; channel: 'ask' | 'support'; subject: string; start?: string; originId?: number }
  | { at: 'request'; channel: 'ask' | 'support' | 'desk'; id: number; draft?: string };

interface Heading { title: string; subtitle: string }

/** The help of a server that does not know it yet: the page of a new version may ask one that is still the old one. */
const noHelp: ChatState['help'] = { asks: false, answers: false, waiting: 0, unread: 0, open: 0 };

/** Has the operation to ask: the administration does. A server that does not say it yet knows no coordinator, who answers and asks. */
const hasSupport = ({ support, answers, asks }: ChatState['help']): boolean => support ?? (answers && !asks);

/** What is new in the help: answers to read and, for the administration, people to answer. */
const helpNews = (state: ChatState): number => state.help.unread + state.help.waiting;

/**
 * The company's chat: a green round button at the bottom right of every page and, opened, the help and the groups the
 * person is in. The help is there in every company; the groups, where they are on. While it is closed it asks once a
 * minute whether something arrived; open in a group, every four seconds. Where there is neither, it shows nothing at all.
 */
export function ChatWidget({ aboveBottomBar = false }: { aboveBottomBar?: boolean }) {
  const [state, setState] = useState<ChatState | null>(null);
  const [open, setOpen] = useState(false);
  const [path, setPath] = useState<Place[]>([]);
  const [heading, setHeading] = useState<Heading | null>(null);
  // what was being written in each place of the help: closing the chat does not lose it
  const drafts = useRef(new Map<string, string>()).current;

  // who has nothing here but the help starts on it
  const alone = state !== null && !state.available && !state.help.answers;
  const place: Place = path.at(-1) ?? (alone ? { at: 'ask' } : { at: 'list' });
  const inHelp = place.at === 'ask' || place.at === 'support' || place.at === 'desk' || place.at === 'new' || place.at === 'request';

  // the help sounds as a group does; before the notice of the groups is confirmed, it is the only one that does
  const heard = useMemo(() => state && {
    ...state, available: true, accepted: true,
    groups: [...(state.accepted || state.operation ? state.groups : []), { id: 'help', name: '', unread: helpNews(state), lastId: 0 }],
  }, [state]);
  const sound = useChatSound(heard, !open ? null : place.at === 'group' ? place.group.id : inHelp ? 'help' : null);
  const [soundSaid, setSoundSaid] = useState('');
  const listening = sound.on && state !== null && (state.available || state.help.answers || state.help.open > 0);

  const refresh = useCallback(() => getChatState().then(next => setState({ ...next, help: readsChatOnly() && !partnerActing() ? noHelp : next.help ?? noHelp }), () => undefined), []);
  const reading = place.at === 'group' || place.at === 'request';
  useEffect(() => {
    void refresh();
    const timer = window.setInterval(() => { if (!document.hidden || listening) void refresh(); }, open && !reading ? 15_000 : CLOSED_EVERY);
    return () => window.clearInterval(timer);
  }, [refresh, open, reading, listening]);
  // what the bell did takes the place of the subtitle for a moment
  useEffect(() => {
    if (!soundSaid) return undefined;
    const timer = window.setTimeout(() => setSoundSaid(''), 2500);
    return () => window.clearTimeout(timer);
  }, [soundSaid]);
  useEffect(() => {
    if (!open) return;
    const close = (event: KeyboardEvent) => { if (event.key === 'Escape') setOpen(false); };
    window.addEventListener('keydown', close);
    return () => window.removeEventListener('keydown', close);
  }, [open]);

  // the place that opens takes the keyboard, unless something in it already asked for it
  const panel = useRef<HTMLElement>(null);
  useEffect(() => { if (open && !panel.current?.contains(document.activeElement)) panel.current?.focus({ preventScroll: true }); }, [open, path]);

  const go = useCallback((next: Place, instead = false) => { setHeading(null); setPath(current => [...(instead ? current.slice(0, -1) : current), next]); }, []);
  const back = () => { setHeading(null); setPath(current => current.slice(0, -1)); void refresh(); };
  /** The conversation says who it is with once it knows. */
  const name = useCallback((thread: HelpThread) => setHeading(thread.asking
    ? { title: subjectOf(thread.subject).name, subtitle: thread.origin ? `Sobre o pedido de ${thread.origin.requester}` : thread.toOperation ? supportKind.title : askKind.subtitle }
    : { title: thread.requester, subtitle: [thread.unit, thread.sector].filter(Boolean).join(' · ') || subjectOf(thread.subject).name }), []);

  if (!state || (!state.available && !state.help.asks && !state.help.answers)) return null;
  const unread = state.groups.reduce((total, item) => total + item.unread, 0) + (state.available && state.moderates ? state.reports : 0) + helpNews(state);
  const version = `${state.help.waiting}.${state.help.unread}.${state.help.open}`;
  // who coordinates a unit answers its people and asks the administrators
  const coordinates = state.help.asks && state.help.answers;
  const asking = coordinates ? coordinatorAskKind : askKind;
  const asked = coordinates ? 'De quem você coordena' : 'Dos colaboradores';
  const support = state.operation ? { title: 'Suporte da empresa', subtitle: 'O que ela pediu à SIPAT Online' } : { title: supportKind.title, subtitle: supportKind.subtitle };
  const said: Heading = heading ?? {
    list: { title: 'Chat', subtitle: readsChatOnly() ? 'Só leitura' : state.operation ? 'Você fala como Equipe SIPAT Online' : state.myName },
    group: place.at === 'group' ? { title: place.group.name, subtitle: place.group.id === 'geral' ? 'Toda a empresa' : 'Grupo da unidade' } : null,
    moderation: { title: 'Moderação', subtitle: state.myName },
    ask: { title: asking.title, subtitle: asking.subtitle },
    desk: { title: 'Pedidos de ajuda', subtitle: asked },
    support,
    new: place.at === 'new' ? { title: 'Novo pedido', subtitle: place.channel === 'ask' ? asking.subtitle : 'À equipe da SIPAT Online' } : null,
    request: { title: 'Pedido', subtitle: '' },
  }[place.at] ?? { title: 'Chat', subtitle: '' };

  return (
    <>
      {!open && (
        <button
          aria-label={unread > 0 ? `Abrir o chat, ${unread} ${unread === 1 ? 'novidade' : 'novidades'}` : 'Abrir o chat'}
          className={cn(
            'fixed right-4 bottom-4 z-40 grid size-14 cursor-pointer place-items-center rounded-full border-0 bg-[#14694b] p-0 text-white',
            'shadow-[0_10px_28px_-8px_rgb(14_42_34/55%)] transition-[transform,background-color] duration-200 ease-out-soft',
            'hover:bg-[#0f5a40] motion-safe:hover:scale-105 active:scale-95 motion-safe:animate-rise-in',
            'focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-[#14694b]',
            aboveBottomBar && 'max-[680px]:bottom-22',
            // never on paper, nor over the controls of the full screen editor
            'print:hidden in-[html:has([data-course-editor])]:hidden',
          )}
          onClick={() => setOpen(true)}
          title={alone ? 'Pedir ajuda' : undefined}
          type="button"
        >
          {state.available ? <MessageCircle aria-hidden="true" className="size-6.5" strokeWidth={2.1} /> : <LifeBuoy aria-hidden="true" className="size-6.5" strokeWidth={2.1} />}
          {unread > 0 && (
            <span className="absolute -top-1 -right-1 grid min-w-5.5 place-items-center rounded-full bg-signal px-1.5 py-0.5 text-[0.6875rem] font-bold leading-none text-[#3d2c00] ring-2 ring-white">
              {unread > 99 ? '99+' : unread}
            </span>
          )}
        </button>
      )}
      {open && (
        <section
          aria-label="Chat da empresa"
          className={cn(
            'fixed right-4 bottom-4 z-50 flex h-[min(38rem,calc(100dvh-2rem))] w-[24rem] flex-col overflow-hidden rounded-2xl bg-card font-sans text-foreground shadow-overlay',
            'motion-safe:animate-rise-in max-[520px]:inset-0 max-[520px]:h-dvh max-[520px]:w-auto max-[520px]:rounded-none outline-none print:hidden',
          )}
          ref={panel}
          role="dialog"
          tabIndex={-1}
        >
          <header className="flex min-h-15 items-center gap-2 bg-[#14694b] px-3 text-white">
            {path.length > 0 && <HeaderButton label="Voltar" onClick={back}><ArrowLeft aria-hidden="true" /></HeaderButton>}
            <div className="grid min-w-0 flex-1 gap-0.5 px-1">
              <strong className="truncate text-[0.9375rem] font-semibold leading-tight">{said.title}</strong>
              <span className="truncate text-xs font-medium text-white/90">
                {soundSaid ? <span className="motion-safe:animate-arrive" key={soundSaid} role="status">{soundSaid}</span> : said.subtitle}
              </span>
            </div>
            <HeaderButton label={sound.on ? 'Desligar o som do chat' : 'Ligar o som do chat'} onClick={() => setSoundSaid(sound.toggle() ? 'Som ligado' : 'Som desligado')}>
              {sound.on ? <Bell aria-hidden="true" /> : <BellOff aria-hidden="true" className="opacity-75" />}
            </HeaderButton>
            <HeaderButton label="Fechar o chat" onClick={() => setOpen(false)}><X aria-hidden="true" /></HeaderButton>
          </header>
          {place.at === 'list' && <Places asking={asking} desk={asked} onPlace={go} state={state} support={support} />}
          {/* the notice is about the groups: asking for help does not wait for it */}
          {(place.at === 'group' || place.at === 'moderation') && !state.accepted && !state.operation && <Notice onAccepted={refresh} />}
          {place.at === 'group' && (state.accepted || state.operation) && <Conversation group={place.group} key={place.group.id} state={state} />}
          {place.at === 'moderation' && (state.accepted || state.operation) && <Moderation audits={state.audits ?? true} onChanged={refresh} />}
          {(place.at === 'ask' || place.at === 'support') && (
            <AskHome key={place.at} kind={place.at === 'ask' ? asking : supportKind} onNew={subject => go({ at: 'new', channel: place.at, subject })}
              onOpen={id => go({ at: 'request', channel: place.at, id })} operation={state.operation} version={version} />
          )}
          {place.at === 'desk' && <DeskHome onOpen={id => go({ at: 'request', channel: 'desk', id })} version={version} />}
          {place.at === 'new' && (
            <NewRequest drafts={drafts} key={`${place.channel}:${place.subject}:${place.originId ?? ''}`} kind={place.channel === 'ask' ? asking : supportKind} originId={place.originId}
              onSent={thread => { go({ at: 'request', channel: place.channel, id: thread.id }, true); void refresh(); }} start={place.start} subject={place.subject} />
          )}
          {place.at === 'request' && place.channel !== 'desk' && (
            <AskedConversation drafts={drafts} id={place.id} kind={place.channel === 'ask' ? asking : supportKind} onChanged={() => void refresh()}
              onOrigin={(id, draft) => go({ at: 'request', channel: 'desk', id, draft })} onThread={name} />
          )}
          {place.at === 'request' && place.channel === 'desk' && (
            <DeskConversation draft={place.draft} drafts={drafts} id={place.id} key={`${place.id}:${place.draft ?? ''}`} onChanged={() => void refresh()} onThread={name}
              onAsk={state.operation || !hasSupport(state.help) ? undefined
                : thread => go({ at: 'new', channel: 'support', subject: supportSubject(thread.subject), originId: thread.id, start: `Pedido de ${thread.requester}: “${thread.messages[0]?.body ?? ''}”\n\n` })}
              onSupport={id => go({ at: 'request', channel: 'support', id })} />
          )}
        </section>
      )}
    </>
  );
}

function HeaderButton({ label, onClick, children }: { label: string; onClick: () => void; children: ReactNode }) {
  return (
    <button aria-label={label} className="grid size-10 shrink-0 cursor-pointer place-items-center rounded-full border-0 bg-transparent p-0 text-white transition-colors hover:bg-white/15 focus-visible:outline-2 focus-visible:outline-white [&_svg]:size-5"
      onClick={onClick} type="button">{children}</button>
  );
}

function Notice({ onAccepted }: { onAccepted: () => Promise<unknown> }) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const accept = async () => {
    setBusy(true);
    try { await acceptChatNotice(); await onAccepted(); } catch (failure) { setError(message(failure)); setBusy(false); }
  };
  return (
    <div className="flex flex-1 flex-col gap-4 overflow-y-auto p-5">
      <h2 className="m-0 text-lg font-semibold tracking-tight">Antes de começar</h2>
      <ul className="m-0 grid list-none gap-3 p-0 text-sm leading-relaxed text-foreground">
        <li><strong>Quem lê:</strong> os colegas do grupo, a administração da sua empresa e a equipe da SIPAT Online, que moderam o chat.</li>
        <li><strong>O que fica guardado:</strong> suas mensagens ficam guardadas por 180 dias e depois são apagadas. Uma mensagem removida some do grupo, mas a moderação ainda a vê nesse prazo. Mensagens de um caso em apuração ficam até ele terminar e podem ser exportadas para quem apura.</li>
        <li><strong>Respeito:</strong> racismo, discriminação, assédio e ameaça são proibidos e podem ser crime. Viu algo? Toque nos três pontos da mensagem e em <em>Denunciar</em>. Seu nome não é mostrado a ninguém.</li>
        <li><strong>Cuidado:</strong> não escreva senha, documento, dado de saúde nem informação de outra pessoa.</li>
      </ul>
      <p className="m-0 text-xs text-muted-foreground">Seus direitos e o contato para pedidos estão no <Link className="text-primary underline underline-offset-2" to="/privacidade">aviso de privacidade</Link>.</p>
      {error && <p className="m-0 text-sm text-destructive" role="alert">{error}</p>}
      <Button className="mt-auto" disabled={busy} onClick={accept} size="lg">{busy ? 'Confirmando…' : 'Li e quero usar o chat'}</Button>
    </div>
  );
}

const placeRow = 'flex min-h-16 w-full cursor-pointer items-center gap-3 border-0 border-b border-border bg-card px-4 py-2.5 text-left text-foreground transition-colors hover:bg-accent/60 focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-ring';

/** A line of the list that opens a channel of the help, marked so it is not taken for one more group. */
function HelpRowButton({ icon: Icon, title, subtitle, news, onOpen }: { icon: typeof LifeBuoy; title: string; subtitle: string; news: string | null; onOpen: () => void }) {
  return (
    <button className={placeRow} onClick={onOpen} type="button">
      <span aria-hidden="true" className={cn(mark, 'size-10')}><Icon className="size-5" /></span>
      <span className="grid min-w-0 flex-1">
        <strong className="truncate text-[0.9375rem] font-semibold">{title}</strong>
        <span className="truncate text-[0.8125rem] text-muted-foreground">{subtitle}</span>
      </span>
      {news
        ? <span className="shrink-0 rounded-full bg-signal px-2 py-1 text-xs leading-none font-bold text-[#3d2c00] tabular-nums">{news}</span>
        : <ChevronRight aria-hidden="true" className="size-4 shrink-0 text-muted-foreground" />}
    </button>
  );
}

/** What there is in the chat: the help first, then the groups the person is in. */
function Places({ state, asking, desk, support, onPlace }: { state: ChatState; asking: Heading; /** Whose requests there are to answer. */ desk: string; support: Heading; onPlace: (place: Place) => void }) {
  const { asks, answers, waiting, unread } = state.help;
  const answered = unread > 0 ? plural(unread, 'resposta nova', 'respostas novas') : null;
  return (
    <div className="flex flex-1 flex-col overflow-y-auto">
      {state.available && state.muted && <p className="m-0 bg-warning-soft px-4 py-2.5 text-[0.8125rem] text-warning" role="status">Você pode ler, mas não pode escrever nos grupos. Fale com a administração da sua empresa.</p>}
      <ul className="m-0 list-none p-0">
        {asks && <li><HelpRowButton icon={LifeBuoy} news={answered} onOpen={() => onPlace({ at: 'ask' })} subtitle={asking.subtitle} title={asking.title} /></li>}
        {answers && <li><HelpRowButton icon={LifeBuoy} news={waiting > 0 ? `${waiting > 99 ? '99+' : waiting} esperando` : null} onOpen={() => onPlace({ at: 'desk' })} subtitle={desk} title="Pedidos de ajuda" /></li>}
        {hasSupport(state.help) && <li><HelpRowButton icon={Headset} news={answered} onOpen={() => onPlace({ at: 'support' })} subtitle={support.subtitle} title={support.title} /></li>}
        {state.groups.map(item => (
          <li key={item.id}>
            <button className={placeRow} onClick={() => onPlace({ at: 'group', group: item })} type="button">
              <span aria-hidden="true" className="grid size-10 shrink-0 place-items-center rounded-full bg-accent text-accent-foreground"><MessageCircle className="size-5" /></span>
              <span className="grid min-w-0 flex-1">
                <strong className="truncate text-[0.9375rem] font-semibold">{item.name}</strong>
                <span className="text-[0.8125rem] text-muted-foreground">{item.id === 'geral' ? 'Toda a empresa' : 'Unidade'}</span>
              </span>
              {item.unread > 0
                ? <span className="grid min-w-6 place-items-center rounded-full bg-[#14694b] px-2 py-1 text-xs font-bold leading-none text-white">{item.unread > 99 ? '99+' : item.unread}<span className="sr-only"> mensagens novas</span></span>
                : <ChevronRight aria-hidden="true" className="size-4 text-muted-foreground" />}
            </button>
          </li>
        ))}
      </ul>
      {state.available && state.moderates && (
        <div className="mt-auto border-t border-border">
          <button className={cn(placeRow, 'min-h-13 border-b-0')} onClick={() => onPlace({ at: 'moderation' })} type="button">
            <ShieldCheck aria-hidden="true" className="size-5 text-primary" />
            <span className="flex-1 text-sm font-semibold">Moderação</span>
            {state.reports > 0 && <span className="rounded-full bg-signal px-2 py-1 text-xs font-bold leading-none text-[#3d2c00]">{state.reports} {state.reports === 1 ? 'denúncia' : 'denúncias'}</span>}
          </button>
        </div>
      )}
    </div>
  );
}

export function Conversation({ group, state }: { group: ChatGroup; state: ChatState }) {
  const [messages, setMessages] = useState<ChatMessage[] | null>(null);
  const [more, setMore] = useState(false);
  const [text, setText] = useState('');
  const [sending, setSending] = useState(false);
  const [error, setError] = useState('');
  const [selected, setSelected] = useState<number | null>(null);
  const [silenced, setSilenced] = useState<{ id: string; name: string } | null>(null);
  const list = useRef<HTMLDivElement>(null);
  const stick = useRef(true);
  // the newest message the server has sent in this group: one's own message does not move it, or what the others sent
  // just before it would never be asked for
  const last = useRef(0);

  const merge = useCallback((arrived: ChatMessage[], removed: number[] = []) => {
    setMessages(current => {
      const known = new Map((current ?? []).map(item => [item.id, item]));
      for (const item of arrived) known.set(item.id, item);
      for (const id of removed) {
        const item = known.get(id);
        if (item && !item.removed) known.set(id, { ...item, removed: true, body: item.mayModerate ?? state.moderates ? item.body : null });
      }
      return [...known.values()].sort((a, b) => a.id - b.id);
    });
  }, [state.moderates]);

  useEffect(() => {
    let alive = true;
    const heard = (arrived: ChatMessage[]) => { for (const item of arrived) last.current = Math.max(last.current, item.id); };
    last.current = 0;
    getChatMessages(group.id).then(page => { if (alive) { heard(page.messages); merge(page.messages); setMore(page.more); } }, failure => { if (alive) setError(message(failure)); });
    const timer = window.setInterval(() => {
      if (document.hidden) return;
      // a few messages back each time: one numbered first may be saved after a later one, and comes on the next look
      getChatMessages(group.id, { after: Math.max(0, last.current - OVERLAP) })
        .then(page => { if (alive) { heard(page.messages); merge(page.messages, page.removed); } }, () => undefined);
    }, OPEN_EVERY);
    return () => { alive = false; window.clearInterval(timer); };
  }, [group.id, merge]);

  // what is on screen is read; the newest message stays in sight unless the person scrolled up to read
  const newest = messages && messages.length > 0 ? messages[messages.length - 1].id : 0;
  useLayoutEffect(() => { if (stick.current && list.current) list.current.scrollTop = list.current.scrollHeight; }, [newest]);
  useEffect(() => { if (newest > 0) void markChatRead(group.id, newest).catch(() => undefined); }, [group.id, newest]);

  const older = async () => {
    if (!messages?.length) return;
    const height = list.current?.scrollHeight ?? 0;
    stick.current = false;
    const page = await getChatMessages(group.id, { before: messages[0].id });
    merge(page.messages);
    setMore(page.more);
    requestAnimationFrame(() => { if (list.current) list.current.scrollTop = list.current.scrollHeight - height; });
  };

  const send = async () => {
    const body = text.trim();
    if (!body || sending) return;
    setSending(true);
    setError('');
    try {
      const sent = await sendChatMessage(group.id, body);
      stick.current = true;
      merge([sent]);
      setText('');
    } catch (failure) {
      setError(message(failure));
    } finally {
      setSending(false);
    }
  };

  const act = async (action: () => Promise<unknown>, done?: () => void) => {
    setError('');
    try { await action(); done?.(); } catch (failure) { setError(message(failure)); }
    setSelected(null);
  };

  return (
    <>
      <div aria-live="polite" className={ground}
        onScroll={event => { const box = event.currentTarget; stick.current = box.scrollHeight - box.scrollTop - box.clientHeight < 80; }} ref={list}>
        {messages === null && !error && <p className="m-auto text-sm text-muted-foreground">Carregando as mensagens…</p>}
        {messages?.length === 0 && <p className="m-auto max-w-56 text-center text-sm text-muted-foreground">{readsChatOnly() ? 'Ninguém escreveu aqui ainda.' : 'Ninguém escreveu aqui ainda. Comece a conversa.'}</p>}
        {more && <Button className="mx-auto mb-2" onClick={() => void older()} size="sm" variant="outline">Ver mensagens anteriores</Button>}
        {messages?.map((item, index) => {
          const previous = messages[index - 1];
          const first = !previous || previous.authorId !== item.authorId || previous.fromOperation !== item.fromOperation || !sameDay(previous.sentAt, item.sentAt);
          return (
            <div className="contents" key={item.id}>
              {(!previous || !sameDay(previous.sentAt, item.sentAt)) && <DayMark at={item.sentAt} />}
              <Bubble author={item.author} body={item.body} first={first} mine={item.mine} operation={item.fromOperation} picture={item.picture} removed={item.removed} sentAt={item.sentAt}>
                {!item.removed && !readsChatOnly() && (
                  <button aria-expanded={selected === item.id} aria-label={`Opções da mensagem de ${item.mine ? 'você' : item.author}`}
                    className="grid size-8 shrink-0 cursor-pointer place-items-center self-center rounded-full border-0 bg-transparent p-0 text-[#3d514b] transition-colors hover:bg-white hover:text-[#12241f] focus-visible:opacity-100 focus-visible:outline-2 focus-visible:outline-ring"
                    onClick={() => setSelected(selected === item.id ? null : item.id)} type="button">
                    <MoreHorizontal aria-hidden="true" className="size-4" />
                  </button>
                )}
              </Bubble>
              {selected === item.id && (
                <div className={cn('mt-1 flex flex-wrap gap-1.5 motion-safe:animate-arrive', item.mine ? 'justify-end' : 'pl-11')}>
                  {(item.mine || (item.mayModerate ?? state.moderates)) && (
                    <Button onClick={() => void act(() => removeChatMessage(item.id), () => merge([], [item.id]))} size="sm" variant="destructive"><Trash2 aria-hidden="true" />{item.mine ? 'Apagar' : 'Remover'}</Button>
                  )}
                  {!item.mine && !(item.mayModerate ?? state.moderates) && (
                    <><span className="flex w-full items-center gap-1 text-xs font-semibold text-muted-foreground"><Flag aria-hidden="true" className="size-3.5" />Denunciar por:</span>{reportKinds.map(([kind, label]) => <Button key={kind} onClick={() => void act(() => reportChatMessage(item.id, kind), () => { if (hidesAtOnce(kind)) merge([], [item.id]); setError('Denúncia enviada. Seu nome não é mostrado a ninguém.'); })} size="sm" variant="outline">{label}</Button>)}</>
                  )}
                  {(item.mayMute ?? (!item.mine && state.moderates && !item.fromOperation)) && (
                    <Button onClick={() => void act(() => setChatMuted(item.authorId, true, 'Silenciado a partir de uma mensagem'), () => setSilenced({ id: item.authorId, name: item.author }))} size="sm" variant="outline"><VolumeX aria-hidden="true" />Silenciar</Button>
                  )}
                </div>
              )}
            </div>
          );
        })}
      </div>
      {error && <p className="m-0 border-t border-border bg-warning-soft px-4 py-2 text-[0.8125rem] text-warning" role="status">{error}</p>}
      {silenced && (
        <div className="flex flex-wrap items-center gap-2 border-t border-border bg-warning-soft px-4 py-2 text-[0.8125rem] text-warning" role="status">
          <span className="min-w-0 flex-1">{silenced.name} não escreve mais no chat nem nos comentários. Depois, você libera em Moderação › Silenciados.</span>
          <Button onClick={() => void act(() => setChatMuted(silenced.id, false), () => setSilenced(null))} size="sm" variant="outline">Liberar</Button>
          <Button aria-label="Fechar o aviso" onClick={() => setSilenced(null)} size="icon-sm" variant="ghost"><X aria-hidden="true" /></Button>
        </div>
      )}
      {state.muted || readsChatOnly()
        ? <p className="m-0 border-t border-border px-4 py-3.5 text-center text-sm text-muted-foreground">Você pode ler, mas não pode escrever no chat.</p>
        : (
          <Composer id="chat-text" label="Mensagem" maximum={MAXIMUM} onSend={() => void send()} onText={setText} placeholder="Escreva uma mensagem" sending={sending} text={text} />
        )}
    </>
  );
}

const moderationTabs = [['reports', 'Denúncias'], ['muted', 'Silenciados'], ['audit', 'Auditoria']] as const;

export function Moderation({ audits = true, onChanged }: { /** The audit trail is of the whole company. */ audits?: boolean; onChanged: () => Promise<unknown> }) {
  const [tab, setTab] = useState<'reports' | 'muted' | 'audit'>('reports');
  const [reports, setReports] = useState<ChatReport[] | null>(null);
  const [muted, setMuted] = useState<ChatMuted[] | null>(null);
  const [audit, setAudit] = useState<ChatAuditLine[] | null>(null);
  const [error, setError] = useState('');

  const load = useCallback(() => {
    setError('');
    const failed = (failure: unknown) => setError(message(failure));
    if (tab === 'reports') listChatReports().then(setReports, failed);
    if (tab === 'muted') listChatMuted().then(setMuted, failed);
    if (tab === 'audit') listChatAudit().then(setAudit, failed);
  }, [tab]);
  useEffect(load, [load]);
  const act = async (action: () => Promise<unknown>) => {
    try { await action(); load(); await onChanged(); } catch (failure) { setError(message(failure)); }
  };
  const empty = (text: string) => <p className="m-auto max-w-60 px-4 py-10 text-center text-sm text-muted-foreground">{text}</p>;

  return (
    <div className="flex flex-1 flex-col overflow-hidden">
      <div className="grid auto-cols-fr grid-flow-col gap-1 border-b border-border p-1.5" role="tablist">
        {moderationTabs.filter(([id]) => audits || id !== 'audit').map(([id, label]) => (
          <button aria-selected={tab === id} className={cn('min-h-9 cursor-pointer rounded-lg border-0 bg-transparent px-2 text-[0.8125rem] font-semibold text-muted-foreground transition-colors hover:bg-accent',
            tab === id && 'bg-accent text-accent-foreground')} key={id} onClick={() => setTab(id)} role="tab" type="button">{label}</button>
        ))}
      </div>
      {error && <p className="m-0 bg-warning-soft px-4 py-2 text-[0.8125rem] text-warning" role="alert">{error}</p>}
      <div className="flex flex-1 flex-col overflow-y-auto">
        {tab === 'reports' && (reports === null ? empty('Carregando…') : reports.length === 0 ? empty('Nenhuma denúncia para analisar.') : (
          <ul className="m-0 grid list-none gap-2.5 p-3">
            {reports.map(report => (
              <li className="grid gap-2 rounded-xl bg-[#f3f5f4] p-3" key={report.id}>
                <p className="m-0 text-xs text-muted-foreground"><strong className="text-foreground">{report.author}</strong> em {report.group} · {moment.format(new Date(report.createdAt))}</p>
                <p className="m-0 wrap-anywhere whitespace-pre-wrap rounded-lg bg-white px-3 py-2 text-sm">{report.body}</p>
                <p className="m-0 text-xs text-muted-foreground">{kindName(report.category)}{report.removed ? ' · já apagada' : report.hidden ? ' · oculta do grupo até a decisão' : ''}{report.mine ? ' · é uma mensagem sua: outra pessoa decide' : ''}</p>
                {!report.mine && <div className="flex flex-wrap gap-1.5">
                  <Button onClick={() => void act(() => removeChatMessage(report.messageId, 'Denúncia aceita'))} size="sm" variant="destructive"><Trash2 aria-hidden="true" />Remover</Button>
                  <Button onClick={() => void act(() => dismissChatReport(report.id))} size="sm" variant="outline">Manter</Button>
                  {(report.mayMute ?? true) && <Button onClick={() => void act(() => setChatMuted(report.authorId, true, 'Silenciado a partir de uma denúncia'))} size="sm" variant="outline"><VolumeX aria-hidden="true" />Silenciar autor</Button>}
                </div>}
              </li>
            ))}
          </ul>
        ))}
        {tab === 'muted' && (muted === null ? empty('Carregando…') : muted.length === 0 ? empty('Ninguém está silenciado. Para silenciar alguém, toque nos três pontos de uma mensagem.') : (
          <ul className="m-0 list-none p-0">
            {muted.map(person => (
              <li className="flex items-center gap-3 border-b border-border px-4 py-3" key={person.userId}>
                <span className="grid min-w-0 flex-1">
                  <strong className="truncate text-sm">{person.name}</strong>
                  <span className="text-xs text-muted-foreground">Desde {moment.format(new Date(person.mutedAt))}</span>
                </span>
                <Button onClick={() => void act(() => setChatMuted(person.userId, false))} size="sm" variant="outline">Liberar</Button>
              </li>
            ))}
          </ul>
        ))}
        {tab === 'audit' && (audit === null ? empty('Carregando…') : audit.length === 0 ? empty('Nada registrado ainda.') : (
          <ul className="m-0 list-none p-0">
            {audit.map((line, index) => (
              <li className="grid gap-0.5 border-b border-border px-4 py-2.5 text-[0.8125rem]" key={`${line.at}-${index}`}>
                <span><strong>{line.actor}</strong> {auditWords[line.action] ?? line.action}{line.action.startsWith('chat.person') ? ` ${line.subject}` : ''}</span>
                <span className="text-xs text-muted-foreground">{moment.format(new Date(line.at))}</span>
              </li>
            ))}
          </ul>
        ))}
      </div>
    </div>
  );
}
