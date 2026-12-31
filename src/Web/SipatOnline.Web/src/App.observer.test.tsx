import { beforeEach, describe, expect, it, vi } from 'vitest';
import { fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import App from './App';
import type { CompanyLevel } from './api';
import { closed, prepareAppTests } from './test/appScene';
import { atTime } from './test/learningPageScene';
import { observedCompany } from './test/observedCompany';
import { sessionOf } from './test/testSession';

vi.mock('./chat/ChatWidget', async () => (await import('@/test/appDoubles')).chatWidget());
vi.mock('./comments/desk/CommentsBadge', async () => (await import('@/test/appDoubles')).commentsBadge());
vi.mock('./chat/help/SupportBadge', async () => (await import('@/test/appDoubles')).supportBadge());
vi.mock('./signup/desk/SignupBadge', async () => (await import('@/test/appDoubles')).signupBadge());
vi.mock('./entries/EntriesBadge', async () => (await import('@/test/appDoubles')).entriesBadge());
vi.mock('./signup/SignupWay', async () => (await import('@/test/appDoubles')).signupWay());

prepareAppTests();
beforeEach(() => {
  vi.spyOn(HTMLMediaElement.prototype, 'play').mockResolvedValue(undefined);
  vi.spyOn(HTMLMediaElement.prototype, 'pause').mockImplementation(() => undefined);
});

const branding = (company: string | null) => ({
  tenantKey: company ? 'acme' : 'platform', tenantName: company ? 'Acme' : 'SIPAT Online',
  primaryColor: '#123456', secondaryColor: '#FFFFFF', logoReference: null,
});

/** The operation inside the company, at one of its pages. */
function enterCompany(path: string) {
  window.history.pushState({}, '', `${path}?companyId=company-1`);
  const company = observedCompany({
    '/api/tenant/branding': branding,
    '/api/platform/identity/session': () => sessionOf('Operation', { displayName: 'Owner' }),
  });
  vi.stubGlobal('fetch', company.server);
  render(<App />);
  return { user: userEvent.setup(), asked: company.asked };
}

const onStage = (lessonId: string) => waitFor(() => {
  const video = document.querySelector('video')!;
  expect(video).toHaveAttribute('src', `https://media.example.test/${lessonId}.mp4`);
  return video;
});

/** Straight to the last second of the video, and to its end. */
function skipToTheEnd(video: HTMLVideoElement) {
  atTime(video, 99);
  fireEvent.playing(video);
  atTime(video, 100);
  fireEvent.ended(video);
}

describe('observer mode', () => {
  it('goes from the panel of the company to its trainings, and back', async () => {
    const { user } = enterCompany('/admin/observador');

    const strip = await screen.findByRole('status', { name: 'Modo de administração da empresa' });
    expect(strip).toHaveTextContent('Modo observador · Vendo Acme como colaborador');
    expect(await screen.findByRole('link', { name: 'Ver como colaborador' })).toHaveAttribute('aria-current', 'page');
    expect(await screen.findByRole('link', { name: 'Começar: SIPAT 2026' })).toHaveAttribute('href', '/admin/observador/treinamentos/sipat-2026');

    await user.click(within(strip).getByRole('link', { name: 'Sair do modo observador' }));
    expect(await screen.findByRole('link', { name: 'Voltar à plataforma' })).toBeVisible();
    expect(strip).toHaveTextContent('Modo operador · Administrando Acme');
  });

  it('takes the operation through a whole day as a collaborator, and sends nothing of what is done in it', async () => {
    const { user, asked } = enterCompany('/admin/observador/tracks/riscos-no-trabalho');

    const first = await onStage('lesson-1');
    await user.click(screen.getByRole('button', { name: 'Curtir este vídeo' }));
    expect(await screen.findByRole('button', { name: /Você curtiu este vídeo/ })).toHaveTextContent('4');
    // what the people say is only read
    expect(await screen.findByText('Mudou o meu jeito de olhar o canteiro.')).toBeVisible();
    expect(screen.getByText('Aqui você só lê os comentários.')).toBeVisible();
    expect(screen.queryByRole('textbox', { name: 'Escreva um comentário' })).not.toBeInTheDocument();

    // the day goes on as it does for who takes the training: the next video, and the game that comes after it
    skipToTheEnd(first);
    await user.click(await screen.findByRole('button', { name: 'Assistir agora: Avisar a tempo' }));
    skipToTheEnd(await onStage('lesson-2'));
    const game = await screen.findByRole('dialog', { name: 'Certo ou errado' });
    await user.click(within(game).getByRole('button', { name: 'Pular' }));

    expect(await screen.findByRole('button', { name: 'Jogo: Certo ou errado · Pulado' })).toBeVisible();
    expect(screen.getByText('2 de 2 vídeos · 100%')).toBeVisible();
    expect(asked.filter(({ method }) => method !== 'GET')).toEqual([]);
    expect(asked.filter(({ path }) => path.startsWith('/api/learning'))).toEqual([]);
  });

  it.each<CompanyLevel>(['Administrator', 'Coordinator', 'Collaborator'])('is not for a %s of the company', async level => {
    window.history.pushState({}, '', '/admin/observador');
    const { asked, server } = observedCompany({
      '/api/tenant/branding': () => branding('company-1'),
      '/api/identity/session': () => sessionOf(level),
    });
    vi.stubGlobal('fetch', server);
    render(<App />);

    expect(await screen.findByRole('heading', { name: closed(level) })).toBeVisible();
    expect(screen.queryByRole('link', { name: 'Ver como colaborador' })).not.toBeInTheDocument();
    expect(asked.filter(({ path }) => path.startsWith('/api/admin/observation'))).toEqual([]);
  });
});
