import { useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import type { EntryRow } from '@/api';
import { ErrorNote } from '@/components/ui/note';
import { Page, PageHeader } from '@/components/ui/page';
import { Pagination } from '@/components/ui/pagination';
import { useDebounced } from '@/lib/useDebounced';
import { useWhileSeen } from '@/lib/useWhileSeen';
import LoadingState from '@/components/LoadingState';
import { EntryCard } from './EntryCard';
import { EntryChangeDialog } from './EntryChangeDialog';
import { EntryNotices } from './EntryNotices';
import { EntrySummary } from './EntrySummary';
import { groupOf, isTab } from './entryGroups';
import { EntryTabs } from './EntryTabs';
import { askingOf } from './entryWords';
import { NoEntries } from './NoEntries';
import { useEntries } from './useEntries';
import { useEntryFocus } from './useEntryFocus';
import { useEntryMoves } from './useEntryMoves';

const refreshEvery = 20_000;

/**
 * The companies that bought by boleto and did not wait for the payment. Letting one in does not take it out of the pending
 * ones: it stays there until it pays, and the operation moves its entry and its payment apart, whenever it wants. Who
 * buys, pays or is decided elsewhere shows up by itself.
 */
export default function EntriesPage() {
  const [params, setParams] = useSearchParams();
  const asked = params.get('aba');
  const tab = isTab(asked) ? asked : 'pendentes';
  const [query, setQuery] = useState('');
  const group = groupOf[tab];
  const search = useDebounced(query.trim(), 300);
  // with a list on the screen, a round that fails is followed by another: `down` is only told when there is none to show
  const { book, behind, down, busy, page, setPage, size, setSize, load, replace } = useEntries(group, search);
  const { list, follow } = useEntryFocus(book);
  const moves = useEntryMoves({ tab, replace, load, follow });
  useWhileSeen(() => load(true), moves.working.length > 0 ? null : refreshEvery);

  // the list of another tab is not this one while the server has not answered
  const current = book?.group === group ? book : null;
  // only a list read without a search says that there is nobody at all
  const nobody = book !== null && !book.search && book.counts.deciding + book.counts.owing + book.counts.settled + book.counts.closed === 0;
  const { doubtful } = moves;
  const doubt = doubtful && askingOf(doubtful);
  const card = (row: EntryRow) => <EntryCard busy={moves.working.includes(row.id)} chatAddress={book?.chatAddress ?? ''} key={row.id} onChange={moves.change} onCopy={moves.copy} onJoined={moves.joined} row={row} />;

  return <Page>
    <PageHeader description="Quem comprou por boleto e não esperou o banco. A entrada e o pagamento são separados: mude cada um quando quiser." eyebrow="OPERAÇÃO" title="Empresas pendentes" />
    <EntryNotices notice={moves.notice} onDismiss={moves.dismiss} refusal={moves.refusal} />
    {down && (!book || behind) && <ErrorNote retry={load}>{down}</ErrorNote>}
    {!book && !down && <LoadingState>Carregando as empresas pendentes...</LoadingState>}
    {nobody && <NoEntries />}

    {book && !nobody && <>
      <EntrySummary numbers={book.numbers} />
      <EntryTabs book={book} card={card} current={current} down={down} onQuery={setQuery} query={query} ref={list} tab={tab}
        onTab={next => setParams(next === 'pendentes' ? {} : { aba: next }, { replace: true })}
        pagination={current && current.totalCount > 0 && <Pagination busy={busy} label="Páginas das pendentes" onPage={setPage} onSize={setSize} page={page} size={size} total={current.totalCount} />} />
    </>}

    {doubtful && doubt && <EntryChangeDialog asking={doubt} onClose={moves.close} onConfirm={() => moves.make(doubtful)} />}
  </Page>;
}
