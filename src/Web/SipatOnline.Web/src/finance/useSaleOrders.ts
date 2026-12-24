import { useEffect, useState } from 'react';
import { listSiteOrders, type EntryRow } from '@/api';
import { getErrorMessage } from '@/lib/errorMessage';

/** The most the server gives at a time. */
const mostAtOnce = 100;

/** Every order the filter lets through, a page after the other. One that arrives meanwhile pushes another to the next page, and it is kept once. */
async function everyOrder(filter: Omit<Parameters<typeof listSiteOrders>[0], 'offset' | 'limit'>) {
  const all = new Map<string, EntryRow>();
  for (let offset = 0, total = 1; offset < total; offset += mostAtOnce) {
    const part = await listSiteOrders({ ...filter, offset, limit: mostAtOnce });
    part.items.forEach(order => all.set(order.id, order));
    total = part.totalCount;
  }
  return [...all.values()];
}

/** The orders the history of a year is made of, and the paid ones of any year, which may still wait for the access. */
export function useSaleOrders(year: number) {
  const [found, setFound] = useState<{ year: number; orders: EntryRow[]; paid: EntryRow[] } | null>(null);
  const [error, setError] = useState('');
  const [round, setRound] = useState(0);

  useEffect(() => {
    let current = true;
    setError('');
    Promise.all([everyOrder({ year }), everyOrder({ status: 'Paid' })]).then(
      ([orders, paid]) => { if (current) setFound({ year, orders, paid }); },
      (failure: unknown) => { if (current) setError(getErrorMessage(failure)); });
    return () => { current = false; };
  }, [year, round]);

  return {
    /** Null until the ones of this year came. */
    orders: found?.year === year ? found.orders : null,
    paid: found?.paid ?? [],
    error,
    reload: () => setRound(value => value + 1),
  };
}
