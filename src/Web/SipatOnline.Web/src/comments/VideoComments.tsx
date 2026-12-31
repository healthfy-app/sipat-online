import { MessageCircle, MessagesSquare } from 'lucide-react';
import { useCallback, useEffect, useRef, useState } from 'react';
import { boxHead, boxText, boxTitle, itemMeta } from '@/learning/box';
import { useLearnerDoor } from '@/learning/door/useLearnerDoor';
import { cn } from '@/lib/utils';
import { CommentPlace } from './CommentPlace';
import { card, quiet } from './commentStyles';
import { CommentThread } from './CommentThread';
import { useNear } from './useNear';
import { useVideoComments, wereOpen } from './useVideoComments';
import { Writing } from './writingContext';
import { plural } from '@/lib/format';

/**
 * The comments under the video being watched: the colleagues who have the same training read them, write them and
 * answer each other. They are asked only when the person gets near them, so who never scrolls there costs nothing;
 * where the company has them off, nothing shows. Give it the lesson as `key`.
 */
export default function VideoComments({ trackId, lessonId, drafts, onWriting, className }: {
  trackId: string;
  lessonId: string;
  /** What was being written under each video: going to another one and back does not lose it. */
  drafts: Map<string, string>;
  /** The person is writing (or stopped): the countdown to the next video does not run over them. */
  onWriting?: (writing: boolean) => void;
  className?: string;
}) {
  const { writing } = useLearnerDoor().comments;
  const frame = useRef<HTMLDivElement>(null);
  const near = useNear(frame);
  const [text, setText] = useState(() => drafts.get(lessonId) ?? '');
  const { page, failure, retry, loadingMore, notice, setNotice, fresh, change, drop, publish, more } = useVideoComments({
    trackId, lessonId, near, onPublished: () => setText(''),
  });

  useEffect(() => { if (text) drafts.set(lessonId, text); else drafts.delete(lessonId); }, [drafts, lessonId, text]);

  const tell = useRef(onWriting);
  tell.current = onWriting;
  const fields = useRef(new Set<string>());
  const handleWriting = useCallback((field: string, writing: boolean) => {
    const before = fields.current.size > 0;
    if (writing) fields.current.add(field); else fields.current.delete(field);
    const now = fields.current.size > 0;
    if (before !== now) tell.current?.(now);
  }, []);

  if (page && !page.available) return null;
  if (!page) {
    return <div className={cn(wereOpen || failure ? card : 'min-h-px', wereOpen && 'min-h-72 content-start', className)} ref={frame}>
      {failure
        ? <div className="flex flex-wrap items-center gap-3" role="alert">
            <p className={cn('m-0', boxText)}>Não foi possível carregar os comentários. {failure}</p>
            <button className={quiet} onClick={retry} type="button">Tentar de novo</button>
          </div>
        : wereOpen && <h2 className={boxTitle}>Comentários</h2>}
    </div>;
  }

  // who the company silenced reads, and so does who only came to look
  const write = page.muted ? null : writing;
  return (
    <Writing.Provider value={handleWriting}>
    <section aria-labelledby="video-comments-title" className={cn(card, 'motion-safe:animate-arrive', className)}>
      <header className="grid grid-cols-[auto_minmax(0,1fr)] items-center gap-x-3 gap-y-[0.15rem]">
        {/* the dark mark of the stage, so the section reads as part of the day and not as a loose white page */}
        <span aria-hidden="true" className="row-span-2 grid size-11 place-items-center rounded-2xl bg-forest text-mint shadow-[0_10px_20px_-12px_--alpha(var(--color-forest-deep)/70%)] max-[640px]:size-10">
          <MessagesSquare className="size-5" strokeWidth={2.25} />
        </span>
        <div className={boxHead}>
          <h2 className={boxTitle} id="video-comments-title">Comentários</h2>
          {page.total > 0 && <span aria-label={plural(page.total, 'comentário', 'comentários')}
            className="inline-grid min-w-8 place-items-center rounded-full bg-signal px-2.5 py-0.5 text-sm font-extrabold text-forest tabular-nums">{page.total.toLocaleString('pt-BR')}</span>}
        </div>
        <p className={cn('m-0', itemMeta)}>{writing ? 'Conte o que achou do vídeo ou uma experiência sua.' : 'O que as pessoas contam deste vídeo.'}</p>
      </header>

      <CommentPlace onSend={write && (body => publish(write, body))} onText={next => { setText(next); setNotice(''); }} page={page} text={text} />
      <p aria-live="polite" className={cn('m-0 text-sm font-semibold text-foreground', !notice && 'sr-only')} role="status">{notice}</p>

      {page.items.length === 0
        ? <div className="grid justify-items-center gap-1.5 rounded-2xl border border-dashed border-edge px-4 py-5 text-center">
            <MessageCircle aria-hidden="true" className="size-6 text-action" />
            <p className={cn('m-0 font-bold!', boxText)}>Ninguém comentou este vídeo ainda.</p>
            {write && <p className={cn('m-0', itemMeta)}>Seja a primeira pessoa a contar o que achou.</p>}
          </div>
        : <ul className="m-0 grid list-none gap-3 p-0">
            {page.items.map(item => (
              // each conversation in its own card, on the soft green of the participant's screens
              <li className={cn('rounded-2xl border border-edge bg-paper p-3.5 transition-[border-color,box-shadow] duration-200 hover:border-moss-135 hover:shadow-[0_10px_24px_-18px_--alpha(var(--color-forest)/45%)] sm:p-4',
                item.id === fresh && 'motion-safe:animate-arrive')} key={item.id}>
                <CommentThread comment={item} moderates={page.moderates} onChange={next => change(item.id, next)} onGone={() => drop(item.id)}
                  onReply={write && (body => write.send(trackId, lessonId, body, item.id))} />
              </li>
            ))}
          </ul>}
      {page.more && <button className={cn(quiet, 'justify-self-center')} disabled={loadingMore} onClick={() => void more()} type="button">
        {loadingMore ? 'Carregando…' : 'Ver mais comentários'}
      </button>}
    </section>
    </Writing.Provider>
  );
}
