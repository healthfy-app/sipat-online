import type { Camera, Object3D, Scene, WebGLRenderer } from 'three';

/**
 * The graphics card takes a good while over everything it draws for the first time. Who asks it to draw right away stops
 * the whole page until it is done; here it does that part on its own, and only who asked waits.
 */

/** how many milliseconds between one look at the card and the next, and how many it is waited for */
const glance = 10, patience = 10_000;

/** Waits for this, for a while; a card that was taken away has nothing more to do. */
async function until(renderer: WebGLRenderer, done: () => boolean) {
  const end = performance.now() + patience;
  while (!done() && !renderer.getContext().isContextLost() && performance.now() < end) await new Promise(resolve => { window.setTimeout(resolve, glance); });
}

/** the types of the library do not tell that a program knows this */
type Program = NonNullable<WebGLRenderer['info']['programs']>[number] & { isReady(): boolean };

/**
 * All that is here ready to be drawn in the light of this scene. The library has the same, but it only waits for one of the
 * ways each material is drawn in, and one on what bends and on what does not has two.
 */
export async function readyToDraw(renderer: WebGLRenderer, what: Object3D, camera: Camera, scene: Scene): Promise<void> {
  renderer.compile(what, camera, scene);
  const programs = () => (renderer.info.programs ?? []) as Program[];
  await until(renderer, () => programs().every(program => program.isReady()));
  // what the first drawing would ask about each: now the card has nothing else to do and answers at once
  programs().forEach(program => { program.getUniforms(); program.getAttributes(); });
}

/** The card is done with what it was last told to draw. */
export async function doneDrawing(renderer: WebGLRenderer): Promise<void> {
  const card = renderer.getContext() as WebGL2RenderingContext;
  const mark = card.fenceSync(card.SYNC_GPU_COMMANDS_COMPLETE, 0);
  if (!mark) return;
  card.flush();
  await until(renderer, () => card.getSyncParameter(mark, card.SYNC_STATUS) === card.SIGNALED);
  card.deleteSync(mark);
}
