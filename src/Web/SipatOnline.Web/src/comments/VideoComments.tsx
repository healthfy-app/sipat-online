import { Flag, Heart, MessageCircle, MessagesSquare, MoreHorizontal, Reply, ShieldCheck, Trash2 } from 'lucide-react';
import { motion, useReducedMotion } from 'motion/react';
import { createContext, useCallback, useContext, useEffect, useId, useRef, useState, type FormEvent, type ReactNode, type RefObject } from 'react';
import { Link } from 'react-router-dom';
import {
  likeVideoComment, listVideoCommentReplies, listVideoComments, removeVideoComment, reportVideoComment, sendVideoComment, type VideoComment, type VideoCommentPage,
} from '@/api';
import { hidesAtOnce, reportKinds } from '@/chat/reportKinds';
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import { box, boxHead, boxMenu, boxText, boxTitle, itemMeta, personName } from '@/learning/box';
import { cn } from '@/lib/utils';
import { Avatar } from '@/profile/Avatar';
import { commentTime, countOf, MAXIMUM, sayError } from './commentText';

// the box and the type of "Vídeos do dia", 44 px to touch, text that is read at a glance
const card = cn('grid gap-4', box);
const pressable = 'm-0 inline-flex cursor-pointer items-center justify-center gap-2 border font-bold! transition-[background-color,border-color,color,transform] duration-150 ease-out active:not-disabled:scale-[0.97] disabled:cursor-default';
const solid = cn(pressable, 'min-h-11 rounded-xl border-transparent bg-(--learner-action,#0f7a3d) px-5 text-[0.9375rem]! text-white shadow-[0_8px_18px_-12px_rgb(15_122_61/80%)] hover:not-disabled:bg-[#0b5a2c] disabled:opacity-40 disabled:shadow-none');
const quiet = cn(pressable, 'min-h-11 rounded-xl border-border bg-card px-4 text-[0.9375rem]! text-foreground hover:not-disabled:border-foreground/40 disabled:opacity-60');
const textual = cn(pressable, '-ml-2 min-h-10! rounded-lg border-transparent bg-transparent px-2 text-sm! text-muted-foreground hover:not-disabled:bg-secondary hover:not-disabled:text-foreground');

/** The circle beside a name: the size of the one beside each video of the day. */
const mark = 'size-9 text-[0.8125rem] font-extrabold';

/** How many answers the server gives at a time (CommentService.ReplyPageSize). */
const REPLY_PAGE = 50;
/** The answers together, each one once, the oldest first. */
const inOrder = (some: VideoComment[], others: VideoComment[]): VideoComment[] =>
  [...new Map([...some, ...others].map(item => [item.id, item])).values()].sort((a, b) => a.id - b.id);

/** Each field of the section says whether someone is writing in it: the cursor is there, or words not published yet. */
const Writing = createContext<(field: string, writing: boolean) => void>(() => undefined);

/** Whether the company had its comments on the last time they were asked: the next video's keep their place while they load. */
let wereOpen = false;

/**
 * The comments under the video being watched: the colleagues who have the same training read them, write them and
 * answer each other. They are asked only when the person gets near them, so who never scrolls there costs nothing;
 * where the company has them off, nothing shows. Give it the lesson as `key`.
 */
export default function VideoComments({ trackId, lessonId, drafts, onWriting, className }: {
  trackId: string;
  lessonId: string;
  /** What was being written under each video: going to another one and back does not lose it. */
  drafts: Map<string, string>;
  /** The person is writing (or stopped): the countdown to the next video does not run over them. */
  onWriting?: (writing: boolean) => void;
  className?: string;
}) {
  const frame = useRef<HTMLDivElement>(null);
  const near = useNear(frame);
  const [page, setPage] = useState<VideoCommentPage | null>(null);
  const [failure, setFailure] = useState('');
  const [attempt, setAttempt] = useState(0);
  const [text, setText] = useState(() => drafts.get(lessonId) ?? '');
  const [loadingMore, setLoadingMore] = useState(false);
  const [notice, setNotice] = useState('');
  // what just arrived by the person's own hand slides in; the rest is simply there
  const [fresh, setFresh] = useState<number | null>(null);

  useEffect(() => {
    if (!near) return undefined;
    let current = true;
    setFailure('');
    listVideoComments(trackId, lessonId).then(
      loaded => { if (current) { wereOpen = loaded.available; setPage(loaded); } },
      (error: unknown) => { if (current) setFailure(sayError(error)); });
    return () => { current = false; };
  }, [near, trackId, lessonId, attempt]);

  useEffect(() => { if (text) drafts.set(lessonId, text); else drafts.delete(lessonId); }, [drafts, lessonId, text]);

  const tell = useRef(onWriting);
  tell.current = onWriting;
  const fields = useRef(new Set<string>());
  const handleWriting = useCallback((field: string, writing: boolean) => {
    const before = fields.current.size > 0;
    if (writing) fields.current.add(field); else fields.current.delete(field);
    const now = fields.current.size > 0;
    if (before !== now) tell.current?.(now);
  }, []);

  if (page && !page.available) return null;
  if (!page) {
    return <div className={cn(wereOpen || failure ? card : 'min-h-px', wereOpen && 'min-h-72 content-start', className)} ref={frame}>
      {failure
        ? <div className="flex flex-wrap items-center gap-3" role="alert">
            <p className={cn('m-0', boxText)}>Não foi possível carregar os comentários. {failure}</p>
            <button className={quiet} onClick={() => setAttempt(value => value + 1)} type="button">Tentar de novo</button>
          </div>
        : wereOpen && <h2 className={boxTitle}>Comentários</h2>}
    </div>;
  }

  const change = (id: number, next: (comment: VideoComment) => VideoComment) => setPage(current => current && {
    ...current, items: current.items.map(item => (item.id === id ? next(item) : item)),
  });
  const drop = (id: number) => setPage(current => current && {
    ...current, total: Math.max(0, current.total - 1), items: current.items.filter(item => item.id !== id),
  });
  const publish = async (body: string) => {
    const sent = await sendVideoComment(trackId, lessonId, body);
    setPage(current => {
      if (!current || current.items.some(item => item.id === sent.id)) return current;
      return { ...current, total: current.total + 1, items: [sent, ...current.items] };
    });
    setFresh(sent.id);
    setText('');
    setNotice('Comentário publicado.');
  };
  const more = async () => {
    setLoadingMore(true);
    setNotice('');
    try {
      const next = await listVideoComments(trackId, lessonId, page.items.at(-1)?.id);
      setPage(current => current && {
        ...next, items: [...current.items, ...next.items.filter(item => !current.items.some(known => known.id === item.id))],
      });
    } catch (error) { setNotice(sayError(error)); } finally { setLoadingMore(false); }
  };

  return (
    <Writing.Provider value={handleWriting}>
    <section aria-labelledby="video-comments-title" className={cn(card, 'motion-safe:animate-arrive', className)}>
      <header className="grid grid-cols-[auto_minmax(0,1fr)] items-center gap-x-3 gap-y-[0.15rem]">
        {/* the dark mark of the stage, so the section reads as part of the day and not as a loose white page */}
        <span aria-hidden="true" className="row-span-2 grid size-11 place-items-center rounded-2xl bg-(--learner-forest,#12332c) text-(--learner-highlight,#7fe0a6) shadow-[0_10px_20px_-12px_rgb(11_36_31/70%)] max-[640px]:size-10">
          <MessagesSquare className="size-5" strokeWidth={2.25} />
        </span>
        <div className={boxHead}>
          <h2 className={boxTitle} id="video-comments-title">Comentários</h2>
          {page.total > 0 && <span aria-label={countOf(page.total, 'comentário', 'comentários')}
            className="inline-grid min-w-8 place-items-center rounded-full bg-(--learner-progress-accent,#ffd166) px-2.5 py-0.5 text-sm font-extrabold text-(--learner-forest,#12332c) tabular-nums">{page.total.toLocaleString('pt-BR')}</span>}
        </div>
        <p className={cn('m-0', itemMeta)}>Conte o que achou do vídeo ou uma experiência sua.</p>
      </header>

      {page.muted
        ? <p className={cn('m-0 rounded-xl bg-secondary px-4 py-3', boxText)}>Você pode ler os comentários, mas não pode escrever. Fale com a administração da sua empresa.</p>
        : <div className="grid grid-cols-[auto_minmax(0,1fr)] gap-3 rounded-2xl border border-(--learner-border,#dfe6e3) bg-(--learner-canvas,#f4f6f5) p-3 sm:p-4">
            <Avatar className={cn(mark, 'max-sm:hidden')} name={page.myName} picture={page.myPicture} />
            <div className="grid min-w-0 gap-2 max-sm:col-span-2">
              <Composer action="Publicar" busyAction="Publicando…" label="Escreva um comentário" onSend={publish} onText={next => { setText(next); setNotice(''); }} placeholder="Escreva um comentário" text={text} />
              <p className="m-0 text-[0.8125rem] leading-snug font-medium text-muted-foreground">
                Seu nome aparece para os colegas e para a administração da empresa. Não escreva senha, documento nem dado de saúde.{' '}
                <Link className="font-bold text-foreground underline underline-offset-2" rel="noreferrer" target="_blank" to="/privacidade">Privacidade</Link>
              </p>
            </div>
          </div>}
      <p aria-live="polite" className={cn('m-0 text-sm font-semibold text-foreground', !notice && 'sr-only')} role="status">{notice}</p>

      {page.items.length === 0
        ? <div className="grid justify-items-center gap-1.5 rounded-2xl border border-dashed border-(--learner-border,#dfe6e3) px-4 py-7 text-center">
            <MessageCircle aria-hidden="true" className="size-6 text-(--learner-action,#0f7a3d)" />
            <p className={cn('m-0 font-bold!', boxText)}>Ninguém comentou este vídeo ainda.</p>
            {!page.muted && <p className={cn('m-0', itemMeta)}>Seja a primeira pessoa a contar o que achou.</p>}
          </div>
        : <ul className="m-0 grid list-none gap-3 p-0">
            {page.items.map(item => (
              // each conversation in its own card, on the soft green of the participant's screens
              <li className={cn('rounded-2xl border border-(--learner-border,#dfe6e3) bg-(--learner-canvas,#f4f6f5) p-3.5 transition-[border-color,box-shadow] duration-200 hover:border-[#c9d6d1] hover:shadow-[0_10px_24px_-18px_rgb(18_51_44/45%)] sm:p-4',
                item.id === fresh && 'motion-safe:animate-arrive')} key={item.id}>
                <Thread comment={item} moderates={page.moderates} muted={page.muted} onChange={next => change(item.id, next)} onGone={() => drop(item.id)}
                  onReply={body => sendVideoComment(trackId, lessonId, body, item.id)} />
              </li>
            ))}
          </ul>}
      {page.more && <button className={cn(quiet, 'justify-self-center')} disabled={loadingMore} onClick={() => void more()} type="button">
        {loadingMore ? 'Carregando…' : 'Ver mais comentários'}
      </button>}
    </section>
    </Writing.Provider>
  );
}

/** A comment and the answers it got. */
function Thread({ comment, moderates, muted, onChange, onGone, onReply }: {
  comment: VideoComment;
  moderates: boolean;
  muted: boolean;
  onChange: (next: (comment: VideoComment) => VideoComment) => void;
  onGone: () => void;
  onReply: (body: string) => Promise<VideoComment>;
}) {
  // how far the answers were read in order: one the person just wrote is at the end, past the ones not read yet
  const reached = useRef(comment.replies.at(-1)?.id);
  const [answering, setAnswering] = useState(false);
  const [text, setText] = useState('');
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const hidden = comment.replyCount - comment.replies.length;

  const send = async (body: string) => {
    const sent = await onReply(body);
    onChange(current => (current.replies.some(item => item.id === sent.id) ? current
      : { ...current, replyCount: current.replyCount + 1, replies: inOrder(current.replies, [sent]) }));
    setText('');
    setAnswering(false);
  };
  const rest = async () => {
    setLoading(true);
    setError('');
    try {
      const next = await listVideoCommentReplies(comment.id, reached.current);
      reached.current = next.at(-1)?.id ?? reached.current;
      onChange(current => {
        const all = inOrder(current.replies, next);
        // a page that came short is the last one: what is here is all there is
        return { ...current, replies: all, replyCount: next.length < REPLY_PAGE ? all.length : Math.max(current.replyCount, all.length) };
      });
    } catch (failure) { setError(sayError(failure)); } finally { setLoading(false); }
  };

  return (
    <Entry item={comment} moderates={moderates} onGone={onGone}
      action={!muted && <button aria-expanded={answering} className={cn(textual, 'text-(--learner-action,#0f7a3d) hover:not-disabled:text-(--learner-action,#0f7a3d)')} onClick={() => setAnswering(value => !value)} type="button"><Reply aria-hidden="true" className="size-4" />Responder</button>}>
      {(comment.replies.length > 0 || hidden > 0 || answering) && (
        // the answers on white inside the card, with the mint line of the stage beside them
        <div className="mt-2 grid gap-3 rounded-xl border border-l-[3px] border-(--learner-border,#dfe6e3) border-l-(--learner-highlight,#7fe0a6) bg-card p-3 sm:p-3.5">
          {comment.replies.map(item => (
            <Entry item={item} key={item.id} moderates={moderates} small
              onGone={() => onChange(current => ({ ...current, replyCount: Math.max(0, current.replyCount - 1), replies: current.replies.filter(other => other.id !== item.id) }))} />
          ))}
          {hidden > 0 && <button className={cn(textual, 'justify-self-start')} disabled={loading} onClick={() => void rest()} type="button">
            {loading ? 'Carregando…' : `Ver mais ${countOf(hidden, 'resposta', 'respostas')}`}
          </button>}
          {error && <p className="m-0 text-sm font-semibold text-destructive" role="alert">{error}</p>}
          {answering && <Composer action="Responder" autoFocus busyAction="Enviando…" label={`Responder a ${comment.author}`} onCancel={() => { setAnswering(false); setText(''); }}
            onSend={send} onText={setText} placeholder={`Responder a ${comment.author}`} text={text} />}
        </div>
      )}
    </Entry>
  );
}

/** One comment or one answer: who wrote it, when, the words, and what can be done about it. */
function Entry({ item, moderates, small = false, action, children, onGone }: {
  item: VideoComment;
  moderates: boolean;
  small?: boolean;
  action?: ReactNode;
  children?: ReactNode;
  onGone: () => void;
}) {
  const [asking, setAsking] = useState<'remove' | 'report' | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [reported, setReported] = useState<'sent' | 'hidden' | null>(null);
  const run = async (work: () => Promise<unknown>, done: () => void) => {
    setBusy(true);
    setError('');
    try { await work(); setAsking(null); done(); } catch (failure) { setError(sayError(failure)); } finally { setBusy(false); }
  };

  if (reported === 'hidden') {
    return <p className={cn('m-0 text-muted-foreground', boxText)} role="status">
      Denúncia enviada. O comentário saiu da tela de todos até a moderação decidir. Seu nome não é mostrado a ninguém.
    </p>;
  }
  return (
    <article className="grid grid-cols-[auto_minmax(0,1fr)] gap-x-3">
      <Avatar className={small ? 'size-8 text-[0.6875rem] font-extrabold' : mark} name={item.author} operation={item.fromOperation} picture={item.picture} />
      <div className="grid min-w-0 gap-1">
        <div className="flex items-start gap-1">
          <div className="grid min-w-0 flex-1 gap-[0.15rem]">
            {/* who and when on one line, the way a conversation is read */}
            <p className="m-0 flex min-w-0 flex-wrap items-baseline gap-x-2 gap-y-0.5">
              <strong className={cn('min-w-0', small ? 'text-base leading-snug font-extrabold wrap-anywhere' : personName)}>{item.author}</strong>
              {item.fromCompany && <span className="inline-flex items-center gap-1 self-center rounded-full bg-signal px-2 py-0.5 text-xs font-bold text-[#3d2c00]"><ShieldCheck aria-hidden="true" className="size-3" />Administração</span>}
              <time className={itemMeta} dateTime={item.sentAt} title={new Date(item.sentAt).toLocaleString('pt-BR')}>{commentTime(item.sentAt)}</time>
            </p>
          </div>
          <DropdownMenu modal={false}>
            <DropdownMenuTrigger asChild>
              <button aria-label={`Opções do comentário de ${item.mine ? 'você' : item.author}`}
                className="m-0 grid size-9 min-h-9! shrink-0 cursor-pointer place-items-center rounded-full border-0 bg-transparent p-0 text-muted-foreground transition-colors hover:bg-secondary hover:text-foreground data-[state=open]:bg-secondary" type="button">
                <MoreHorizontal aria-hidden="true" className="size-4.5" />
              </button>
            </DropdownMenuTrigger>
            <DropdownMenuContent className={boxMenu}>
              {(item.mine || moderates) && <DropdownMenuItem onSelect={() => setAsking('remove')} variant="destructive"><Trash2 aria-hidden="true" />{item.mine ? 'Apagar' : 'Remover'}</DropdownMenuItem>}
              {!item.mine && reported === null && <DropdownMenuItem onSelect={() => setAsking('report')}><Flag aria-hidden="true" />Denunciar</DropdownMenuItem>}
              {!item.mine && reported === 'sent' && <DropdownMenuItem disabled><Flag aria-hidden="true" />Denúncia enviada</DropdownMenuItem>}
            </DropdownMenuContent>
          </DropdownMenu>
        </div>
        <p className={cn('m-0 whitespace-pre-wrap wrap-anywhere', boxText)}>{item.body}</p>
        {asking === 'remove' && (
          <Ask label={item.mine ? 'Apagar este comentário?' : `Remover o comentário de ${item.author}?`} note={item.replyCount > 0 ? 'As respostas somem junto.' : undefined}>
            <button className={cn(quiet, 'border-destructive/40 text-destructive')} disabled={busy} onClick={() => void run(() => removeVideoComment(item.id), onGone)} type="button">{item.mine ? 'Apagar' : 'Remover'}</button>
            <button className={quiet} disabled={busy} onClick={() => setAsking(null)} type="button">Cancelar</button>
          </Ask>
        )}
        {asking === 'report' && (
          <Ask label="Por que você está denunciando?" note="Seu nome não é mostrado a ninguém.">
            {reportKinds.map(([kind, label]) => <button className={quiet} disabled={busy} key={kind} type="button"
              onClick={() => void run(() => reportVideoComment(item.id, kind), () => setReported(hidesAtOnce(kind) ? 'hidden' : 'sent'))}>{label}</button>)}
            <button className={cn(quiet, 'border-transparent text-muted-foreground')} disabled={busy} onClick={() => setAsking(null)} type="button">Cancelar</button>
          </Ask>
        )}
        {reported === 'sent' && <p className="m-0 text-sm font-semibold" role="status">Denúncia enviada. A moderação vai analisar.</p>}
        {error && <p className="m-0 text-sm font-semibold text-destructive" role="alert">{error}</p>}
        <div className="-ml-1 flex flex-wrap items-center gap-1">
          <CommentHeart item={item} />
          {action}
        </div>
        {children}
      </div>
    </article>
  );
}

/** The heart of a comment: a tap likes it (with a small pop), another takes the like back. The number says how many liked it. */
function CommentHeart({ item }: { item: VideoComment }) {
  const reduced = useReducedMotion();
  const [state, setState] = useState({ liked: item.liked ?? false, likes: item.likes ?? 0 });
  const [busy, setBusy] = useState(false);
  const [popped, setPopped] = useState(0);
  const toggle = async () => {
    if (busy) return;
    const before = state;
    const liked = !state.liked;
    setState({ liked, likes: Math.max(0, state.likes + (liked ? 1 : -1)) });
    if (liked) setPopped(value => value + 1);
    setBusy(true);
    try { setState(await likeVideoComment(item.id, liked)); } catch { setState(before); } finally { setBusy(false); }
  };
  return <button aria-label={state.liked ? `Você curtiu. Tocar desfaz a curtida${state.likes > 1 ? ` (${state.likes} curtidas)` : ''}` : `Curtir o comentário${state.likes ? ` (${state.likes} curtidas)` : ''}`}
    aria-pressed={state.liked} onClick={() => void toggle()} type="button"
    className={cn(pressable, 'min-h-10! gap-1.5 rounded-full border-transparent px-2.5 text-sm!',
      state.liked ? 'bg-[#ff4d6d]/10 text-[#d6284a] hover:not-disabled:bg-[#ff4d6d]/16' : 'bg-transparent text-muted-foreground hover:not-disabled:bg-secondary hover:not-disabled:text-foreground')}>
    <motion.span animate={popped && state.liked && !reduced ? { scale: [1, 1.4, 0.9, 1] } : { scale: 1 }} className="grid place-items-center" key={popped}
      transition={{ duration: 0.4, ease: [0.16, 1, 0.3, 1] }}>
      <Heart aria-hidden="true" className="size-4" fill={state.liked ? '#ff4d6d' : 'none'} stroke={state.liked ? '#ff4d6d' : 'currentColor'} strokeWidth={2.25} />
    </motion.span>
    {state.likes > 0 ? <span className="tabular-nums">{state.likes.toLocaleString('pt-BR')}</span> : <span>Curtir</span>}
  </button>;
}

/** A question about a comment, asked where the comment is, with the answers as buttons. */
function Ask({ label, note, children }: { label: string; note?: string; children: ReactNode }) {
  return (
    <div aria-label={label} className="mt-1 grid gap-2.5 rounded-xl bg-secondary p-3 motion-safe:animate-arrive" role="group">
      <p className={cn('m-0', boxText)}><strong className="font-bold">{label}</strong>{note && ` ${note}`}</p>
      <div className="flex flex-wrap gap-2">{children}</div>
    </div>
  );
}

/** Where a comment or an answer is written. Ctrl+Enter sends it; what is refused stays written, with the reason under it. */
function Composer({ label, placeholder, action, busyAction, text, onText, onSend, onCancel, autoFocus = false }: {
  label: string;
  placeholder: string;
  action: string;
  busyAction: string;
  text: string;
  onText: (text: string) => void;
  onSend: (body: string) => Promise<void>;
  onCancel?: () => void;
  autoFocus?: boolean;
}) {
  const id = useId();
  const field = useRef<HTMLTextAreaElement>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [focused, setFocused] = useState(false);
  const tell = useContext(Writing);
  const writing = focused || text.trim().length > 0;
  useEffect(() => { tell(id, writing); return () => tell(id, false); }, [tell, id, writing]);
  // the field that comes with a tap on "Responder" takes the cursor
  useEffect(() => { if (autoFocus) field.current?.focus(); }, [autoFocus]);

  const send = async () => {
    const body = text.trim();
    if (!body || busy) return;
    setBusy(true);
    setError('');
    try { await onSend(body); } catch (failure) { setError(sayError(failure)); } finally { setBusy(false); }
  };
  return (
    <form className="grid min-w-0 gap-2" onSubmit={(event: FormEvent) => { event.preventDefault(); void send(); }}>
      <label className="sr-only" htmlFor={id}>{label}</label>
      <textarea
        aria-describedby={error ? `${id}-error` : undefined} aria-invalid={error ? true : undefined}
        className="m-0 field-sizing-content max-h-72 min-h-20 w-full resize-none rounded-2xl border border-(--learner-border,#dfe6e3) bg-card px-4 py-3 text-base! leading-normal font-medium! text-foreground transition-[border-color,box-shadow] duration-150 placeholder:text-muted-foreground focus:border-(--learner-action,#0f7a3d) focus:shadow-[0_0_0_4px_rgb(15_122_61/12%)] focus:outline-none aria-invalid:border-destructive"
        id={id} maxLength={MAXIMUM} onBlur={() => setFocused(false)} onChange={event => { onText(event.target.value); setError(''); }} onFocus={() => setFocused(true)}
        onKeyDown={event => { if (event.key === 'Enter' && (event.ctrlKey || event.metaKey)) { event.preventDefault(); void send(); } }}
        placeholder={placeholder} ref={field} rows={2} value={text}
      />
      {error && <p className="m-0 text-sm font-semibold text-destructive" id={`${id}-error`} role="alert">{error}</p>}
      <div className="flex flex-wrap items-center justify-end gap-2">
        <span aria-hidden="true" className={cn('mr-auto text-[0.8125rem] font-semibold tabular-nums text-muted-foreground', text.length >= MAXIMUM && 'text-destructive')}>{text.length}/{MAXIMUM}</span>
        {onCancel && <button className={quiet} disabled={busy} onClick={onCancel} type="button">Cancelar</button>}
        <button className={solid} disabled={busy || text.trim().length === 0} type="submit">{busy ? busyAction : action}</button>
      </div>
    </form>
  );
}

/** True from the moment the element is about to come into sight (at once, where the browser cannot tell). */
function useNear(target: RefObject<HTMLElement | null>): boolean {
  const [near, setNear] = useState(() => typeof IntersectionObserver === 'undefined');
  useEffect(() => {
    if (near || !target.current) return undefined;
    const observer = new IntersectionObserver(entries => { if (entries.some(entry => entry.isIntersecting)) setNear(true); }, { rootMargin: '300px 0px' });
    observer.observe(target.current);
    return () => observer.disconnect();
  }, [near, target]);
  return near;
}
