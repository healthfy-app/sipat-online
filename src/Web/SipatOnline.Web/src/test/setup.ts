import '@testing-library/jest-dom/vitest';
import { configure } from '@testing-library/react';

// the portals, the pages and the windows load on demand: with every file running at once, the first one of each takes a while
configure({ asyncUtilTimeout: 10_000 });

// jsdom has no scrolling; the app scrolls to the top on every new screen
window.scrollTo = () => {};
