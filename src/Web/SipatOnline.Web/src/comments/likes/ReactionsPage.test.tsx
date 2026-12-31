import { cleanup, render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, useLocation } from 'react-router-dom';
import { afterEach, describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import ReactionsPage from './ReactionsPage';

vi.mock('@/api', async importOriginal => ({ ...(await importOriginal<typeof import('@/api')>()), getVideoLikeReport: vi.fn(), listCompanyComments: vi.fn() }));
afterEach(() => { cleanup(); vi.resetAllMocks(); });

const company = (id: string, name: string, over: Partial<api.CompanyComments> = {}): api.CompanyComments =>
  ({ id, name, isActive: true, enabled: true, comments: 0, questions: 0, reported: 0, lastAt: null, ...over });
const report: api.VideoLikeReport = {
  likes: 1, previousLikes: null, videos: 1, people: 1, comments: 0, replies: 0, commentLikes: 0, feedbacks: 1, rate: 50, days: [{ day: '2026-12-12', likes: 1 }],
  companies: [{ id: 'b', name: 'Boreal', likes: 1 }], rows: [], attention: [], topComments: [],
  latestFeedback: [{ author: 'Ana', company: 'Aurora', body: 'Gostei', sentAt: '2026-12-12T12:00:00Z', video: 'NR-35', likes: 0 }],
};

const Address = () => { const { pathname, search } = useLocation(); return <output data-testid="address">{pathname + search}</output>; };

describe("the operation's likes and comments", () => {
  it('opens on every company, narrows the likes to one, and puts first who has something waiting', async () => {
    vi.mocked(api.getVideoLikeReport).mockResolvedValue(report);
    vi.mocked(api.listCompanyComments).mockResolvedValue([company('a', 'Aurora', { comments: 9 }), company('b', 'Boreal', { comments: 2, questions: 1, reported: 1 }), company('c', 'Cedro')]);
    const user = userEvent.setup();
    render(<MemoryRouter><ReactionsPage /><Address /></MemoryRouter>);

    expect((await screen.findByText(/Gostei/)).closest('li')).toHaveTextContent('Ana · Aurora');
    expect(api.getVideoLikeReport).toHaveBeenLastCalledWith('all', undefined);
    expect(screen.getAllByRole('button', { name: /^Ver só a/ }).map(item => item.getAttribute('aria-label'))).toEqual(
      ['Ver só a Boreal: 1 curtida', 'Ver só a Aurora: 0 curtidas', 'Ver só a Cedro: 0 curtidas']);
    await user.click(screen.getByRole('button', { name: /Boreal/ }));
    expect(screen.getByLabelText('Empresa')).toHaveValue('b');
    expect(api.getVideoLikeReport).toHaveBeenLastCalledWith('b', undefined);

    await user.click(screen.getByRole('tab', { name: /Comentários/ }));
    const rows = within(await screen.findByRole('table', { name: 'Comentários por empresa' })).getAllByRole('row').slice(1);
    expect(rows.map(row => within(row).getByRole('link').getAttribute('href'))).toEqual(['b', 'a', 'c'].map(id => `/platform/companies/${id}/comentarios`));
    // each number opens the company on the comments it counts; no comment opens nothing
    expect(within(rows[2]).queryByRole('button')).toBeNull();
    await user.click(within(rows[0]).getAllByRole('button', { name: '1' })[1]);
    expect(screen.getByTestId('address')).toHaveTextContent('/platform/companies/b/comentarios?aba=denunciados');
  });
});
