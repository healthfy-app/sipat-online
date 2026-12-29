import { useId, useMemo } from 'react';
import { cornerOf, pictureSize, pieceOutline, type Cut } from './cut';

/** The drawing of a piece from its own corner: its part of the picture inside its outline, with a lit edge and a dark one. */
export function PiecePicture({ cut, piece, imageUrl }: { cut: Cut; piece: number; imageUrl: string }) {
  const clip = `piece-${useId().replace(/\W/g, '')}`;
  const outline = useMemo(() => pieceOutline(cut, piece), [cut, piece]);
  const { x, y } = cornerOf(cut, piece);
  return <>
    <clipPath id={clip}><path d={outline} /></clipPath>
    <g clipPath={`url(#${clip})`}>
      <image height={pictureSize(cut).height} href={imageUrl} preserveAspectRatio="xMidYMid slice" width={pictureSize(cut).width} x={-x} y={-y} />
      <path className="fill-none stroke-white/45" d={outline} strokeWidth="3" transform="translate(1 1)" />
    </g>
    <path className="fill-none stroke-black/45" d={outline} strokeWidth="1" vectorEffect="non-scaling-stroke" />
  </>;
}

/** A piece by itself, with the room its tabs take and the thickness of its card; the one chosen has a golden edge. */
export function LoosePiece({ cut, piece, imageUrl, chosen = false }: { cut: Cut; piece: number; imageUrl: string; chosen?: boolean }) {
  const { width, height, margin } = cut;
  const outline = pieceOutline(cut, piece);
  return <svg aria-hidden="true" className="block h-auto w-full" viewBox={`${-margin} ${-margin} ${width + margin * 2} ${height + margin * 2}`}>
    <path className="fill-black/45" d={outline} transform="translate(0 3.5)" />
    <PiecePicture cut={cut} imageUrl={imageUrl} piece={piece} />
    {chosen && <path className="fill-none stroke-signal stroke-3" d={outline} vectorEffect="non-scaling-stroke" />}
  </svg>;
}
