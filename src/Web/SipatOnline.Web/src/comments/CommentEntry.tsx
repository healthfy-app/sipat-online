import { ShieldCheck } from 'lucide-react';
import { useState, type ReactNode } from 'react';
import type { VideoComment } from '@/api';
import { hidesAtOnce, reportKinds } from '@/chat/reportKinds';
import { boxText, itemMeta, personName } from '@/learning/box';
import { useLearnerDoor } from '@/learning/door/useLearnerDoor';
import { cn } from '@/lib/utils';
import { Avatar } from '@/profile/Avatar';
import { CommentAsk } from './CommentAsk';
import { CommentHeart, CommentLikes } from './CommentHeart';
import { CommentOptions } from './CommentOptions';
import { mark, quiet } from './commentStyles';
import { commentTime } from './commentText';
import { sayError } from '@/lib/errorMessage';
import { brasiliaExact } from '@/lib/format';
import { useSending } from '@/lib/useSending';

/** One comment or one answer: who wrote it, when, the words, and what can be done about it. */
export function CommentEntry({ item, moderates, small = false, action, children, onGone }: {
  item: VideoComment;
  moderates: boolean;
  small?: boolean;
  action?: ReactNode;
  children?: ReactNode;
  onGone: () => void;
}) {
  const { writing } = useLearnerDoor().comments;
  const [asking, setAsking] = useState<'remove' | 'report' | null>(null);
  const { busy, error, send } = useSending(sayError);
  const [reported, setReported] = useState<'sent' | 'hidden' | null>(null);
  const run = (work: () => Promise<unknown>, done: () => void) => send(async () => { await work(); setAsking(null); done(); });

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
              <strong className={cn('min-w-0', small ? 'text-base leading-snug font-extrabold wrap-anywhere' : personName)} data-no-translate="name">{item.author}</strong>
              {item.fromCompany && <span className="inline-flex items-center gap-1 self-center rounded-full bg-signal px-2 py-0.5 text-xs font-bold text-on-signal"><ShieldCheck aria-hidden="true" className="size-3" />Administração</span>}
              <time className={itemMeta} dateTime={item.sentAt} title={brasiliaExact(item.sentAt)}>{commentTime(item.sentAt)}</time>
            </p>
          </div>
          {writing && <CommentOptions item={item} moderates={moderates} onAsk={setAsking} reported={reported} />}
        </div>
        <p className={cn('m-0 whitespace-pre-wrap wrap-anywhere', boxText)} data-no-translate>{item.body}</p>
        {writing && asking === 'remove' && (
          <CommentAsk label={item.mine ? 'Apagar este comentário?' : `Remover o comentário de ${item.author}?`} note={item.replyCount > 0 ? 'As respostas somem junto.' : undefined}>
            <button className={cn(quiet, 'border-destructive/40 text-destructive')} disabled={busy} onClick={() => void run(() => writing.remove(item.id), onGone)} type="button">{item.mine ? 'Apagar' : 'Remover'}</button>
            <button className={quiet} disabled={busy} onClick={() => setAsking(null)} type="button">Cancelar</button>
          </CommentAsk>
        )}
        {writing && asking === 'report' && (
          <CommentAsk label="Por que você está denunciando?" note="Seu nome não é mostrado a ninguém.">
            {reportKinds.map(([kind, label]) => <button className={quiet} disabled={busy} key={kind} type="button"
              onClick={() => void run(() => writing.report(item.id, kind), () => setReported(hidesAtOnce(kind) ? 'hidden' : 'sent'))}>{label}</button>)}
            <button className={cn(quiet, 'border-transparent text-muted-foreground')} disabled={busy} onClick={() => setAsking(null)} type="button">Cancelar</button>
          </CommentAsk>
        )}
        {reported === 'sent' && <p className="m-0 text-sm font-semibold" role="status">Denúncia enviada. A moderação vai analisar.</p>}
        {error && <p className="m-0 text-sm font-semibold text-destructive" role="alert">{error}</p>}
        {writing
          ? <div className="-ml-1 flex flex-wrap items-center gap-1">
              <CommentHeart item={item} onLike={writing.like} />
              {action}
            </div>
          : <CommentLikes likes={item.likes ?? 0} />}
        {children}
      </div>
    </article>
  );
}
