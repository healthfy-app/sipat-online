/** One inner line of the picture: the side its tab goes to, and how far from the middle it is. */
interface CutLine { side: 1 | -1; shift: number }
/** By piece: the line it shares with the one at its right, and with the one below. */
interface CutLines { right: CutLine[]; below: CutLine[] }

/** A picture cut into pieces that fit into each other, with as many rows as columns. */
export interface Cut extends CutLines {
  columns: number;
  /** A piece without its tabs, and the room they may take around it. */
  width: number;
  height: number;
  margin: number;
}

type Point = readonly [number, number];

/** The lines are drawn by chance: no two games are cut the same, and a piece is told by its shape too. */
export function drawLines(pieces: number): CutLines {
  const some = () => Array.from({ length: pieces }, (): CutLine => ({ side: Math.random() < 0.5 ? -1 : 1, shift: (Math.random() - 0.5) * 0.18 }));
  return { right: some(), below: some() };
}

/** `ratio`: of the picture, width over height; its pieces have the same. */
export function cutPicture(columns: number, ratio: number, lines: CutLines): Cut {
  const width = 100 * ratio;
  return { ...lines, columns, width, height: 100, margin: Math.min(width, 100) * 0.32 };
}

export const pictureSize = ({ columns, width, height }: Cut) => ({ width: columns * width, height: columns * height });

/** Where the piece is in the picture. */
export const cornerOf = ({ columns, width, height }: Cut, piece: number) => ({ x: piece % columns * width, y: Math.floor(piece / columns) * height });

/** A line from one end to the other, as the points of its curves: how far along it, and how far out. */
function tabbed(length: number, size: number, { side, shift }: CutLine): Point[] {
  const middle = length / 2 + shift * size;
  const at = (along: number, out: number): Point => [middle + along * size, out * size * side];
  return [
    [0, 0],
    [middle * 0.6, 0], at(-0.06, -0.07), at(-0.085, 0.04),
    at(-0.1, 0.11), at(-0.175, 0.08), at(-0.175, 0.185),
    at(-0.175, 0.315), at(0.175, 0.315), at(0.175, 0.185),
    at(0.175, 0.08), at(0.1, 0.11), at(0.085, 0.04),
    at(0.06, -0.07), [length - (length - middle) * 0.6, 0], [length, 0],
  ];
}

/** The outline of a piece, from its own corner: a flat side where the picture ends, a tab or a hole everywhere else. */
export function pieceOutline({ columns, width, height, right, below }: Cut, piece: number): string {
  const size = Math.min(width, height);
  const column = piece % columns;
  const row = Math.floor(piece / columns);
  const side = (length: number, line: CutLine | null): Point[] => line ? tabbed(length, size, line) : [[0, 0], [length, 0]];
  const top = side(width, row > 0 ? below[piece - columns] : null);
  const rightSide = side(height, column < columns - 1 ? right[piece] : null).map(([along, out]): Point => [width + out, along]);
  const bottom = side(width, row < columns - 1 ? below[piece] : null).map(([along, out]): Point => [along, height + out]).reverse();
  const left = side(height, column > 0 ? right[piece - 1] : null).map(([along, out]): Point => [out, along]).reverse();
  const drawn = ([, ...points]: Point[]) => `${points.length > 1 ? 'C' : 'L'}${points.map(point => point.map(value => value.toFixed(1)).join(' ')).join(' ')}`;
  return `M0 0${[top, rightSide, bottom, left].map(drawn).join('')}Z`;
}
