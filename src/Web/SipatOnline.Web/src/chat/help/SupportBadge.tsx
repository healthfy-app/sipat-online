import { getSupportAttention } from '@/api';
import { useWaitingCount } from '@/lib/useWaitingCount';
import { MenuCount } from '@/shell/MenuCount';

/** Said by whatever changes what waits for the operation, so the number in the menu follows without a reload. */
export const supportChanged = 'sipat:support-changed';
const EVERY = 60_000;
const read = () => getSupportAttention().then(value => value.waiting);

/**
 * In the operation's menu, beside "Chat": how many companies wait for an answer of the support. What people say to each other in
 * the groups does not count.
 */
export function SupportBadge() {
  return <MenuCount count={useWaitingCount(read, supportChanged, EVERY)} what="esperando suporte" />;
}
