import { act, type ReactNode } from 'react';
import { createRoot, type Root } from 'react-dom/client';

/** For the few tests that need a page: draws it in jsdom, as React does in the browser, with no library beside it. */
Object.assign(globalThis, { IS_REACT_ACT_ENVIRONMENT: true });

let root: Root | null = null;

// jsdom goes back and forward some time after it is asked, longer on a busy machine: count the ones still on their way
let travelling = 0;
window.addEventListener('popstate', () => { travelling = Math.max(0, travelling - 1); });
for (const move of ['go', 'back', 'forward'] as const) {
  const real = window.history[move].bind(window.history) as (delta?: number) => void;
  window.history[move] = (delta?: number) => { travelling++; real(delta); };
}

const pause = () => new Promise<void>(done => setTimeout(done, 20));

export const settle = () => act(async () => {
  const until = Date.now() + 2000;
  do await pause(); while (travelling > 0 && Date.now() < until);
  await pause();
});

/** Draws the page anew: a second call is what a reload is to it, with the history of the browser kept as it was. */
export async function draw(page: ReactNode) {
  await erase();
  const place = document.body.appendChild(document.createElement('div'));
  root = createRoot(place);
  await redraw(page);
}

export async function redraw(page: ReactNode) {
  await act(async () => root?.render(page));
  await settle();
}

export async function erase() {
  if (root) await act(async () => root?.unmount());
  root = null;
  document.body.replaceChildren();
}

export async function run(action: () => void) {
  await act(async () => action());
  await settle();
}
