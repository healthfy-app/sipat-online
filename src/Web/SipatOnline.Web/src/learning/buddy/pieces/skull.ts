/**
 * The head of who is bald. The one of the library is made to be under hair: it is flat on top, and swells where the hair
 * begins. With nothing over it that shows, so from the eyes up it gets a dome of its own, on any shape of face.
 */

/** the directions a face is measured in: around, and from top to bottom */
export const faceGrid = { around: 56, down: 36 };

/** the row of the grid the dome starts at, level with the eyes, and how high it goes over the middle of the head */
const start = 19, top = 0.49;
/** 2 is an ellipse; a little more is fuller at the sides, as the rest of the character is */
const fullness = 2.4;

/** How far the dome is in a direction that goes `out` and `up`, when it is `wide` at the height of `floor`. */
function reach(out: number, up: number, wide: number, floor: number): number {
  let near = 0, far = 1;
  for (let step = 0; step < 24; step += 1) {
    const at = (near + far) / 2;
    const within = (at * out / wide) ** fullness + (Math.max(0, at * up - floor) / (top - floor)) ** fullness < 1;
    if (within) near = at; else far = at;
  }
  return near;
}

/** What to add to the plain head, in each direction, for this shape of face with the dome on it. */
export function bareSkull(plain: Float32Array, apart?: Float32Array): Float32Array {
  const added = apart ? apart.slice() : new Float32Array(plain.length);
  for (let side = 0; side < faceGrid.around; side += 1) {
    const place = (row: number) => row * faceGrid.around + side;
    const angle = (row: number) => (Math.PI * row) / (faceGrid.down - 1);
    const edge = plain[place(start)] + added[place(start)];
    const wide = edge * Math.sin(angle(start)), floor = edge * Math.cos(angle(start));
    for (let row = 0; row < start; row += 1) added[place(row)] = reach(Math.sin(angle(row)), Math.cos(angle(row)), wide, floor) - plain[place(row)];
  }
  return added;
}
