import { TooltipArrow } from '@radix-ui/react-tooltip';
import { MessageCircle } from 'lucide-react';
import type { ReactElement } from 'react';
import type { MyVideoReaction } from '@/api';
import { commentTime } from '@/comments/commentText';
import { Tooltip, TooltipContent, TooltipTrigger } from '@/components/ui/tooltip';

/** Under the pointer (or the keyboard focus), the card shows the feedback of the person's like (never the comments under the video). */
export function WithMyComment({ reaction, children }: { reaction: MyVideoReaction | undefined; children: ReactElement }) {
  if (!reaction?.comment) return children;
  return <Tooltip>
    <TooltipTrigger asChild>{children}</TooltipTrigger>
    <TooltipContent
      className="w-max max-w-[min(20rem,calc(100vw-2rem))] rounded-2xl border-0 bg-forest-deep px-4 py-3 text-white shadow-[0_24px_48px_-16px_--alpha(var(--color-forest-deep)/60%),inset_0_0_0_1px_rgb(255_255_255/8%)]"
      side="top"
      sideOffset={10}
    >
      <span className="mb-1.5 flex items-center gap-2 text-xs font-bold tracking-[0.06em] text-signal uppercase">
        <MessageCircle aria-hidden="true" className="size-3.5" strokeWidth={2.5} />
        Seu feedback
        {reaction.commentedAt && <span className="font-semibold tracking-normal text-white/55 normal-case">· {commentTime(reaction.commentedAt)}</span>}
      </span>
      <span className="line-clamp-5 block text-[0.9375rem] leading-snug font-medium whitespace-pre-wrap text-white/92 wrap-anywhere" data-no-translate>“{reaction.comment}”</span>
      <TooltipArrow className="fill-forest-deep" height={7} width={14} />
    </TooltipContent>
  </Tooltip>;
}
