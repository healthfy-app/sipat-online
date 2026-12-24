import { listSipatEvents, type SipatEvent } from '@/api';

/** Every training of the company: the server hands out 100 at a time, and the list filters over all of them. */
export async function listAllSipatEvents(): Promise<SipatEvent[]> {
  const first = await listSipatEvents(0, 100);
  const all = [...first.items];
  while (all.length < first.totalCount) {
    const next = await listSipatEvents(all.length, 100);
    if (next.items.length === 0) break;
    all.push(...next.items);
  }
  return all;
}
