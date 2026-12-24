import { getCommentAttention } from '@/api';
import { useWaitingCount } from '@/lib/useWaitingCount';
import { MenuCount } from '@/shell/MenuCount';

/** Said by whatever changes what waits for the company, so the number in the menu follows without a reload. */
export const commentsChanged = 'sipat:comments-changed';
const EVERY = 5 * 60_000;
const read = () => getCommentAttention().then(value => value.reported + value.questions);

/** In the menu, beside "Comentários": how many reported comments and unanswered questions wait for someone of the company. */
export function CommentsBadge() {
  return <MenuCount count={useWaitingCount(read, commentsChanged, EVERY)} what="para ver" />;
}
