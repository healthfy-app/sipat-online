import { Flag, MoreHorizontal, ShieldCheck, Trash2 } from 'lucide-react';
import { useState, type ReactNode } from 'react';
import { removeVideoComment, reportVideoComment, type VideoComment } from '@/api';
import { hidesAtOnce, reportKinds } from '@/chat/reportKinds';
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import { boxMenu, boxText, itemMeta, personName } from '@/learning/box';
import { cn } from '@/lib/utils';
import { Avatar } from '@/profile/Avatar';
import { CommentAsk } from './CommentAsk';
import { CommentHeart } from './CommentHeart';
import { mark, quiet } from './commentStyles';
import { commentTime } from './commentText';
import { sayError } from '@/lib/errorMessage';
import { brasiliaExact } from '@/lib/format';

/** One comment or one answer: who wrote it, when, the words, and what can be done about it. */
export function CommentEntry({ item, moderates, small = false, action, children, onGone }: {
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
              <strong className={cn('min-w-0', small ? 'text-base leading-snug font-extrabold wrap-anywhere' : personName)} data-no-translate="name">{item.author}</strong>
              {item.fromCompany && <span className="inline-flex items-center gap-1 self-center rounded-full bg-signal px-2 py-0.5 text-xs font-bold text-on-signal"><ShieldCheck aria-hidden="true" className="size-3" />Administração</span>}
              <time className={itemMeta} dateTime={item.sentAt} title={brasiliaExact(item.sentAt)}>{commentTime(item.sentAt)}</time>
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
        <p className={cn('m-0 whitespace-pre-wrap wrap-anywhere', boxText)} data-no-translate>{item.body}</p>
        {asking === 'remove' && (
          <CommentAsk label={item.mine ? 'Apagar este comentário?' : `Remover o comentário de ${item.author}?`} note={item.replyCount > 0 ? 'As respostas somem junto.' : undefined}>
            <button className={cn(quiet, 'border-destructive/40 text-destructive')} disabled={busy} onClick={() => void run(() => removeVideoComment(item.id), onGone)} type="button">{item.mine ? 'Apagar' : 'Remover'}</button>
            <button className={quiet} disabled={busy} onClick={() => setAsking(null)} type="button">Cancelar</button>
          </CommentAsk>
        )}
        {asking === 'report' && (
          <CommentAsk label="Por que você está denunciando?" note="Seu nome não é mostrado a ninguém.">
            {reportKinds.map(([kind, label]) => <button className={quiet} disabled={busy} key={kind} type="button"
              onClick={() => void run(() => reportVideoComment(item.id, kind), () => setReported(hidesAtOnce(kind) ? 'hidden' : 'sent'))}>{label}</button>)}
            <button className={cn(quiet, 'border-transparent text-muted-foreground')} disabled={busy} onClick={() => setAsking(null)} type="button">Cancelar</button>
          </CommentAsk>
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
