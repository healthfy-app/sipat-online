import { MessageSquareHeart, Video } from 'lucide-react';
import { type VideoLikeWords } from '@/api';
import { cn } from '@/lib/utils';
import { cascade } from '@/ui/motion';
import { commentTime } from '@/comments/commentText';
import { From, scroll } from './likesLook';

/** The last feedbacks of the likes, from every video: what people said when they liked. */
export function LatestFeedback({ items }: { items: VideoLikeWords[] }) {
  return <section aria-labelledby="likes-feedback" className="grid content-start gap-3 rounded-lg bg-card p-5 shadow-card">
    <h2 className="m-0 flex items-center gap-1.5 text-base font-semibold" id="likes-feedback"><MessageSquareHeart aria-hidden="true" className="size-4 text-heart" />Últimos feedbacks</h2>
    {items.length === 0
      ? <p className="m-0 text-sm text-muted-foreground">Quando alguém curtir um vídeo e contar o que achou, aparece aqui.</p>
      : <ul className={cn('m-0 grid max-h-80 list-none gap-2.5 p-0 pr-1.5', scroll, cascade)}>
          {items.map((words, index) => <li className="grid gap-1 rounded-lg bg-muted/50 p-3" key={`${words.sentAt}-${index}`}>
            <p className="m-0 line-clamp-3 text-sm leading-relaxed whitespace-pre-wrap [overflow-wrap:anywhere]" data-no-translate>“{words.body}”</p>
            <span className="text-xs text-muted-foreground"><strong className="font-semibold text-foreground" data-no-translate="name">{words.author}</strong><From company={words.company} /> · {commentTime(words.sentAt)}</span>
            {words.video && <span className="truncate text-xs text-muted-foreground" data-no-translate="name" title={words.video}><Video aria-hidden="true" className="mr-1 inline size-3 align-[-1px]" />{words.video}</span>}
          </li>)}
        </ul>}
  </section>;
}
