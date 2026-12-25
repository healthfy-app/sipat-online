import { Check, Trash2 } from 'lucide-react';
import { useState, type ReactNode } from 'react';
import { partnerActing, type CommentView, type ModeratedComment } from '@/api';
import { Button } from '@/components/ui/button';
import { Avatar } from '@/profile/Avatar';
import { ModeratedCommentHeading } from './ModeratedCommentHeading';
import { ModeratedCommentMarks } from './ModeratedCommentMarks';
import { ModeratedCommentMenu } from './ModeratedCommentMenu';
import { moderationOf } from './moderationRules';

export interface RowActions {
  onKeep: (item: ModeratedComment) => Promise<void>;
  onMute: (item: ModeratedComment, muted: boolean) => Promise<void>;
  onPicture: (item: ModeratedComment) => Promise<void>;
  onRelease: (item: ModeratedComment) => Promise<void>;
  onRemove: (item: ModeratedComment) => Promise<void>;
  /** A demonstration: nothing is asked before doing, since nothing is done. */
  tasting?: boolean;
}

export default function ModeratedCommentEntry({ item, view, operation, place = false, children, tasting = false, onKeep, onMute, onPicture, onRelease, onRemove }: RowActions & {
  item: ModeratedComment;
  view: CommentView;
  operation: boolean;
  place?: boolean;
  children?: ReactNode;
}) {
  const [busy, setBusy] = useState(false);
  const run = async (work: Promise<void>) => { setBusy(true); try { await work; } finally { setBusy(false); } };
  const may = moderationOf(item, view, operation);
  const { reported, decides } = may;
  const remove = () => {
    if (reported || tasting || window.confirm(item.mine ? 'Apagar este comentário?' : `Remover o comentário de ${item.author}?${item.replies.length > 0 ? ' As respostas somem junto.' : ''}`)) void run(onRemove(item));
  };
  const picture = () => { if (window.confirm(`Remover a foto de perfil de ${item.author}? A pessoa pode escolher outra.`)) void run(onPicture(item)); };
  return (
    <article className="grid grid-cols-[auto_minmax(0,1fr)] gap-3">
      <Avatar className={place ? undefined : 'size-7 text-[0.625rem]'} name={item.author} operation={item.fromOperation} picture={item.picture} />
      <div className="grid min-w-0 gap-1.5">
        <div className="flex items-start gap-2">
        <ModeratedCommentHeading item={item} place={place} />
        {may.menu && <ModeratedCommentMenu busy={busy} item={item} may={may} onMute={() => void run(onMute(item, !item.muted))} onPicture={picture} onRelease={() => void run(onRelease(item))} onRemove={remove} />}
        </div>
        {item.parent && <p className="m-0 line-clamp-2 border-l-2 border-border pl-2.5 text-[0.8125rem] text-muted-foreground wrap-anywhere">Resposta a <span data-no-translate="name">{item.parent.author}</span>: “<span data-no-translate>{item.parent.body}</span>”</p>}
        <p className="m-0 text-[0.9375rem] leading-relaxed whitespace-pre-wrap wrap-anywhere" data-no-translate>{item.body}</p>
        <ModeratedCommentMarks item={item} />
        {!decides && <p className="m-0 text-[0.8125rem] text-muted-foreground">O comentário é seu: outra pessoa da administração ou a operação decide.</p>}
        {decides && !partnerActing() && (reported || children) && <div className="flex flex-wrap gap-1.5">
          {children}
          {reported && <Button disabled={busy} onClick={() => void run(onKeep(item))} size="sm" variant="outline"><Check aria-hidden="true" />{item.removed ? 'Encerrar denúncia' : 'Manter'}</Button>}
          {reported && !item.removed && <Button disabled={busy} onClick={remove} size="sm" variant="destructive"><Trash2 aria-hidden="true" />Remover</Button>}
        </div>}
      </div>
    </article>
  );
}
