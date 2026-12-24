import { afterEach, beforeEach, vi } from 'vitest';
import { cleanup } from '@testing-library/react';
import { configureCompanyAdministration, type CompanyLevel } from './api';

/** What a page that is not theirs says to each of them. */
export const closed = (level: CompanyLevel) => (level === 'Coordinator' ? 'Esta página é do administrador da empresa' : 'Acesso não autorizado');

/** Each test starts signed out, at the sign-in address. */
export function prepareAppTests() {
  beforeEach(() => {
    configureCompanyAdministration(null);
    sessionStorage.clear();
    window.history.pushState({}, '', '/login');
  });

  afterEach(() => {
    cleanup();
    vi.restoreAllMocks();
    vi.unstubAllGlobals();
  });
}
