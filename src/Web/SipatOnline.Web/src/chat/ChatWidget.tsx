import { ArrowLeft, Camera, ChevronRight, Flag, MessageCircle, MoreHorizontal, Send, ShieldCheck, Trash2, VolumeX, X } from 'lucide-react';
import { useCallback, useEffect, useLayoutEffect, useRef, useState, type FormEvent, type ReactNode } from 'react';
import { Link } from 'react-router-dom';
import {
  acceptChatNotice, dismissChatReport, getChatMessages, getChatState, getMyData, listChatAudit, listChatMuted, listChatReports, markChatRead,
  removeChatMessage, removeProfilePicture, reportChatMessage, saveProfilePicture, sendChatMessage, setChatMuted,
  type ChatAuditLine, type ChatGroup, type ChatMessage, type ChatMuted, type ChatReport, type ChatState,
} from '@/api';
import { Button } from '@/components/ui/button';
import { saveFile } from '@/lib/saveFile';
import { cn } from '@/lib/utils';
import { initials, profilePictureBase64 } from './chatPicture';

const CLOSED_EVERY = 60_000;
const OPEN_EVERY = 4_000;
const MAXIMUM = 2000;

const message = (error: unknown): string => (error instanceof TypeError ? 'Sem conexão com o servidor. Confira a internet e tente de novo.'
  : error instanceof Error ? error.message : 'Não foi possível concluir. Tente de novo.');
const hour = new Intl.DateTimeFormat('pt-BR', { hour: '2-digit', minute: '2-digit' });
const day = new Intl.DateTimeFormat('pt-BR', { weekday: 'long', day: '2-digit', month: 'long' });
const moment = new Intl.DateTimeFormat('pt-BR', { day: '2-digit', month: '2-digit', hour: '2-digit', minute: '2-digit' });
const sameDay = (a: string, b: string): boolean => new Date(a).toDateString() === new Date(b).toDateString();

const reportKinds = [['racismo', 'Racismo ou discriminação'], ['assedio', 'Assédio'], ['ameaca', 'Ameaça'], ['ofensa', 'Ofensa'], ['outro', 'Outro']] as const;
const kindName = (category: string): string => reportKinds.find(([id]) => id === category)?.[1] ?? 'Outro';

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

/**
 * The company's chat: a green round button at the bottom right of every page and, opened, the groups the person is
 * in. While it is closed it asks once a minute whether something arrived; open in a group, every four seconds.
 * It shows nothing at all where the chat is off.
 */
export function ChatWidget({ aboveBottomBar = false }: { aboveBottomBar?: boolean }) {
  const [state, setState] = useState<ChatState | null>(null);
  const [open, setOpen] = useState(false);
  const [group, setGroup] = useState<ChatGroup | null>(null);
  const [view, setView] = useState<'groups' | 'moderation' | 'me'>('groups');

  const refresh = useCallback(() => getChatState().then(setState, () => undefined), []);
  useEffect(() => {
    void refresh();
    const timer = window.setInterval(() => { if (!document.hidden) void refresh(); }, open && !group ? 15_000 : CLOSED_EVERY);
    return () => window.clearInterval(timer);
  }, [refresh, open, group]);
  useEffect(() => {
    if (!open) return;
    const close = (event: KeyboardEvent) => { if (event.key === 'Escape') setOpen(false); };
    window.addEventListener('keydown', close);
    return () => window.removeEventListener('keydown', close);
  }, [open]);

  if (!state?.available) return null;
  const unread = state.groups.reduce((total, item) => total + item.unread, 0) + (state.moderates ? state.reports : 0);
  const back = () => { setGroup(null); setView('groups'); void refresh(); };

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
          )}
          onClick={() => setOpen(true)}
          type="button"
        >
          <MessageCircle aria-hidden="true" className="size-6.5" strokeWidth={2.1} />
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
            'motion-safe:animate-rise-in max-[520px]:inset-0 max-[520px]:h-dvh max-[520px]:w-auto max-[520px]:rounded-none',
          )}
          role="dialog"
        >
          <header className="flex min-h-15 items-center gap-2 bg-[#14694b] px-3 text-white">
            {(group || view !== 'groups') && (
              <HeaderButton label="Voltar aos grupos" onClick={back}><ArrowLeft aria-hidden="true" /></HeaderButton>
            )}
            <div className="grid min-w-0 flex-1 gap-0.5 px-1">
              <strong className="truncate text-[0.9375rem] font-semibold leading-tight">
                {group ? group.name : view === 'moderation' ? 'Moderação' : view === 'me' ? 'Minha foto e meus dados' : 'Chat'}
              </strong>
              <span className="truncate text-xs font-medium text-white/90">
                {group ? (group.id === 'geral' ? 'Toda a empresa' : 'Grupo da unidade') : state.operation ? 'Você fala como Equipe SIPAT Online' : state.myName}
              </span>
            </div>
            <HeaderButton label="Fechar o chat" onClick={() => setOpen(false)}><X aria-hidden="true" /></HeaderButton>
          </header>
          {!state.accepted && !state.operation
            ? <Notice onAccepted={refresh} />
            : group
              ? <Conversation group={group} key={group.id} state={state} />
              : view === 'moderation'
                ? <Moderation onChanged={refresh} />
                : view === 'me'
                  ? <Me onChanged={refresh} state={state} />
                  : <Groups onMe={() => setView('me')} onModeration={() => setView('moderation')} onOpen={setGroup} state={state} />}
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

function Avatar({ name, picture, operation = false, className }: { name: string; picture: string | null; operation?: boolean; className?: string }) {
  const [broken, setBroken] = useState(false);
  return picture && !broken
    ? <img alt="" className={cn('size-9 shrink-0 rounded-full object-cover', className)} loading="lazy" onError={() => setBroken(true)} src={picture} />
    : <span aria-hidden="true" className={cn('grid size-9 shrink-0 place-items-center rounded-full text-xs font-bold', operation ? 'bg-[#12332c] text-signal' : 'bg-accent text-accent-foreground', className)}>
        {operation ? <ShieldCheck className="size-4" /> : initials(name)}
      </span>;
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

function Groups({ state, onOpen, onModeration, onMe }: { state: ChatState; onOpen: (group: ChatGroup) => void; onModeration: () => void; onMe: () => void }) {
  const row = 'flex min-h-16 w-full cursor-pointer items-center gap-3 border-0 border-b border-border bg-card px-4 py-2.5 text-left text-foreground transition-colors hover:bg-accent/60 focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-ring';
  return (
    <div className="flex flex-1 flex-col overflow-y-auto">
      {state.muted && <p className="m-0 bg-warning-soft px-4 py-2.5 text-[0.8125rem] text-warning" role="status">Você pode ler, mas não pode escrever no chat. Fale com a administração da sua empresa.</p>}
      <ul className="m-0 list-none p-0">
        {state.groups.map(item => (
          <li key={item.id}>
            <button className={row} onClick={() => onOpen(item)} type="button">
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
      <div className="mt-auto grid gap-px border-t border-border bg-border">
        {state.moderates && (
          <button className={cn(row, 'min-h-13 border-b-0')} onClick={onModeration} type="button">
            <ShieldCheck aria-hidden="true" className="size-5 text-primary" />
            <span className="flex-1 text-sm font-semibold">Moderação</span>
            {state.reports > 0 && <span className="rounded-full bg-signal px-2 py-1 text-xs font-bold leading-none text-[#3d2c00]">{state.reports} {state.reports === 1 ? 'denúncia' : 'denúncias'}</span>}
          </button>
        )}
        {!state.operation && (
          <button className={cn(row, 'min-h-13 border-b-0')} onClick={onMe} type="button">
            <Avatar className="size-7" name={state.myName} picture={state.myPicture} />
            <span className="flex-1 text-sm font-semibold">Minha foto e meus dados</span>
            <ChevronRight aria-hidden="true" className="size-4 text-muted-foreground" />
          </button>
        )}
      </div>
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
  const last = useRef(0);

  const merge = useCallback((arrived: ChatMessage[], removed: number[] = []) => {
    setMessages(current => {
      const known = new Map((current ?? []).map(item => [item.id, item]));
      for (const item of arrived) known.set(item.id, item);
      for (const id of removed) {
        const item = known.get(id);
        if (item && !item.removed) known.set(id, { ...item, removed: true, body: state.moderates ? item.body : null });
      }
      const all = [...known.values()].sort((a, b) => a.id - b.id);
      last.current = all.length > 0 ? all[all.length - 1].id : 0;
      return all;
    });
  }, [state.moderates]);

  useEffect(() => {
    let alive = true;
    getChatMessages(group.id).then(page => { if (alive) { merge(page.messages); setMore(page.more); } }, failure => { if (alive) setError(message(failure)); });
    const timer = window.setInterval(() => {
      if (document.hidden) return;
      getChatMessages(group.id, { after: last.current }).then(page => { if (alive) merge(page.messages, page.removed); }, () => undefined);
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

  const send = async (event: FormEvent) => {
    event.preventDefault();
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
      <div aria-live="polite" className="flex flex-1 flex-col gap-1 overflow-y-auto bg-[#e4eae7] px-3 py-3"
        onScroll={event => { const box = event.currentTarget; stick.current = box.scrollHeight - box.scrollTop - box.clientHeight < 80; }} ref={list}>
        {messages === null && !error && <p className="m-auto text-sm text-muted-foreground">Carregando as mensagens…</p>}
        {messages?.length === 0 && <p className="m-auto max-w-56 text-center text-sm text-muted-foreground">Ninguém escreveu aqui ainda. Comece a conversa.</p>}
        {more && <Button className="mx-auto mb-2" onClick={() => void older()} size="sm" variant="outline">Ver mensagens anteriores</Button>}
        {messages?.map((item, index) => {
          const previous = messages[index - 1];
          const first = !previous || previous.authorId !== item.authorId || previous.fromOperation !== item.fromOperation || !sameDay(previous.sentAt, item.sentAt);
          return (
            <div className="contents" key={item.id}>
              {(!previous || !sameDay(previous.sentAt, item.sentAt)) && (
                <p className="mx-auto my-2 rounded-full border border-[#cfd8d4] bg-white px-3 py-1 text-xs font-semibold text-[#2f423c] shadow-card first-letter:uppercase">{day.format(new Date(item.sentAt))}</p>
              )}
              <div className={cn('group flex max-w-full items-end gap-2', item.mine && 'flex-row-reverse', first ? 'mt-2' : 'mt-0')}>
                {!item.mine && (first ? <Avatar name={item.author} operation={item.fromOperation} picture={item.picture} /> : <span className="w-9 shrink-0" />)}
                <div className={cn('grid max-w-[78%] gap-0.5 rounded-2xl px-3 py-2 text-[0.9375rem] leading-snug shadow-card',
                  item.mine ? 'rounded-br-md bg-[#14694b] text-white' : 'rounded-bl-md border border-[#cfd8d4] bg-white text-[#12241f]',
                  item.fromOperation && !item.mine && 'bg-[#12332c] text-white', item.removed && 'opacity-70')}>
                  {first && !item.mine && <strong className={cn('text-xs font-semibold', item.fromOperation ? 'text-signal' : 'text-primary')}>{item.author}</strong>}
                  {item.removed && <em className="text-[0.8125rem] not-italic opacity-80">Mensagem removida</em>}
                  {item.body !== null && <span className={cn('wrap-anywhere whitespace-pre-wrap', item.removed && 'line-through')}>{item.body}</span>}
                  <span className={cn('justify-self-end text-xs font-medium', item.mine || item.fromOperation ? 'text-white/85' : 'text-[#4a5c56]')}>{hour.format(new Date(item.sentAt))}</span>
                </div>
                {!item.removed && (
                  <button aria-expanded={selected === item.id} aria-label={`Opções da mensagem de ${item.mine ? 'você' : item.author}`}
                    className="grid size-8 shrink-0 cursor-pointer place-items-center self-center rounded-full border-0 bg-transparent p-0 text-[#3d514b] transition-colors hover:bg-white hover:text-[#12241f] focus-visible:opacity-100 focus-visible:outline-2 focus-visible:outline-ring"
                    onClick={() => setSelected(selected === item.id ? null : item.id)} type="button">
                    <MoreHorizontal aria-hidden="true" className="size-4" />
                  </button>
                )}
              </div>
              {selected === item.id && (
                <div className={cn('mt-1 flex flex-wrap gap-1.5 motion-safe:animate-arrive', item.mine ? 'justify-end' : 'pl-11')}>
                  {(item.mine || state.moderates) && (
                    <Button onClick={() => void act(() => removeChatMessage(item.id), () => merge([], [item.id]))} size="sm" variant="destructive"><Trash2 aria-hidden="true" />{item.mine ? 'Apagar' : 'Remover'}</Button>
                  )}
                  {!item.mine && !state.moderates && (
                    <><span className="flex w-full items-center gap-1 text-xs font-semibold text-muted-foreground"><Flag aria-hidden="true" className="size-3.5" />Denunciar por:</span>{reportKinds.map(([kind, label]) => <Button key={kind} onClick={() => void act(() => reportChatMessage(item.id, kind), () => { if (kind === 'racismo' || kind === 'assedio' || kind === 'ameaca') merge([], [item.id]); setError('Denúncia enviada. Seu nome não é mostrado a ninguém.'); })} size="sm" variant="outline">{label}</Button>)}</>
                  )}
                  {!item.mine && state.moderates && !item.fromOperation && (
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
          <span className="min-w-0 flex-1">{silenced.name} não escreve mais no chat. Depois, você libera em Moderação › Silenciados.</span>
          <Button onClick={() => void act(() => setChatMuted(silenced.id, false), () => setSilenced(null))} size="sm" variant="outline">Liberar</Button>
          <Button aria-label="Fechar o aviso" onClick={() => setSilenced(null)} size="icon-sm" variant="ghost"><X aria-hidden="true" /></Button>
        </div>
      )}
      {state.muted
        ? <p className="m-0 border-t border-border px-4 py-3.5 text-center text-sm text-muted-foreground">Você pode ler, mas não pode escrever no chat.</p>
        : (
          <form className="flex items-end gap-2 border-t border-border bg-card p-2.5" onSubmit={send}>
            <label className="sr-only" htmlFor="chat-text">Mensagem</label>
            <textarea className="max-h-28 min-h-11 flex-1 resize-none rounded-2xl border border-input bg-card px-3.5 py-2.5 font-sans text-[0.9375rem] leading-snug text-foreground outline-none placeholder:text-muted-foreground focus:border-primary focus:shadow-[0_0_0_3px_color-mix(in_srgb,var(--color-primary)_15%,transparent)]"
              id="chat-text" maxLength={MAXIMUM} onChange={event => setText(event.target.value)}
              onKeyDown={event => { if (event.key === 'Enter' && !event.shiftKey && !event.nativeEvent.isComposing) { event.preventDefault(); event.currentTarget.form?.requestSubmit(); } }}
              placeholder="Escreva uma mensagem" rows={1} value={text} />
            <button aria-label="Enviar" className="grid size-11 shrink-0 cursor-pointer place-items-center rounded-full border-0 bg-[#14694b] p-0 text-white transition-[transform,background-color,opacity] hover:bg-[#0f5a40] active:scale-95 disabled:cursor-default disabled:bg-[#5d7c71] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-[#14694b]"
              disabled={sending || text.trim().length === 0} type="submit">
              <Send aria-hidden="true" className="size-5" />
            </button>
          </form>
        )}
    </>
  );
}

export function Moderation({ onChanged }: { onChanged: () => Promise<unknown> }) {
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
      <div className="grid grid-cols-3 gap-1 border-b border-border p-1.5" role="tablist">
        {([['reports', 'Denúncias'], ['muted', 'Silenciados'], ['audit', 'Auditoria']] as const).map(([id, label]) => (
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
                  <Button onClick={() => void act(() => setChatMuted(report.authorId, true, 'Silenciado a partir de uma denúncia'))} size="sm" variant="outline"><VolumeX aria-hidden="true" />Silenciar autor</Button>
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

function Me({ state, onChanged }: { state: ChatState; onChanged: () => Promise<unknown> }) {
  const [busy, setBusy] = useState(false);
  const [note, setNote] = useState('');
  const input = useRef<HTMLInputElement>(null);
  const run = async (action: () => Promise<unknown>, done: string) => {
    setBusy(true);
    setNote('');
    try { await action(); await onChanged(); setNote(done); }
    catch (failure) { setNote(message(failure)); }
    finally { setBusy(false); }
  };
  const download = async () => {
    saveFile(new Blob([JSON.stringify(await getMyData(), null, 2)], { type: 'application/json' }), 'meus-dados-sipat-online.json');
  };
  return (
    <div className="flex flex-1 flex-col gap-5 overflow-y-auto p-5">
      <div className="grid justify-items-center gap-3">
        <Avatar className="size-24 text-2xl" name={state.myName} picture={state.myPicture} />
        <strong className="text-base">{state.myName}</strong>
        <input accept="image/*" className="sr-only" onChange={event => {
          const file = event.target.files?.[0];
          event.target.value = '';
          if (file) void run(async () => saveProfilePicture(await profilePictureBase64(file)), 'Foto atualizada.');
        }} ref={input} tabIndex={-1} type="file" />
        <div className="flex flex-wrap justify-center gap-2">
          <Button disabled={busy} onClick={() => input.current?.click()}><Camera aria-hidden="true" />{state.myPicture ? 'Trocar foto' : 'Escolher foto'}</Button>
          {state.myPicture && <Button disabled={busy} onClick={() => void run(removeProfilePicture, 'Foto removida.')} variant="outline">Remover</Button>}
        </div>
        <p className="m-0 text-center text-xs text-muted-foreground">A foto é opcional e aparece ao lado do seu nome para os colegas da empresa. Você pode remover quando quiser.</p>
      </div>
      <div className="grid gap-2 rounded-xl bg-[#f3f5f4] p-4">
        <strong className="text-sm">Meus dados</strong>
        <p className="m-0 text-[0.8125rem] text-muted-foreground">Baixe um arquivo com o que a plataforma guarda sobre você: cadastro, mensagens e treinamentos.</p>
        <Button className="justify-self-start" disabled={busy} onClick={() => void run(download, 'Arquivo baixado.')} variant="outline">Baixar meus dados</Button>
        <Link className="text-[0.8125rem] text-primary underline underline-offset-2" to="/privacidade">Ler o aviso de privacidade</Link>
      </div>
      {note && <p className="m-0 text-center text-sm text-muted-foreground" role="status">{note}</p>}
    </div>
  );
}
