import { Reply } from 'lucide-react';
import { useRef, useState } from 'react';
import type { VideoComment } from '@/api';
import { useLearnerDoor } from '@/learning/door/useLearnerDoor';
import { cn } from '@/lib/utils';
import { CommentComposer } from './CommentComposer';
import { CommentEntry } from './CommentEntry';
import { textual } from './commentStyles';
import { plural } from '@/lib/format';
import { sayError } from '@/lib/errorMessage';
import { useSending } from '@/lib/useSending';
import { limits } from '@/lib/limits';

/** How many answers the server gives at a time (CommentLimits.ReplyPageSize). */
const REPLY_PAGE = limits.replyPage;
/** The answers together, each one once, the oldest first. */
const inOrder = (some: VideoComment[], others: VideoComment[]): VideoComment[] =>
  [...new Map([...some, ...others].map(item => [item.id, item])).values()].sort((a, b) => a.id - b.id);

type Reply = (body: string) => Promise<VideoComment>;

/** A comment and the answers it got. */
export function CommentThread({ comment, moderates, onChange, onGone, onReply }: {
  comment: VideoComment;
  moderates: boolean;
  onChange: (next: (comment: VideoComment) => VideoComment) => void;
  onGone: () => void;
  /** Null: the person only reads. */
  onReply: Reply | null;
}) {
  const { comments } = useLearnerDoor();
  // how far the answers were read in order: one the person just wrote is at the end, past the ones not read yet
  const reached = useRef(comment.replies.at(-1)?.id);
  const [answering, setAnswering] = useState(false);
  const [text, setText] = useState('');
  const { busy: loading, error, send: reading } = useSending(sayError);
  const hidden = comment.replyCount - comment.replies.length;

  const send = async (reply: Reply, body: string) => {
    const sent = await reply(body);
    onChange(current => (current.replies.some(item => item.id === sent.id) ? current
      : { ...current, replyCount: current.replyCount + 1, replies: inOrder(current.replies, [sent]) }));
    setText('');
    setAnswering(false);
  };
  const rest = () => reading(async () => {
    const next = await comments.replies(comment.id, reached.current);
    reached.current = next.at(-1)?.id ?? reached.current;
    onChange(current => {
      const all = inOrder(current.replies, next);
      // a page that came short is the last one: what is here is all there is
      return { ...current, replies: all, replyCount: next.length < REPLY_PAGE ? all.length : Math.max(current.replyCount, all.length) };
    });
  });

  return (
    <CommentEntry item={comment} moderates={moderates} onGone={onGone}
      action={onReply && <button aria-expanded={answering} className={cn(textual, 'text-action hover:not-disabled:text-action')} onClick={() => setAnswering(value => !value)} type="button"><Reply aria-hidden="true" className="size-4" />Responder</button>}>
      {(comment.replies.length > 0 || hidden > 0 || answering) && (
        // the answers on white inside the card, with the mint line of the stage beside them
        <div className="mt-2 grid gap-3 rounded-xl border border-l-[3px] border-edge border-l-mint bg-card p-3 sm:p-3.5">
          {comment.replies.map(item => (
            <CommentEntry item={item} key={item.id} moderates={moderates} small
              onGone={() => onChange(current => ({ ...current, replyCount: Math.max(0, current.replyCount - 1), replies: current.replies.filter(other => other.id !== item.id) }))} />
          ))}
          {hidden > 0 && <button className={cn(textual, 'justify-self-start')} disabled={loading} onClick={() => void rest()} type="button">
            {loading ? 'Carregando…' : `Ver mais ${plural(hidden, 'resposta', 'respostas')}`}
          </button>}
          {error && <p className="m-0 text-sm font-semibold text-destructive" role="alert">{error}</p>}
          {answering && onReply && <CommentComposer action="Responder" autoFocus busyAction="Enviando…" label={`Responder a ${comment.author}`} onCancel={() => { setAnswering(false); setText(''); }}
            onSend={body => send(onReply, body)} onText={setText} placeholder={`Responder a ${comment.author}`} text={text} />}
        </div>
      )}
    </CommentEntry>
  );
}
