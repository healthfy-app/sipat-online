// @vitest-environment jsdom
import { afterEach, describe, expect, it, vi } from 'vitest';
import { draw, erase, redraw } from '../test/dom';
import { ErrorBoundary } from './ErrorBoundary';

function Page({ broken }: { broken: boolean }) {
  if (broken) throw new Error('piece missing');
  return <h1>a página</h1>;
}

afterEach(erase);

describe('a page that cannot be drawn', () => {
  it('shows the error until the address changes', async () => {
    vi.spyOn(console, 'error').mockImplementation(() => undefined);
    await draw(<ErrorBoundary address="a"><Page broken /></ErrorBoundary>);
    expect(document.body.textContent).toContain('Não foi possível abrir esta página');

    await redraw(<ErrorBoundary address="b"><Page broken={false} /></ErrorBoundary>);
    expect(document.body.textContent).toBe('a página');
    vi.restoreAllMocks();
  });
});
