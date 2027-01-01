import { useEffect, useRef, useState, type RefObject } from 'react';
import type { SignupDesk } from '@/api';
import { useBriefly } from '@/lib/useBriefly';

type DeskColumn = 'links' | 'queue' | 'list';
/** What a column is showing only of: the open links, who waits by one way in, who of the HR list is missing (or, false, is in). */
interface Only { open: boolean; wayIn: string | null; missing: boolean | undefined }
const all: { [Column in DeskColumn]: Partial<Only> } = { links: { open: false }, queue: { wayIn: null }, list: { missing: undefined } };

/** A way in that has someone waiting: a link by its name, or the login page. */
export interface WayIn { id: string; name: string | null }
function wayInOf(desk: SignupDesk, id: string | null): WayIn | null {
  const link = desk.links.find(item => item.id === id);
  if (link) return link.waiting > 0 ? { id: link.id, name: link.name } : null;
  return id !== null && desk.door?.id === id && desk.door.waiting > 0 ? { id, name: null } : null;
}

export interface DeskColumns {
  refs: Record<DeskColumn, RefObject<HTMLElement | null>>;
  /** The one a number has just led to. */
  marked: DeskColumn | '';
  onlyOpen: boolean;
  /** Whose people the queue is showing only of: everyone again once nobody waits by it. */
  wayIn: WayIn | null;
  missing: boolean | undefined;
  /** Brings a column into sight, showing everything it has or only what is asked. */
  show: (column: DeskColumn, only?: Partial<Only>) => void;
}

/**
 * The columns of the desk are the lists of its numbers: a number leads to its column, which shows only what it counts.
 * `asked` is the column of the address, where they are one under the other.
 */
export function useDeskColumns(desk: SignupDesk | null, asked: string | null): DeskColumns {
  const links = useRef<HTMLElement>(null);
  const queue = useRef<HTMLElement>(null);
  const list = useRef<HTMLElement>(null);
  const refs = { links, queue, list };
  const [only, setOnly] = useState<Only>({ open: false, wayIn: null, missing: undefined });
  const [marked, mark] = useBriefly<DeskColumn | ''>('', 1600);
  const ready = desk !== null;
  useEffect(() => { if (ready) (asked === 'links' ? links : asked === 'lista' ? list : null)?.current?.scrollIntoView?.({ block: 'nearest' }); }, [asked, ready]);
  return {
    refs, marked, onlyOpen: only.open, wayIn: desk && wayInOf(desk, only.wayIn), missing: only.missing,
    show: (column, asking) => {
      setOnly(current => ({ ...current, ...all[column], ...asking }));
      mark(column);
      const { current: section } = refs[column];
      section?.scrollIntoView?.({ behavior: 'smooth', block: 'start' });
      section?.focus({ preventScroll: true });
    },
  };
}
