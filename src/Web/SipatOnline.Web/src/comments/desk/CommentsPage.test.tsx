import { cleanup, render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import { leftInPortuguese } from '@/test/spanish';
import { UnitScopeProvider } from '@/trainings/audience/unitScope';
import CommentsPage from './CommentsPage';

vi.mock('@/api', async importOriginal => ({
  ...(await importOriginal<typeof import('@/api')>()),
  listComments: vi.fn(), getCompanyRegistry: vi.fn(), saveCommentSettings: vi.fn(),
}));

const comment = (id: number, author: string, over: Partial<api.ModeratedComment> = {}): api.ModeratedComment => ({
  id, authorId: author, author, picture: null, unit: 'Vila Velha', mine: false, fromOperation: false, fromCompany: false, muted: false, body: `Comentário de ${author}`, sentAt: '2026-12-01T12:00:00Z',
  video: 'Uso do EPI', training: 'SIPAT 2026', removed: false, removedBy: null, hidden: false, preserved: false, reports: [], parent: null, replies: [], mayMute: true, mayModerate: true, ...over,
});
const desk = (items: api.ModeratedComment[], over: Partial<api.CommentDesk> = {}): api.CommentDesk =>
  ({ enabled: true, operation: false, inPlan: true, counts: { all: items.length, questions: 0, reported: 0, removed: 0 }, trainings: [], items, more: false, ...over });

beforeEach(() => {
  localStorage.clear();
  vi.mocked(api.getCompanyRegistry).mockResolvedValue({
    units: [{ id: 'vila', name: 'Vila Velha', isActive: true, peopleCount: 3 }], sectors: [],
  });
});
afterEach(() => { cleanup(); vi.resetAllMocks(); });

const open = (mine: boolean) => {
  render(<MemoryRouter><UnitScopeProvider enabled mine={mine} scopeKey="acme"><CommentsPage /></UnitScopeProvider></MemoryRouter>);
  return userEvent.setup();
};

describe('the comments of the company', () => {
  it('lets a coordinator remove and silence only what is of the unit; what the company answered there is to be read', async () => {
    vi.mocked(api.listComments).mockResolvedValue(desk([
      comment(1, 'Ana Lima', { replies: [comment(2, 'Administração', { authorId: '00000000-0000-0000-0000-000000000000', unit: null, fromCompany: true, mayMute: false, mayModerate: false })] }),
      comment(3, 'Caio Coordenador', { mayMute: false }),
    ]));
    const user = open(true);
    expect(await screen.findByText('Comentário de Ana Lima')).toBeVisible();
    expect(screen.getByText('GESTÃO DA UNIDADE')).toBeVisible();
    expect(screen.queryByLabelText(/Comentários ligados/)).not.toBeInTheDocument();
    expect(screen.getByText('Comentário de Administração')).toBeVisible();
    expect(screen.queryByRole('button', { name: 'Opções do comentário de Administração' })).not.toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Opções do comentário de Caio Coordenador' }));
    expect(await screen.findByRole('menuitem', { name: 'Remover' })).toBeVisible();
    expect(screen.queryByRole('menuitem', { name: 'Silenciar a pessoa' })).not.toBeInTheDocument();
    await user.keyboard('{Escape}');
    await user.click(screen.getByRole('button', { name: 'Opções do comentário de Ana Lima' }));
    expect(await screen.findByRole('menuitem', { name: 'Silenciar a pessoa' })).toBeVisible();
  });

  it('opens on the tab its address asks for', async () => {
    vi.mocked(api.listComments).mockResolvedValue(desk([comment(1, 'Ana Lima')], { counts: { all: 3, questions: 1, reported: 1, removed: 0 } }));
    render(<MemoryRouter initialEntries={['/admin/comentarios?aba=perguntas']}><UnitScopeProvider enabled mine={false} scopeKey="acme"><CommentsPage /></UnitScopeProvider></MemoryRouter>);
    expect(await screen.findByRole('tab', { name: /Perguntas sem resposta/ })).toHaveAttribute('aria-selected', 'true');
    expect(api.listComments).toHaveBeenLastCalledWith(expect.objectContaining({ view: 'questions' }));
    await userEvent.click(screen.getByRole('tab', { name: /Todos/ }));
    expect(api.listComments).toHaveBeenLastCalledWith(expect.objectContaining({ view: 'all' }));
  });

  it('tells a coordinator that they are off, and who turns them on', async () => {
    vi.mocked(api.listComments).mockResolvedValue(desk([], { enabled: false }));
    open(true);
    expect(await screen.findByText(/Os comentários estão desligados na sua empresa/)).toHaveTextContent('Quem liga é o administrador.');
    expect(screen.queryByLabelText(/Comentários desligados/)).not.toBeInTheDocument();
  });

  it('says which plan has them, in Spanish too', async () => {
    vi.mocked(api.listComments).mockResolvedValue(desk([], { inPlan: false }));
    open(false);
    expect(leftInPortuguese(await screen.findByText(/^O plano desta empresa não tem comentários/))).toEqual([]);
  });

  it('is turned on and off by who answers for the company', async () => {
    vi.mocked(api.listComments).mockResolvedValue(desk([]));
    vi.mocked(api.saveCommentSettings).mockResolvedValue({ enabled: false });
    const user = open(false);
    await user.click(await screen.findByLabelText(/Comentários ligados/));
    expect(api.saveCommentSettings).toHaveBeenCalledWith(false);
    expect(screen.getByText('GESTÃO DA EMPRESA')).toBeVisible();
  });
});
