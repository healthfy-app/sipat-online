import { readCoverEdge } from './login/coverEdge';

/**
 * The colour around the edge of a loaded picture, as `rgb(r g b)`: what fills the space left around a piece that is
 * shown whole in a frame of another shape. It is the colour most of the edge has, the same the login page takes.
 * Null when the picture cannot be read (another origin, no canvas).
 */
export function imageEdgeColor(image: HTMLImageElement): string | null {
  return readCoverEdge(image)?.color ?? null;
}
