import { describe, expect, it, vi } from 'vitest';
import { act, fireEvent, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { recordRange, listComments, sendComment } from '@/test/learningApiDouble';
import { commentPage, progress, playableCourse, longLesson, atTime, prepareLearningPageTests } from '@/test/learningPageScene';

vi.mock('@/api', async () => (await import('@/test/learningApiDouble')).learningApi());

prepareLearningPageTests();

describe('learning experience', () => {
  it('shows no comments where the company has them off', async () => {
    await playableCourse();
    await waitFor(() => expect(listComments).toHaveBeenCalledWith('track-1', 'lesson-1'));
    expect(screen.queryByRole('heading', { name: /Comentários/ })).not.toBeInTheDocument();
  });

  it('publishes a comment under the video and keeps a refused one written, with the reason', async () => {
    listComments.mockResolvedValue(commentPage(true));
    const user = userEvent.setup();
    await playableCourse();
    const field = await screen.findByRole('textbox', { name: 'Escreva um comentário' });

    sendComment.mockRejectedValueOnce(new Error('Os comentários não aceitam links.'));
    await user.type(field, 'veja www.exemplo.com');
    await user.click(screen.getByRole('button', { name: 'Publicar' }));
    expect(await screen.findByText('Os comentários não aceitam links.')).toBeVisible();
    expect(field).toHaveValue('veja www.exemplo.com');

    sendComment.mockResolvedValueOnce({ id: 1, author: 'Maria Souza', picture: null, mine: true, fromOperation: false, fromCompany: false,
      body: 'Muito bom', sentAt: new Date().toISOString(), replyCount: 0, replies: [] });
    await user.clear(field);
    await user.type(field, 'Muito bom');
    await user.click(screen.getByRole('button', { name: 'Publicar' }));
    expect(await screen.findByRole('article')).toHaveTextContent('Muito bom');
    expect(sendComment).toHaveBeenLastCalledWith('track-1', 'lesson-1', 'Muito bom');
    expect(field).toHaveValue('');
  });

  it('does not take who is writing a comment to the next video', async () => {
    listComments.mockResolvedValue(commentPage(true));
    const user = userEvent.setup();
    const { video } = await playableCourse([longLesson[0], { ...longLesson[0], id: 'lesson-2', position: 2, title: 'Postura' }]);
    const field = await screen.findByRole('textbox', { name: 'Escreva um comentário' });
    recordRange.mockResolvedValue({ ...progress(60000, 100), isCompleted: true });
    const finish = () => {
      atTime(video, 0);
      fireEvent.playing(video);
      atTime(video, 60);
      fireEvent.ended(video);
    };

    await user.type(field, 'Estou escrevendo');
    finish();
    await waitFor(() => expect(recordRange).toHaveBeenCalled());
    await screen.findByText('Concluído', { selector: '[data-day-status]' });
    expect(screen.queryByRole('dialog', { name: 'Próximo vídeo' })).not.toBeInTheDocument();

    // with nothing written and the cursor out of the field, the countdown comes; coming back to write stops it
    await user.clear(field);
    act(() => field.blur());
    finish();
    expect(await screen.findByRole('dialog', { name: 'Próximo vídeo' })).toBeVisible();
    await user.click(field);
    await waitFor(() => expect(screen.queryByRole('dialog', { name: 'Próximo vídeo' })).not.toBeInTheDocument());
  });

  it('goes on to the next video after the box of the like is gone, even touched on its way out', async () => {
    const user = userEvent.setup();
    const { video } = await playableCourse([longLesson[0], { ...longLesson[0], id: 'lesson-2', position: 2, title: 'Postura' }]);
    recordRange.mockResolvedValue({ ...progress(60000, 100), isCompleted: true });

    await user.click(await screen.findByRole('button', { name: 'Curtir este vídeo' }));
    const field = await screen.findByRole('textbox', { name: 'Seu feedback sobre o vídeo' });
    await user.keyboard('{Escape}');
    act(() => field.focus());
    await waitFor(() => expect(field).not.toBeInTheDocument());

    atTime(video, 0);
    fireEvent.playing(video);
    atTime(video, 60);
    fireEvent.ended(video);
    expect(await screen.findByRole('dialog', { name: 'Próximo vídeo' })).toBeVisible();
  });
});
