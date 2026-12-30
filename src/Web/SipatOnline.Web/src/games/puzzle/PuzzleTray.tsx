import type { Ref } from 'react';
import { useDraggable } from '@dnd-kit/core';
import { cn } from '@/lib/utils';
import type { Cut } from './cut';
import { LoosePiece } from './PiecePicture';

/** The pieces still to be placed, each where it was dealt: the others do not move when one leaves. */
export function PuzzleTray({ cut, imageUrl, pieces, used, chosen, onChoose, ref }: {
  cut: Cut; imageUrl: string; pieces: number[]; used: number[]; chosen: number | null;
  onChoose: (piece: number, byKeys: boolean) => void; ref: Ref<HTMLDivElement>;
}) {
  return <div className="grid gap-0.5 rounded-2xl bg-white/12 p-1.5 ring-1 ring-white/15 ring-inset" ref={ref} style={{ gridTemplateColumns: `repeat(${cut.columns}, minmax(0, 1fr))` }}>
    {pieces.map(piece => <TrayPiece chosen={chosen === piece} cut={cut} imageUrl={imageUrl} key={piece} onChoose={onChoose} piece={piece} used={used.includes(piece)} />)}
  </div>;
}

function TrayPiece({ cut, imageUrl, piece, used, chosen, onChoose }: {
  cut: Cut; imageUrl: string; piece: number; used: boolean; chosen: boolean; onChoose: (piece: number, byKeys: boolean) => void;
}) {
  const { listeners, setNodeRef, isDragging } = useDraggable({ id: `piece-${piece}`, disabled: used });
  return <button {...listeners} aria-label={`Peça ${piece + 1}`} aria-pressed={chosen} disabled={used} onClick={event => onChoose(piece, event.detail === 0)} ref={setNodeRef} type="button"
    className={cn('relative m-0 min-w-0 cursor-grab touch-none rounded-lg border-0 bg-transparent p-0 transition-[scale] duration-150 ease-out hover:scale-105 active:cursor-grabbing',
      'focus-visible:outline-3 focus-visible:outline-signal', used && 'invisible', isDragging && 'opacity-0', chosen && 'scale-110 hover:scale-110')}>
    <LoosePiece chosen={chosen} cut={cut} imageUrl={imageUrl} piece={piece} />
  </button>;
}
