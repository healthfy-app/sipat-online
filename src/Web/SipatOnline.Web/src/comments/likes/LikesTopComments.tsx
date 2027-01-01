import { ChevronDown, Heart, MessageCircleHeart, Play } from 'lucide-react';
import { useEffect, useRef, useState } from 'react';
import { type VideoLikeTopComment } from '@/api';
import { cn } from '@/lib/utils';
import { heartRed } from '@/comments/commentStyles';
import { commentTime } from '@/comments/commentText';
import { DrillText } from '@/drill/DrillNumber';
import { From, medals, Picture, scroll } from './likesLook';
import { whole } from '@/lib/format';

/**
 * The comments under the videos that people liked the most: the first three with a medal, the rest (up to ten) one tap
 * away. Each one carries its video as a small card with its picture, so it is clear what the words are about. `onOpen`
 * shows who liked one of them.
 */
export function TopComments({ items, onOpen }: { items: VideoLikeTopComment[]; onOpen: (id: number) => void }) {
  // only the first one in sight: the list is as tall as it, and the rest (up to ten) scroll under it, one at a time
  const list = useRef<HTMLOListElement>(null);
  const [height, setHeight] = useState<number>();
  useEffect(() => {
    const first = list.current?.firstElementChild as HTMLElement | null;
    if (!first) return undefined;
    const measure = () => setHeight(first.offsetHeight);
    measure();
    if (typeof ResizeObserver === 'undefined') return undefined;
    const observer = new ResizeObserver(measure);
    observer.observe(first);
    return () => observer.disconnect();
  }, [items]);
  return <section aria-labelledby="likes-top-comments" className="grid content-start gap-3 rounded-lg bg-card p-5 shadow-card lg:max-xl:col-span-2">
    <h2 className="m-0 flex items-center gap-1.5 text-base font-semibold" id="likes-top-comments">
      <MessageCircleHeart aria-hidden="true" className="size-4 text-heart" />Comentários mais curtidos
    </h2>
    {items.length === 0
      ? <p className="m-0 text-sm text-muted-foreground">Quando os colegas curtirem os comentários embaixo dos vídeos, os mais curtidos aparecem aqui.</p>
      : <>
          <ol aria-label="Ranking dos comentários mais curtidos" className={cn('m-0 grid snap-y snap-mandatory list-none gap-2.5 p-0 pr-1.5', scroll)}
            ref={list} style={height ? { maxHeight: height } : undefined} tabIndex={items.length > 1 ? 0 : undefined}>
            {items.map((item, index) => <li className="grid snap-start grid-cols-[auto_minmax(0,1fr)] gap-x-3 gap-y-2 rounded-lg bg-muted/50 p-3" key={item.id}>
              <span className={cn('inline-grid h-7 min-w-7 place-items-center self-start rounded-full px-1.5 text-xs font-bold tabular-nums', medals[index] ?? 'bg-card text-muted-foreground ring-1 ring-border ring-inset')}>{index + 1}º</span>
              <div className="grid min-w-0 gap-1">
                <div className="flex items-start justify-between gap-2">
                  <p className="m-0 line-clamp-3 min-w-0 text-sm leading-relaxed whitespace-pre-wrap [overflow-wrap:anywhere]" data-no-translate>“{item.body}”</p>
                  <span className="shrink-0 rounded-full bg-heart/10 px-2 py-0.5 text-xs font-bold text-heart-deep">
                    <DrillText className="inline-flex items-center gap-1 text-inherit" onOpen={() => onOpen(item.id)} says="Ver quem curtiu">
                      <Heart aria-hidden="true" className="size-3.5" fill={heartRed} stroke={heartRed} />{whole(item.likes)}{' '}<span className="sr-only">curtidas</span>
                    </DrillText>
                  </span>
                </div>
                <span className="text-xs text-muted-foreground"><strong className="font-semibold text-foreground" data-no-translate="name">{item.author}</strong><From company={item.company} /> · {commentTime(item.sentAt)}{item.answer && ' · resposta'}</span>
              </div>
              {/* the video it is under, as a small card of its own */}
              <div className="col-start-2 flex min-w-0 items-center gap-2.5 rounded-md bg-card p-1.5 pr-3 ring-1 ring-border ring-inset">
                <span className="relative w-14 shrink-0">
                  <Picture className="rounded-[5px]" frame={item.frame} picture={item.picture} />
                  <span aria-hidden="true" className="absolute inset-0 grid place-items-center"><span className="grid size-5 place-items-center rounded-full bg-black/45 text-white"><Play className="ml-px size-2.5" fill="currentColor" /></span></span>
                </span>
                <span className="grid min-w-0">
                  <span className="text-[0.6875rem] font-semibold tracking-[0.04em] text-muted-foreground uppercase">No vídeo</span>
                  <span className="truncate text-[0.8125rem] font-semibold text-foreground" data-no-translate="name" title={item.video}>{item.video}</span>
                </span>
              </div>
            </li>)}
          </ol>
          {items.length > 1 && <p className="m-0 flex items-center justify-center gap-1 text-xs text-muted-foreground">
            <ChevronDown aria-hidden="true" className="size-3.5" />Role para ver o ranking até o {items.length}º
          </p>}
        </>}
  </section>;
}
