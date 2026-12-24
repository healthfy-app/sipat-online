import '@testing-library/jest-dom/vitest';
import { configure } from '@testing-library/react';
import { afterEach } from 'vitest';

// a game, the player and most screens load on demand: on a busy machine the first import takes seconds
configure({ asyncUtilTimeout: 10_000 });

// jsdom has no scrolling; the app scrolls to the top on every new screen
window.scrollTo = () => {};

// the tests' browser belongs to somebody who asks for less motion: what a screen says does not wait for an animation
const { matchMedia } = window;
window.matchMedia = query => {
  const answer = matchMedia.call(window, query);
  return query.includes('prefers-reduced-motion') ? Object.defineProperty(answer, 'matches', { value: true }) : answer;
};

// a pointer written by a test is not one of the browser's, which refuses to hold it for an element
Element.prototype.setPointerCapture = () => {};

// what one test read is not kept for the next: the same event a change sent to the server says
afterEach(() => { window.dispatchEvent(new Event('sipat:written')); });
