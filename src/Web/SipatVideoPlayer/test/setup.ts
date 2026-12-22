import '@testing-library/jest-dom/vitest';
import { afterEach } from 'vitest';
import { resetLighter } from '../src/core/lighter';

// what one test's tab learned about its connection is not the next one's
afterEach(() => resetLighter());
