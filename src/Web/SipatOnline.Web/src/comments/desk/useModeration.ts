import { useState } from 'react';
import { keepComment, releaseComment, removeComment, removePictureOf, replyToComment, setCommentMuted, type ModeratedComment } from '@/api';
import { sayError } from '@/lib/errorMessage';
import { whereItIs } from '@/plans/offers';
import { commentsChanged } from './CommentsBadge';
import type { CommentTab } from './commentTab';
import type { RowActions } from './ModeratedCommentEntry';
import { ofPerson, without, type ListChange } from './moderationList';
import type { useModerationDesk } from './useModerationDesk';

/** What is done about the comments on the page: each thing changes the list at once and says what happened. */
export function useModeration({ reading, view, tasting, askUpgrade }: {
  reading: ReturnType<typeof useModerationDesk>;
  view: CommentTab;
  tasting: boolean;
  askUpgrade: () => void;
}) {
  const { setDesk, setItems, setMuted, setError, ask } = reading;
  const [notice, setNotice] = useState('');

  /** Something was done: the list already shows it; the numbers (here and in the menu) are read again. */
  const done = (said: string, next: ListChange) => {
    setItems(next);
    setNotice(said);
    setError('');
    ask().then(loaded => setDesk(current => (current ? { ...loaded, more: current.more } : loaded)), () => undefined);
    window.dispatchEvent(new Event(commentsChanged));
  };
  const act = async (work: () => Promise<unknown>, said: string, next: ListChange) => {
    setNotice('');
    if (tasting) { askUpgrade(); return; }
    try { await work(); done(said, next); } catch (failure) { setError(sayError(failure)); }
  };

  const actions: RowActions & { onReply: (item: ModeratedComment, text: string) => Promise<void> } = {
    tasting,
    onKeep: target => act(() => keepComment(target.id), target.removed ? 'Denúncia encerrada.' : 'Comentário mantido. Ele está de volta para os participantes.', without(target.id)),
    onMute: (target, on) => act(() => setCommentMuted(target.authorId, on), on ? `${target.author} não escreve mais nos comentários nem no chat.` : `${target.author} voltou a poder escrever.`, ofPerson(target.authorId, { muted: on })),
    onPicture: target => act(() => removePictureOf(target.authorId), `A foto de ${target.author} foi removida.`, ofPerson(target.authorId, { picture: null })),
    onRelease: target => act(() => releaseComment(target.id), 'Caso encerrado. O comentário volta ao prazo normal de 180 dias.',
      list => list.map(other => (other.id === target.id ? { ...other, preserved: false } : other))),
    onRemove: target => act(() => removeComment(target.id), target.mine ? 'Comentário apagado.' : 'Comentário removido.', without(target.id)),
    onReply: async (target, text) => {
      if (tasting) { askUpgrade(); throw new Error(`Responder está disponível ${whereItIs('comments')}.`); }
      const sent = await replyToComment(target.id, text);
      done('Resposta publicada.', list => (view === 'questions' ? list.filter(other => other.id !== target.id)
        : list.map(other => (other.id === target.id ? { ...other, replies: [...other.replies, sent] } : other))));
    },
  };

  const release = (userId: string, name: string) => act(
    () => setCommentMuted(userId, false).then(() => setMuted(list => list && list.filter(other => other.userId !== userId))),
    `${name} voltou a poder escrever.`, list => list);

  return { notice, setNotice, actions, release };
}
