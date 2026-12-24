import '@testing-library/jest-dom/vitest';
import { configure } from '@testing-library/react';
import { afterEach } from 'vitest';

// a game, the player and most screens load on demand: on a busy machine the first import takes seconds
configure({ asyncUtilTimeout: 10_000 });

// jsdom has no scrolling; the app scrolls to the top on every new screen
window.scrollTo = () => {};

// what one test read is not kept for the next: the same event a change sent to the server says
afterEach(() => { window.dispatchEvent(new Event('sipat:written')); });
