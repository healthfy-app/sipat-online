import { useRef, useState, type KeyboardEvent, type PointerEvent } from 'react';
import { motion } from 'motion/react';
import { limits } from '@/lib/limits';
import { cn } from '@/lib/utils';
import { play } from '../sound';
import { lineBetween, nearestEnd, type Cell, type HiddenWord, type WordGrid } from './wordGrid';

/** The colour of each word found, on the board and in the list: white is read on all of them. */
export const wordMarks = [
  { line: 'stroke-action', name: 'bg-action' }, { line: 'stroke-ocean-531', name: 'bg-ocean-531' },
  { line: 'stroke-coral-487', name: 'bg-coral-487' }, { line: 'stroke-plum-563', name: 'bg-plum-563' },
  { line: 'stroke-gold-478', name: 'bg-gold-478' }, { line: 'stroke-cover-2-light', name: 'bg-cover-2-light' },
  { line: 'stroke-copper-594', name: 'bg-copper-594' }, { line: 'stroke-moss-537', name: 'bg-moss-537' },
];

interface Line { from: Cell; to: Cell }
const isSame = (first: Cell, second: Cell) => first.row === second.row && first.column === second.column;
const isOn = (cells: Cell[], cell: Cell) => cells.some(other => isSame(other, cell));
const arrows: Record<string, Cell> = {
  ArrowUp: { row: -1, column: 0 }, ArrowDown: { row: 1, column: 0 }, ArrowLeft: { row: 0, column: -1 }, ArrowRight: { row: 0, column: 1 },
};
const ends = ({ from, to }: Line) => ({ x1: from.column + 0.5, y1: from.row + 0.5, x2: to.column + 0.501, y2: to.row + 0.5 });

/**
 * The square of letters. A word is taken by a line over it: with the finger along it, with a tap on each end, or with the
 * arrows and Enter. `onLine` tells whether the line is a word.
 */
export function LetterBoard({ grid: { size, letters }, found, hinted, onLine }: {
  grid: WordGrid; found: HiddenWord[];
  /** The first letter of a word somebody asked for help with. */
  hinted: Cell | null;
  onLine: (from: Cell, to: Cell) => boolean;
}) {
  const [line, setLine] = useState<Line | null>(null);
  const [refused, setRefused] = useState<Line & { time: number } | null>(null);
  const [cursor, setCursor] = useState<Cell | null>(null);
  const board = useRef<HTMLDivElement>(null);
  const dragging = useRef(false);
  /** The letter that was waiting was pressed again: let go there, it waits no more. */
  const again = useRef(false);

  function finish(from: Cell, to: Cell) {
    setLine(null);
    if (lineBetween(from, to).length < limits.fewestLetters) return;
    if (!onLine(from, to)) setRefused(last => ({ from, to, time: (last?.time ?? 0) + 1 }));
  }

  function cellAt({ clientX, clientY }: PointerEvent): Cell {
    const box = board.current!.getBoundingClientRect();
    const inside = (share: number) => Math.min(size - 1, Math.max(0, Math.floor(share * size)));
    return { row: inside((clientY - box.top) / box.height), column: inside((clientX - box.left) / box.width) };
  }

  function press(event: PointerEvent<HTMLDivElement>) {
    const cell = cellAt(event);
    play('tap');
    // a letter is waiting: this is the other end
    if (line && !isSame(line.from, cell)) { finish(line.from, nearestEnd(line.from, cell, size)); return; }
    event.currentTarget.setPointerCapture?.(event.pointerId);
    dragging.current = true;
    again.current = !!line;
    setLine({ from: cell, to: cell });
  }

  function drag(event: PointerEvent) {
    if (!dragging.current || !line) return;
    const to = nearestEnd(line.from, cellAt(event), size);
    if (!isSame(to, line.to)) setLine({ from: line.from, to });
  }

  function release() {
    if (!dragging.current) return;
    dragging.current = false;
    if (line && !isSame(line.from, line.to)) finish(line.from, line.to);
    else if (again.current) setLine(null);
  }

  function type(event: KeyboardEvent) {
    const at = cursor ?? { row: 0, column: 0 };
    const step = arrows[event.key];
    if (step) {
      const next = { row: Math.min(size - 1, Math.max(0, at.row + step.row)), column: Math.min(size - 1, Math.max(0, at.column + step.column)) };
      setCursor(next);
      if (line) setLine({ from: line.from, to: nearestEnd(line.from, next, size) });
    } else if (event.key !== 'Enter' && event.key !== ' ') return;
    else if (line) finish(line.from, nearestEnd(line.from, at, size));
    else { setCursor(at); setLine({ from: at, to: at }); }
    event.preventDefault();
  }

  const lit = line ? lineBetween(line.from, line.to) : [];
  const taken = found.flatMap(({ from, to }) => lineBetween(from, to));
  return <div aria-label="Quadro de letras. Ande com as setas e aperte Enter na primeira e na última letra da palavra." onBlur={() => setCursor(null)} onKeyDown={type}
    onPointerCancel={() => { dragging.current = false; setLine(null); }} onPointerDown={press} onPointerMove={drag} onPointerUp={release} ref={board} role="application" tabIndex={0}
    className="@container relative grid aspect-square w-full cursor-pointer touch-none rounded-2xl bg-white shadow-[0_24px_48px_-28px_rgb(0_0_0/85%)] select-none focus-visible:outline-3 focus-visible:outline-offset-3 focus-visible:outline-signal"
    style={{ gridTemplateColumns: `repeat(${size}, minmax(0, 1fr))` }}>
    <svg aria-hidden="true" className="absolute inset-0 size-full [stroke-linecap:round] [stroke-width:.8]" viewBox={`0 0 ${size} ${size}`}>
      {found.map((item, place) => <line className={wordMarks[place % wordMarks.length].line} key={item.word} {...ends(item)} />)}
      {refused && <motion.line animate={{ opacity: 0 }} className="stroke-coral-162" initial={{ opacity: 1 }} key={refused.time} transition={{ duration: 0.9 }} {...ends(refused)} />}
      {line && <line className="stroke-signal" {...ends(line)} />}
    </svg>
    {letters.flatMap((row, rowIndex) => row.map((letter, columnIndex) => {
      const cell = { row: rowIndex, column: columnIndex };
      return <span className={cn('relative grid place-items-center font-display leading-none font-semibold text-forest', isOn(taken, cell) && !isOn(lit, cell) && 'text-white',
        cursor && isSame(cursor, cell) && 'rounded-full outline-2 -outline-offset-2 outline-forest', hinted && isSame(hinted, cell) && 'rounded-full bg-signal text-forest-deep motion-safe:animate-pulse')}
        key={`${rowIndex}-${columnIndex}`} style={{ fontSize: `${58 / size}cqw` }}>{letter}</span>;
    }))}
  </div>;
}
