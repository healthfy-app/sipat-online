import { cleanup, render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Link, MemoryRouter, Route, Routes } from 'react-router-dom';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { leftInPortuguese } from '@/test/spanish';
import { PageBoundary } from './ErrorBoundary';

afterEach(() => { cleanup(); vi.restoreAllMocks(); });

function Broken(): never { throw new Error('boom'); }

describe('the boundary around a page', () => {
  it('keeps the menu, says what happened and is cleared by going to another page', async () => {
    vi.spyOn(console, 'error').mockImplementation(() => undefined);
    render(<MemoryRouter initialEntries={['/quebrada']}>
      <Link to="/outra">Outra</Link>
      <PageBoundary><Routes><Route element={<Broken />} path="/quebrada" /><Route element={<p>Chegou</p>} path="/outra" /></Routes></PageBoundary>
    </MemoryRouter>);

    const alert = screen.getByRole('alert');
    expect(screen.getByRole('button', { name: 'Tentar de novo' })).toBeVisible();
    expect(screen.getByRole('link', { name: 'Voltar ao início' })).toHaveAttribute('href', '/');
    expect(leftInPortuguese(alert)).toEqual([]);

    await userEvent.click(screen.getByRole('link', { name: 'Outra' }));
    expect(screen.getByText('Chegou')).toBeVisible();
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });
});
