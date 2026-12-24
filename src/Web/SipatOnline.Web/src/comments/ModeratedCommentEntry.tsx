import { Archive, Check, EyeOff, Flag, ImageOff, MoreHorizontal, ShieldCheck, Trash2, Volume2, VolumeX } from 'lucide-react';
import { useState, type ReactNode } from 'react';
import { partnerActing, type CommentView, type ModeratedComment } from '@/api';
import { kindName } from '@/chat/reportKinds';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import { Avatar } from '@/profile/Avatar';
import { commentTime } from './commentText';
import { brasiliaExact } from '@/lib/format';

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
  const reported = view === 'reported';
  const person = item.mayMute ?? (!item.fromOperation && !item.mine);
  const removable = !item.removed && !reported && (item.mayModerate ?? true);
  // who was reported does not decide about it
  const decides = !(reported && item.mine);
  const remove = () => {
    if (reported || tasting || window.confirm(item.mine ? 'Apagar este comentário?' : `Remover o comentário de ${item.author}?${item.replies.length > 0 ? ' As respostas somem junto.' : ''}`)) void run(onRemove(item));
  };
  const release = operation && item.removed && item.preserved;
  const menu = !partnerActing() && decides && (person || removable || release);
  return (
    <article className="grid grid-cols-[auto_minmax(0,1fr)] gap-3">
      <Avatar className={place ? undefined : 'size-7 text-[0.625rem]'} name={item.author} operation={item.fromOperation} picture={item.picture} />
      <div className="grid min-w-0 gap-1.5">
        <div className="flex items-start gap-2">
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
        {menu && <DropdownMenu modal={false}>
          <DropdownMenuTrigger asChild>
            <Button aria-label={`Opções do comentário de ${item.mine ? 'você' : item.author}`} className="-my-1 rounded-full" disabled={busy} size="icon-sm" variant="ghost"><MoreHorizontal aria-hidden="true" /></Button>
          </DropdownMenuTrigger>
          <DropdownMenuContent>
            {removable && <DropdownMenuItem onSelect={remove} variant="destructive"><Trash2 aria-hidden="true" />{item.mine ? 'Apagar' : 'Remover'}</DropdownMenuItem>}
            {person && <DropdownMenuItem onSelect={() => void run(onMute(item, !item.muted))}>
              {item.muted ? <><Volume2 aria-hidden="true" />Liberar para escrever</> : <><VolumeX aria-hidden="true" />Silenciar a pessoa</>}
            </DropdownMenuItem>}
            {person && item.picture && <DropdownMenuItem onSelect={() => { if (window.confirm(`Remover a foto de perfil de ${item.author}? A pessoa pode escolher outra.`)) void run(onPicture(item)); }}><ImageOff aria-hidden="true" />Remover a foto</DropdownMenuItem>}
            {release && <DropdownMenuItem onSelect={() => void run(onRelease(item))}><Archive aria-hidden="true" />Encerrar o caso</DropdownMenuItem>}
          </DropdownMenuContent>
        </DropdownMenu>}
        </div>
        {item.parent && <p className="m-0 line-clamp-2 border-l-2 border-border pl-2.5 text-[0.8125rem] text-muted-foreground wrap-anywhere">Resposta a <span data-no-translate="name">{item.parent.author}</span>: “<span data-no-translate>{item.parent.body}</span>”</p>}
        <p className="m-0 text-[0.9375rem] leading-relaxed whitespace-pre-wrap wrap-anywhere" data-no-translate>{item.body}</p>
        {(item.reports.length > 0 || item.hidden || item.removed || (item.preserved && item.removed)) && <p className="m-0 flex flex-wrap gap-1.5">
          {[...new Set(item.reports)].map(kind => {
            const count = item.reports.filter(other => other === kind).length;
            return <Badge key={kind} variant="warning"><Flag aria-hidden="true" />{kindName(kind)}{count > 1 && ` (${count})`}</Badge>;
          })}
          {item.hidden && !item.removed && <Badge variant="destructive"><EyeOff aria-hidden="true" />Oculto até a decisão</Badge>}
          {item.removed && <Badge variant="neutral"><Trash2 aria-hidden="true" />{item.removedBy === null ? 'Apagado pela própria pessoa' : `Removido por ${item.removedBy}`}</Badge>}
          {item.preserved && item.removed && <Badge variant="outline"><Archive aria-hidden="true" />Guardado como prova</Badge>}
        </p>}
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
