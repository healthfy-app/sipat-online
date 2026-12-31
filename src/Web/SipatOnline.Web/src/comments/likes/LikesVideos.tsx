import { ChevronDown, Heart, MessageCircle, MessageSquareHeart, Quote } from 'lucide-react';
import { useEffect, useState, type ReactNode } from 'react';
import { getVideoLikeConversation, type LikesScope, type VideoLikeConversation, type VideoLikeRow, type VideoLikeThread, type VideoLikeWords } from '@/api';
import { Expand } from '@/components/ui/expand';
import { cn } from '@/lib/utils';
import { cascade, lift } from '@/ui/motion';
import { heartRed } from '@/comments/commentStyles';
import { commentTime } from '@/comments/commentText';
import { DrillNumber, DrillText } from '@/drill/DrillNumber';
import type { DrillStep } from '@/drill/drillSteps';
import { likeStep } from './drill/likeSteps';
import { From, medals, Picture, RateBar, scroll } from './likesLook';
import { plural, whole } from '@/lib/format';
import { getErrorMessage } from '@/lib/errorMessage';

/** One of the three most liked: the picture with its medal, the name and how much it was liked. */
export function TopCard({ row, position, onOpen }: { row: VideoLikeRow; position: number; onOpen: () => void }) {
  return <button className={cn('m-0 grid w-full cursor-pointer overflow-hidden rounded-xl border-0 bg-card p-0 text-left shadow-card focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring', lift)}
    onClick={onOpen} type="button">
    <span className="relative">
      <Picture frame={row.frame} picture={row.picture} />
      <span className={cn('absolute top-3 left-3 inline-grid min-w-9 place-items-center rounded-full px-2.5 py-1 text-sm font-bold tabular-nums shadow-[0_6px_16px_-6px_rgb(0_0_0/50%)]', medals[position - 1])}>{position}º</span>
      <span className="absolute right-3 bottom-3 inline-flex items-center gap-1.5 rounded-full bg-white/95 px-3 py-1 text-sm font-bold text-foreground tabular-nums shadow-[0_6px_16px_-6px_rgb(0_0_0/50%)]">
        <Heart aria-hidden="true" className="size-4" fill={heartRed} stroke={heartRed} />{whole(row.likes)}
      </span>
    </span>
    <span className="grid gap-2.5 p-4">
      <strong className="line-clamp-2 text-[0.9375rem] leading-snug font-semibold text-foreground [overflow-wrap:anywhere]" data-no-translate="name">{row.title}</strong>
      <RateBar rate={row.rate} />
      <span className="text-[0.8125rem] text-muted-foreground">{row.rate}% de quem assistiu curtiu · {plural(row.feedbacks, 'feedback', 'feedbacks')} · {plural(row.comments, 'comentário', 'comentários')}</span>
    </span>
  </button>;
}

/**
 * A video in the list: its place, how much it was liked, and, opened, the feedbacks of the likes and what was said under
 * it. The line opens by any of its points; who liked and who watched open by their own numbers, over it (`onOpen`).
 */
export function Row({ row, position, expanded, companyId, onToggle, onOpen }: {
  row: VideoLikeRow; position: number; expanded: boolean; companyId: LikesScope; onToggle: () => void; onOpen: (step: DrillStep) => void;
}) {
  const panel = `like-panel-${row.reference}`;
  return <li className={cn('overflow-hidden rounded-lg bg-card shadow-card transition-shadow duration-200', expanded && 'shadow-card-hover')} id={`like-row-${row.reference}`}>
    <div className="relative grid grid-cols-[auto_auto_minmax(0,1fr)_auto] items-center gap-x-4 gap-y-2 px-4 py-3 transition-colors hover:bg-muted/60 max-sm:grid-cols-[auto_minmax(0,1fr)_auto]">
      <span className={cn('inline-grid min-w-8 place-items-center rounded-full px-2 py-0.5 text-sm font-semibold tabular-nums', medals[position - 1] ?? 'text-muted-foreground')}>{position}º</span>
      <Picture className="w-28 rounded-md max-sm:hidden" frame={row.frame} picture={row.picture} />
      <span className="grid min-w-0 gap-1.5">
        <button aria-controls={panel} aria-expanded={expanded} className="m-0 block w-full cursor-pointer truncate border-0 bg-transparent p-0 text-left text-[0.9375rem] font-semibold text-foreground outline-none after:absolute after:inset-0 focus-visible:after:outline-2 focus-visible:after:-outline-offset-2 focus-visible:after:outline-ring"
          data-no-translate="name" onClick={onToggle} title={row.title} type="button">{row.title}</button>
        <span className="flex items-center gap-3">
          <span className="w-full max-w-56"><RateBar rate={row.rate} /></span>
          <span className="shrink-0 text-[0.8125rem] text-muted-foreground tabular-nums">{row.rate}% de <DrillText className="z-10" onOpen={() => onOpen(likeStep.watchers(row.reference))}>{plural(row.viewers, 'que assistiu', 'que assistiram')}</DrillText></span>
        </span>
      </span>
      <span className="flex items-center gap-4">
        <Figure icon={<Heart aria-hidden="true" className="size-4" fill={heartRed} stroke={heartRed} />} label="curtidas" onOpen={() => onOpen(likeStep.video(row.reference))} value={row.likes} />
        <Figure className="max-sm:hidden" icon={<MessageSquareHeart aria-hidden="true" className="size-4 text-heart" />} label="feedbacks" value={row.feedbacks} />
        <Figure className="max-sm:hidden" icon={<MessageCircle aria-hidden="true" className="size-4 text-primary" />} label="comentários" value={row.comments} />
        <ChevronDown aria-hidden="true" className={cn('size-4 shrink-0 text-muted-foreground transition-transform duration-200', expanded && 'rotate-180')} />
      </span>
    </div>
    <Expand id={panel} open={expanded}>
      <div className="grid gap-5 border-t border-border bg-muted/40 p-5 lg:grid-cols-2">
        <Conversation companyId={companyId} reference={row.reference} />
        <p className="m-0 text-xs text-muted-foreground lg:col-span-2">Última curtida {commentTime(row.lastLikedAt)}.</p>
      </div>
    </Expand>
  </li>;
}

function Figure({ icon, label, value, className, onOpen }: { icon: ReactNode; label: string; value: number; className?: string; onOpen?: () => void }) {
  return <span className={cn('grid justify-items-end gap-0.5', className)}>
    <span className="flex items-center gap-1 text-base font-semibold tabular-nums">{icon}{onOpen ? <DrillNumber className="z-10" onOpen={onOpen} says="Ver quem curtiu" value={value} /> : whole(value)}</span>
    <span className="text-xs text-muted-foreground">{label}</span>
  </span>;
}

/**
 * Everything said about the video, asked for when its row opens: every feedback of its likes, and every comment under
 * it with the whole conversation (the answers under each one).
 */
function Conversation({ reference, companyId }: { reference: string; companyId: LikesScope }) {
  const [conversation, setConversation] = useState<VideoLikeConversation | null>(null);
  const [error, setError] = useState('');
  useEffect(() => {
    let current = true;
    getVideoLikeConversation(reference, companyId).then(
      loaded => { if (current) setConversation(loaded); },
      (failure: unknown) => { if (current) setError(getErrorMessage(failure, 'Não foi possível carregar.')); });
    return () => { current = false; };
  }, [reference, companyId]);
  const replies = conversation?.comments.reduce((sum, item) => sum + item.replies.length, 0) ?? 0;
  return <>
    <Words count={conversation?.feedback.length} empty="Ninguém deixou feedback ao curtir este vídeo." error={error}
      icon={<MessageSquareHeart aria-hidden="true" className="size-4 text-heart" />} title="Feedbacks">
      {conversation?.feedback.map((words, index) => <Said key={`${words.sentAt}-${index}`} words={words} />)}
    </Words>
    <Words count={conversation?.comments.length} empty="Ninguém comentou este vídeo ainda." error={error}
      icon={<Quote aria-hidden="true" className="size-4 text-primary" />} note={replies > 0 ? plural(replies, 'resposta', 'respostas') : undefined} title="O que disseram">
      {conversation?.comments.map((thread, index) => <Said key={`${thread.sentAt}-${index}`} words={thread}>
        {thread.replies.length > 0 && <ul className="m-0 mt-1 grid list-none gap-2 border-0 border-l-2 border-solid border-border p-0 pl-3">
          {thread.replies.map((reply, position) => <li className="grid gap-0.5" key={`${reply.sentAt}-${position}`}>
            <p className="m-0 text-sm leading-relaxed whitespace-pre-wrap [overflow-wrap:anywhere]" data-no-translate>{reply.body}</p>
            <Byline words={reply} />
          </li>)}
        </ul>}
      </Said>)}
    </Words>
  </>;
}

/** A column of words about the video, the newest first. */
function Words({ title, icon, count, note, empty, error, children }: {
  title: string; icon: ReactNode; count: number | undefined; note?: string; empty: string; error: string; children: ReactNode;
}) {
  return <div className="grid content-start gap-2.5">
    <h3 className="m-0 flex items-center gap-1.5 text-sm font-semibold">{icon}{title}
      {count !== undefined && count > 0 && <span className="font-normal text-muted-foreground">· {whole(count)}{note && ` · ${note}`}</span>}</h3>
    {error
      ? <p className="m-0 text-sm text-destructive" role="alert">{error}</p>
      : count === undefined
        ? <p className="m-0 text-sm text-muted-foreground" role="status">Carregando...</p>
        : count === 0
          ? <p className="m-0 text-sm text-muted-foreground">{empty}</p>
          : <ul className={cn('m-0 grid max-h-[24rem] list-none content-start gap-2.5 p-0 pr-1.5', scroll, cascade)}>{children}</ul>}
  </div>;
}

function Said({ words, children }: { words: VideoLikeWords | VideoLikeThread; children?: ReactNode }) {
  return <li className="grid gap-1 rounded-lg bg-card p-3.5 shadow-card">
    <p className="m-0 text-sm leading-relaxed whitespace-pre-wrap [overflow-wrap:anywhere]" data-no-translate>“{words.body}”</p>
    <Byline words={words} />
    {children}
  </li>;
}

function Byline({ words }: { words: { author: string; company: string; sentAt: string; likes?: number } }) {
  return <span className="flex flex-wrap items-center gap-x-1 text-xs text-muted-foreground"><strong className="font-semibold text-foreground" data-no-translate="name">{words.author}</strong><span><From company={words.company} /> · {commentTime(words.sentAt)}</span>
    {(words.likes ?? 0) > 0 && <span className="ml-1 inline-flex items-center gap-1 rounded-full bg-heart/10 px-1.5 py-px font-semibold text-heart-deep tabular-nums"><Heart aria-hidden="true" className="size-3" fill={heartRed} stroke={heartRed} />{whole(words.likes ?? 0)}<span className="sr-only"> curtidas</span></span>}
  </span>;
}
