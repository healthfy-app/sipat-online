import type { VideoCommentPage } from '@/api';
import { boxText } from '@/learning/box';
import { cn } from '@/lib/utils';
import { Avatar } from '@/profile/Avatar';
import { CommentComposer } from './CommentComposer';
import { mark } from './commentStyles';

const onlyReads = cn('m-0 rounded-xl bg-secondary px-4 py-3', boxText);

/** Where a comment is written under the video; in its place, why the person only reads. */
export function CommentPlace({ page, text, onText, onSend }: {
  page: VideoCommentPage;
  text: string;
  onText: (text: string) => void;
  /** Null: comments are not written here. */
  onSend: ((body: string) => Promise<void>) | null;
}) {
  if (page.muted) return <p className={onlyReads}>Você pode ler os comentários, mas não pode escrever. Fale com a administração da sua empresa.</p>;
  if (!onSend) return <p className={onlyReads}>Aqui você só lê os comentários.</p>;
  return (
    <div className="grid grid-cols-[auto_minmax(0,1fr)] gap-3 rounded-2xl border border-edge bg-paper p-3">
      <Avatar className={cn(mark, 'max-sm:hidden')} name={page.myName} picture={page.myPicture} />
      <div className="grid min-w-0 gap-2 max-sm:col-span-2">
        <CommentComposer action="Publicar" busyAction="Publicando…" label="Escreva um comentário" onSend={onSend} onText={onText} placeholder="Escreva um comentário" text={text} />
      </div>
    </div>
  );
}
