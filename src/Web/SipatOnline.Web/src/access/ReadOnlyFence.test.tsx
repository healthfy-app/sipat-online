import { cleanup, render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { PlanProvider } from '@/plans/PlanContext';
import ReadOnlyFence from './ReadOnlyFence';

afterEach(cleanup);
const caps = { customizeGrid: true, customBranding: true, customCertificate: true, quizzes: true, internalVideos: true, accessUntil: '2027-01-15', closed: true };

describe('read-only page', () => {
  it('grays only what changes: search and copy still work, saving explains', async () => {
    const save = vi.fn(); const copy = vi.fn();
    render(<MemoryRouter><PlanProvider capabilities={caps} companyName="Aurora" settled>
      <ReadOnlyFence><div role="search"><input aria-label="Buscar" type="search" /></div>
        <button onClick={copy} type="button">Copiar link</button><button onClick={save} type="button">Salvar</button></ReadOnlyFence>
    </PlanProvider></MemoryRouter>);
    const user = userEvent.setup();
    await user.click(screen.getByRole('button', { name: 'Copiar link' }));
    expect(copy).toHaveBeenCalledOnce();
    await user.type(screen.getByRole('searchbox', { name: 'Buscar' }), 'x');
    expect(screen.getByRole('searchbox', { name: 'Buscar' })).toHaveValue('x');
    await user.click(screen.getByRole('button', { name: 'Salvar' }));
    expect(save).not.toHaveBeenCalled();
    expect(await screen.findByRole('dialog')).toHaveTextContent('A SIPAT da Aurora terminou em 15/01/2027.');
  });
});
