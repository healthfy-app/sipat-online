import { cleanup, render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import { PlanProvider } from '@/plans/PlanContext';
import ReadOnlyFence from './ReadOnlyFence';

afterEach(cleanup);
const caps = { customizeGrid: true, customBranding: true, customCertificate: true, quizzes: true, internalVideos: true, accessUntil: '2027-01-15', closed: true };
const page = (children: React.ReactNode, operator = false) => render(<MemoryRouter><PlanProvider capabilities={caps} companyName="Aurora" operator={operator} settled>
  <ReadOnlyFence>{children}</ReadOnlyFence></PlanProvider></MemoryRouter>);

describe('read-only page', () => {
  it('shuts only what is marked: "Carregar mais" and search stay live, a marked button explains', async () => {
    const more = vi.fn(); const save = vi.fn();
    page(<><div role="search"><input aria-label="Buscar" type="search" /></div>
      <button onClick={more} type="button">Carregar mais</button><button data-write onClick={save} type="button">Salvar</button></>);
    const user = userEvent.setup();
    await user.click(screen.getByRole('button', { name: 'Carregar mais' }));
    expect(more).toHaveBeenCalledOnce();
    await user.type(screen.getByRole('searchbox', { name: 'Buscar' }), 'x');
    expect(screen.getByRole('searchbox', { name: 'Buscar' })).toHaveValue('x');
    await user.click(screen.getByRole('button', { name: 'Salvar' }));
    expect(save).not.toHaveBeenCalled();
    expect(await screen.findByRole('dialog')).toHaveTextContent('A SIPAT da Aurora terminou em 15/01/2027.');
  });

  it('a marked menu line, which lives in a portal, explains instead of running', async () => {
    const remove = vi.fn();
    page(<DropdownMenu><DropdownMenuTrigger asChild><button type="button">Mais</button></DropdownMenuTrigger>
      <DropdownMenuContent><DropdownMenuItem data-write onSelect={remove}>Excluir</DropdownMenuItem></DropdownMenuContent></DropdownMenu>);
    const user = userEvent.setup();
    await user.click(screen.getByRole('button', { name: 'Mais' }));
    await user.click(await screen.findByRole('menuitem', { name: 'Excluir' }));
    expect(remove).not.toHaveBeenCalled();
    expect(await screen.findByRole('dialog')).toHaveTextContent('terminou em 15/01/2027');
  });

  it('a marked form cannot be submitted, and the operation is never held', async () => {
    const save = vi.fn((event: React.FormEvent) => event.preventDefault());
    const form = <form data-write onSubmit={save}><input aria-label="Nome" /><button type="submit">Gravar</button></form>;
    const user = userEvent.setup();
    page(form);
    await user.click(screen.getByRole('button', { name: 'Gravar' }));
    expect(save).not.toHaveBeenCalled();
    cleanup();
    page(form, true);
    await user.click(screen.getByRole('button', { name: 'Gravar' }));
    expect(save).toHaveBeenCalledOnce();
  });

  it('a link inside a marked form stays clickable', async () => {
    const open = vi.fn((event: React.MouseEvent) => event.preventDefault());
    page(<form data-write><a href="/exemplo.pdf" onClick={open}>Abrir PDF de exemplo</a></form>);
    await userEvent.setup().click(screen.getByRole('link', { name: 'Abrir PDF de exemplo' }));
    expect(open).toHaveBeenCalledOnce();
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
  });
});
