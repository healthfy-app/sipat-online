import type { ModeratedComment } from '@/api';

export type ListChange = (list: ModeratedComment[]) => ModeratedComment[];

/** The list without one comment, wherever it is: on its own or as an answer. */
export const without = (id: number): ListChange => list =>
  list.filter(item => item.id !== id).map(item => ({ ...item, replies: item.replies.filter(reply => reply.id !== id) }));

/** Every comment of one person, where it is, changed the same way. */
export const ofPerson = (authorId: string, change: Partial<ModeratedComment>): ListChange => list => {
  const marked = (item: ModeratedComment): ModeratedComment => ({ ...item, ...(item.authorId === authorId ? change : {}), replies: item.replies.map(marked) });
  return list.map(marked);
};
