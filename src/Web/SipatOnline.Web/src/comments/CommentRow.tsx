import { Reply } from 'lucide-react';
import { useId, useState } from 'react';
import { partnerActing, type CommentView, type ModeratedComment } from '@/api';
import { Button } from '@/components/ui/button';
import { Textarea } from '@/components/ui/input';
import ModeratedCommentEntry, { type RowActions } from './ModeratedCommentEntry';
import { MAXIMUM } from './commentText';
import { sayError } from '@/lib/errorMessage';

/** A comment with its answers (a conversation), or one comment alone with what it answered (a report, a removal). */
export default function CommentRow({ item, view, operation, onReply, ...actions }: RowActions & {
  item: ModeratedComment;
  view: CommentView;
  operation: boolean;
  onReply: (item: ModeratedComment, text: string) => Promise<void>;
}) {
  const id = useId();
  const [answering, setAnswering] = useState(false);
  const [text, setText] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const conversation = view === 'all' || view === 'questions';
  const send = async () => {
    setBusy(true);
    setError('');
    try { await onReply(item, text.trim()); setText(''); setAnswering(false); } catch (failure) { setError(sayError(failure)); } finally { setBusy(false); }
  };
  return (
    <li className="grid gap-3 rounded-lg bg-card p-4 shadow-card">
      <ModeratedCommentEntry item={item} operation={operation} place view={view} {...actions}>
        {conversation && !partnerActing() && <Button aria-expanded={answering} onClick={() => setAnswering(value => !value)} size="sm" variant="outline"><Reply aria-hidden="true" />Responder</Button>}
      </ModeratedCommentEntry>
      {conversation && (item.replies.length > 0 || answering) && (
        <div className="ml-12 grid gap-3 border-l-2 border-border pl-4 max-sm:ml-3">
          {item.replies.map(reply => <ModeratedCommentEntry item={reply} key={reply.id} operation={operation} view={view} {...actions} />)}
          {answering && <form className="grid gap-2" onSubmit={event => { event.preventDefault(); if (text.trim() && !busy) void send(); }}>
            <label className="sr-only" htmlFor={id}>Responder a <span data-no-translate="name">{item.author}</span></label>
            <Textarea autoFocus id={id} maxLength={MAXIMUM} onChange={event => setText(event.target.value)} placeholder={`Responder a ${item.author}`} value={text} />
            {error && <p className="m-0 text-sm font-medium text-destructive" role="alert">{error}</p>}
            <div className="flex flex-wrap items-center gap-2">
              <Button disabled={busy || text.trim().length === 0} type="submit">{busy ? 'Publicando...' : 'Publicar resposta'}</Button>
              <Button disabled={busy} onClick={() => { setAnswering(false); setText(''); setError(''); }} variant="ghost">Cancelar</Button>
              <span className="text-xs text-muted-foreground">{operation ? 'Aparece como Equipe SIPAT Online.' : 'Aparece com o seu nome e a marca “Administração”.'}</span>
            </div>
          </form>}
        </div>
      )}
    </li>
  );
}
