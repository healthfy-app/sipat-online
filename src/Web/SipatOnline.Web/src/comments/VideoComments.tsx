import { MessageCircle, MessagesSquare } from 'lucide-react';
import { useCallback, useEffect, useRef, useState } from 'react';
import { sendVideoComment } from '@/api';
import { boxHead, boxText, boxTitle, itemMeta } from '@/learning/box';
import { cn } from '@/lib/utils';
import { Avatar } from '@/profile/Avatar';
import { CommentComposer } from './CommentComposer';
import { card, mark, quiet } from './commentStyles';
import { countOf } from './commentText';
import { CommentThread } from './CommentThread';
import { useNear } from './useNear';
import { useVideoComments, wereOpen } from './useVideoComments';
import { Writing } from './writingContext';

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

  return (
    <Writing.Provider value={handleWriting}>
    <section aria-labelledby="video-comments-title" className={cn(card, 'motion-safe:animate-arrive', className)}>
      <header className="grid grid-cols-[auto_minmax(0,1fr)] items-center gap-x-3 gap-y-[0.15rem]">
        {/* the dark mark of the stage, so the section reads as part of the day and not as a loose white page */}
        <span aria-hidden="true" className="row-span-2 grid size-11 place-items-center rounded-2xl bg-(--learner-forest,#12332c) text-(--learner-highlight,#7fe0a6) shadow-[0_10px_20px_-12px_rgb(11_36_31/70%)] max-[640px]:size-10">
          <MessagesSquare className="size-5" strokeWidth={2.25} />
        </span>
        <div className={boxHead}>
          <h2 className={boxTitle} id="video-comments-title">Comentários</h2>
          {page.total > 0 && <span aria-label={countOf(page.total, 'comentário', 'comentários')}
            className="inline-grid min-w-8 place-items-center rounded-full bg-(--learner-progress-accent,#ffd166) px-2.5 py-0.5 text-sm font-extrabold text-(--learner-forest,#12332c) tabular-nums">{page.total.toLocaleString('pt-BR')}</span>}
        </div>
        <p className={cn('m-0', itemMeta)}>Conte o que achou do vídeo ou uma experiência sua.</p>
      </header>

      {page.muted
        ? <p className={cn('m-0 rounded-xl bg-secondary px-4 py-3', boxText)}>Você pode ler os comentários, mas não pode escrever. Fale com a administração da sua empresa.</p>
        : <div className="grid grid-cols-[auto_minmax(0,1fr)] gap-3 rounded-2xl border border-(--learner-border,#dfe6e3) bg-(--learner-canvas,#f4f6f5) p-3">
            <Avatar className={cn(mark, 'max-sm:hidden')} name={page.myName} picture={page.myPicture} />
            <div className="grid min-w-0 gap-2 max-sm:col-span-2">
              <CommentComposer action="Publicar" busyAction="Publicando…" label="Escreva um comentário" onSend={publish} onText={next => { setText(next); setNotice(''); }} placeholder="Escreva um comentário" text={text} />
            </div>
          </div>}
      <p aria-live="polite" className={cn('m-0 text-sm font-semibold text-foreground', !notice && 'sr-only')} role="status">{notice}</p>

      {page.items.length === 0
        ? <div className="grid justify-items-center gap-1.5 rounded-2xl border border-dashed border-(--learner-border,#dfe6e3) px-4 py-5 text-center">
            <MessageCircle aria-hidden="true" className="size-6 text-(--learner-action,#0f7a3d)" />
            <p className={cn('m-0 font-bold!', boxText)}>Ninguém comentou este vídeo ainda.</p>
            {!page.muted && <p className={cn('m-0', itemMeta)}>Seja a primeira pessoa a contar o que achou.</p>}
          </div>
        : <ul className="m-0 grid list-none gap-3 p-0">
            {page.items.map(item => (
              // each conversation in its own card, on the soft green of the participant's screens
              <li className={cn('rounded-2xl border border-(--learner-border,#dfe6e3) bg-(--learner-canvas,#f4f6f5) p-3.5 transition-[border-color,box-shadow] duration-200 hover:border-[#c9d6d1] hover:shadow-[0_10px_24px_-18px_rgb(18_51_44/45%)] sm:p-4',
                item.id === fresh && 'motion-safe:animate-arrive')} key={item.id}>
                <CommentThread comment={item} moderates={page.moderates} muted={page.muted} onChange={next => change(item.id, next)} onGone={() => drop(item.id)}
                  onReply={body => sendVideoComment(trackId, lessonId, body, item.id)} />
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

