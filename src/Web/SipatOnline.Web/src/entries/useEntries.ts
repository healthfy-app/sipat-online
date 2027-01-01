import { useCallback } from 'react';
import { listEntries, type EntryFigure, type EntryGroup, type EntryPage, type EntryRow } from '@/api';
import { useServerPage } from '@/lib/useServerPage';
import { say } from '@/signup/signupText';
import { placeOf } from './entryStatus';

/** An answer of the list, with what was asked for it. */
type Book = EntryPage & { group: EntryGroup; search: string; figure: EntryFigure | undefined };

/** One of the lists of Pendentes, a page at a time, as searched; with a `figure`, only what that number of the top counts. */
export function useEntries(group: EntryGroup, search: string, figure: EntryFigure | undefined) {
  const read = useCallback((part: { offset: number; limit: number }) =>
    listEntries({ ...part, group, search, figure }).then((found): Book => ({ ...found, group, search, figure })), [figure, group, search]);
  const { answer: book, change, ...list } = useServerPage(read, say);

  /** What the server answered of one line takes the place of the old one, and the list is read again around it. */
  const replace = (line: EntryRow) => change(now => withLine(now, line));
  return { ...list, book, replace };
}

/** The counts of the tabs move with the line, so that they do not wait for the next answer. */
function withLine(book: Book, line: EntryRow): Book {
  const old = book.items.find(item => item.id === line.id);
  if (!old) return book;
  const counts = { ...book.counts };
  counts[placeOf(old)]--;
  counts[placeOf(line)]++;
  return { ...book, counts, items: book.items.map(item => (item === old ? line : item)) };
}
