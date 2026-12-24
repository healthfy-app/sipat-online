import { useMemo, useState } from 'react';
import { usePageSize } from '@/components/ui/pagination';
import { useShownSelection } from '@/lib/useShownSelection';
import type { ParticipantProgressSummary } from '@/dashboard/participantProgress';

/**
 * The page of the collaborators on screen and who is picked in it. `listKey` names the search and the filters: when it
 * changes the list is another one, read from its first page. "Selecionar todos" takes the page on screen only.
 */
export function useCollaboratorList(found: ParticipantProgressSummary[], listKey: string) {
  const [size, setSize] = usePageSize();
  // the page belongs to the list it was chosen in: no effect after the render to go back to the first
  const [chosenPage, setChosenPage] = useState({ key: listKey, page: 0 });
  const pageCount = Math.max(1, Math.ceil(found.length / size));
  const page = Math.min(chosenPage.key === listKey ? chosenPage.page : 0, pageCount - 1);
  const setPage = (next: number) => setChosenPage({ key: listKey, page: next });
  const rows = useMemo(() => found.slice(page * size, (page + 1) * size), [found, page, size]);
  const ids = useMemo(() => rows.map(item => item.participant.id), [rows]);
  const { selected, setSelected } = useShownSelection(ids, [listKey, page, size]);
  const toggle = (id: string) => setSelected(current => { const next = new Set(current); if (!next.delete(id)) next.add(id); return next; });
  const toggleAll = () => setSelected(ids.every(id => selected.has(id)) ? new Set() : new Set(ids));
  return { rows, total: found.length, page, size, setPage, setSize, selected, setSelected, toggle, toggleAll };
}
