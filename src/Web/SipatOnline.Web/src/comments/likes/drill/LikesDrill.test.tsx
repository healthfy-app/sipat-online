import { cleanup, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import { LikesBoard } from '../LikesBoard';

vi.mock('@/api', async importOriginal => ({
  ...(await importOriginal<typeof import('@/api')>()),
  getVideoLikeReport: vi.fn(), listGivenLikes: vi.fn(), listLikers: vi.fn(), listWatchers: vi.fn(), listLikedComments: vi.fn(), listCommentLikers: vi.fn(),
  getLearningParticipantReport: vi.fn(), getParticipantOutcomes: vi.fn(),
}));
afterEach(() => { cleanup(); vi.resetAllMocks(); });

const at = '2026-12-08T15:00:00Z';
const ana = { personId: 'ana', person: 'Ana Souza', login: 'ana.souza', companyId: 'aurora', company: 'Aurora' };
const report: api.VideoLikeReport = {
  likes: 12, previousLikes: 4, videos: 1, people: 9, comments: 3, replies: 1, commentLikes: 2, feedbacks: 5, rate: 40, days: [{ day: '2026-12-07', likes: 0 }, { day: '2026-12-08', likes: 12 }],
  companies: [], attention: [], latestFeedback: [],
  rows: [{ reference: 'catalog:nr35', title: 'Trabalho em altura', picture: null, frame: null, provider: 'Sipat', likes: 12, viewers: 30, rate: 40, comments: 3, feedbacks: 5, lastLikedAt: at, companies: [] }],
  topComments: [{ id: 7, author: 'Beto', company: 'Aurora', body: 'Muito claro', sentAt: at, likes: 2, answer: false, video: 'Trabalho em altura', picture: null, frame: null }],
};
const part = <Row,>(items: Row[], totalCount = items.length) => ({ items, totalCount });
const open = async (props: Partial<Parameters<typeof LikesBoard>[0]> = {}) => {
  vi.mocked(api.getVideoLikeReport).mockResolvedValue(report);
  render(<MemoryRouter><LikesBoard period="30" {...props} /></MemoryRouter>);
  await screen.findByText('Os mais curtidos');
  return userEvent.setup();
};

describe('what is behind the numbers of the likes', () => {
  it('opens the likes of the same days as the number, looks for them on the server and goes on to the person', async () => {
    vi.mocked(api.listGivenLikes).mockResolvedValue(part([{ ...ana, id: '1', reference: 'catalog:nr35', title: 'Trabalho em altura', likedAt: at, words: 'Gostei' }], 12));
    vi.mocked(api.getLearningParticipantReport).mockResolvedValue({ participantId: 'ana', displayName: 'Ana Souza', loginIdentifier: 'ana.souza', tracks: [] });
    vi.mocked(api.getParticipantOutcomes).mockResolvedValue({ games: [], certificates: [] } as never);
    const user = await open();

    await user.click(screen.getByRole('button', { name: '12', description: 'Ver as curtidas' }));
    const panel = screen.getByRole('dialog', { name: 'Curtidas nos vídeos' });
    expect(await within(panel).findByText('“Gostei”')).toBeInTheDocument();
    expect(within(panel).getByText('Últimos 30 dias')).toBeInTheDocument();
    expect(api.listGivenLikes).toHaveBeenLastCalledWith(null, { days: 30 }, { offset: 0, limit: 100, search: '', sort: 'likedAt', descending: true });

    await user.type(within(panel).getByRole('searchbox', { name: 'Buscar por pessoa ou pelo que escreveu' }), 'gos');
    await waitFor(() => expect(api.listGivenLikes).toHaveBeenLastCalledWith(null, { days: 30 }, expect.objectContaining({ search: 'gos' })));
    // what the server has no order for is only a title
    expect(within(panel).queryByRole('button', { name: 'Vídeo' })).toBeNull();
    await user.click(within(panel).getByRole('button', { name: 'Colaborador' }));
    await waitFor(() => expect(api.listGivenLikes).toHaveBeenLastCalledWith(null, { days: 30 }, expect.objectContaining({ sort: 'name', descending: false })));

    await user.click(within(panel).getByRole('button', { name: /Ana Souza/ }));
    expect(await screen.findByRole('dialog', { name: 'Ana Souza' })).toBeInTheDocument();
    expect(api.getLearningParticipantReport).toHaveBeenCalledWith('ana', undefined);
  });

  it('opens a day, a video, who watched it and who liked a comment by their own numbers', async () => {
    vi.mocked(api.listGivenLikes).mockResolvedValue(part([]));
    vi.mocked(api.listWatchers).mockResolvedValue(part([{ ...ana, id: '1', watched: 80, liked: true, lastAt: at }]));
    vi.mocked(api.listCommentLikers).mockResolvedValue(part([{ ...ana, id: '1', likedAt: at }]));
    const user = await open();
    const back = () => user.click(within(screen.getByRole('dialog')).getByRole('button', { name: /Fechar/ }));

    await user.click(screen.getByRole('button', { name: /^12 curtidas · / }));
    expect(screen.getByRole('dialog', { name: 'Curtidas de 08/12/2026' })).toBeInTheDocument();
    await waitFor(() => expect(api.listGivenLikes).toHaveBeenLastCalledWith(null, { day: '2026-12-08' }, expect.anything()));
    await back();
    await user.click(await screen.findByRole('button', { name: '12', description: 'Ver quem curtiu' }));
    await waitFor(() => expect(api.listGivenLikes).toHaveBeenLastCalledWith(null, { days: 30, reference: 'catalog:nr35' }, expect.anything()));
    expect(screen.getByRole('dialog', { name: 'Trabalho em altura' })).toBeInTheDocument();
    await back();
    await user.click(await screen.findByRole('button', { name: '30 que assistiram' }));
    expect(await screen.findByRole('cell', { name: 'Sim' })).toBeInTheDocument();
    expect(api.listWatchers).toHaveBeenLastCalledWith(null, 'catalog:nr35', expect.objectContaining({ sort: 'watched', descending: true }));
    await back();
    await user.click(await screen.findByRole('button', { name: /^2 curtidas/ }));
    expect(await screen.findByRole('dialog', { name: 'Quem curtiu o comentário' })).toBeInTheDocument();
    await waitFor(() => expect(api.listCommentLikers).toHaveBeenLastCalledWith(null, '7', 30, expect.anything()));
  });

  it('says whose each person is on a page of many companies, and leaves who is gone without a way on', async () => {
    vi.mocked(api.listLikers).mockResolvedValue(part([{ ...ana, id: '1', likes: 3, feedbacks: 1, likedAt: at }, { ...ana, personId: 'x', id: '2', person: null, login: null, likes: 1, feedbacks: 0, likedAt: at }]));
    vi.mocked(api.getLearningParticipantReport).mockReturnValue(new Promise(() => undefined));
    vi.mocked(api.getParticipantOutcomes).mockReturnValue(new Promise(() => undefined));
    const user = await open({ companyId: 'all' });

    await user.click(screen.getByRole('button', { name: 'Pessoas que curtiram' }));
    const list = await screen.findByRole('table', { name: 'Pessoas que curtiram' });
    expect(within(list).getByText('ana.souza · Aurora')).toBeInTheDocument();
    expect(within(list).getByText('Pessoa removida').closest('button')).toBeNull();
    await user.click(within(list).getByRole('button', { name: /Ana Souza/ }));
    await waitFor(() => expect(api.getLearningParticipantReport).toHaveBeenCalledWith('ana', 'aurora'));
  });
});
