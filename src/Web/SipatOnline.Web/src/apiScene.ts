import { afterEach, vi } from 'vitest';
import { configureCompanyAdministration, forgetAntiforgeryToken } from './api';

/** No company, token or stubbed fetch passes from one test to the next. */
export function prepareApiTests() {
  afterEach(() => {
    configureCompanyAdministration(null);
    forgetAntiforgeryToken();
    vi.unstubAllGlobals();
  });
}
