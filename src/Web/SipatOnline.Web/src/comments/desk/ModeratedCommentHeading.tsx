import { ShieldCheck, VolumeX } from 'lucide-react';
import type { ModeratedComment } from '@/api';
import { Badge } from '@/components/ui/badge';
import { brasiliaExact } from '@/lib/format';
import { commentTime } from '@/comments/commentText';

/** Who wrote it and when; with `place`, under which video. */
export function ModeratedCommentHeading({ item, place }: { item: ModeratedComment; place: boolean }) {
  return (
    <div className="grid min-w-0 flex-1 gap-0.5">
      <p className="m-0 flex flex-wrap items-center gap-x-2 gap-y-1 text-sm">
        <strong className="font-semibold wrap-anywhere" data-no-translate="name">{item.author}</strong>
        {item.fromCompany && <Badge><ShieldCheck aria-hidden="true" />Administração</Badge>}
        {item.muted && <Badge variant="neutral"><VolumeX aria-hidden="true" />Silenciado</Badge>}
        <span className="text-xs text-muted-foreground">
          {item.unit && <><span data-no-translate>{item.unit}</span> · </>}<time dateTime={item.sentAt} title={brasiliaExact(item.sentAt)}>{commentTime(item.sentAt)}</time>
        </span>
      </p>
      {place && <p className="m-0 text-xs text-muted-foreground wrap-anywhere">No vídeo <strong className="font-semibold text-foreground" data-no-translate="name">{item.video}</strong> · <span data-no-translate="name">{item.training}</span></p>}
    </div>
  );
}
