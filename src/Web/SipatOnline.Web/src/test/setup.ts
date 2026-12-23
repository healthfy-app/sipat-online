import '@testing-library/jest-dom/vitest';
import { afterEach } from 'vitest';

// jsdom has no scrolling; the app scrolls to the top on every new screen
window.scrollTo = () => {};

// what one test read is not kept for the next: the same event a change sent to the server says
afterEach(() => { window.dispatchEvent(new Event('sipat:written')); });
