import { getEntriesWaiting } from '@/api';
import { useWaitingCount } from '@/lib/useWaitingCount';
import { MenuCount } from '@/shell/MenuCount';
import { entriesChanged } from './entryStatus';

const EVERY = 30_000;
const read = () => getEntriesWaiting().then(value => value.waiting);

/** In the operation's menu, beside "Pendentes": how many companies wait for it to let them in. */
export function EntriesBadge() {
  return <MenuCount count={useWaitingCount(read, entriesChanged, EVERY)} what="esperando a entrada" />;
}
