import { describe, expect, it, vi } from 'vitest';
import { screen } from '@testing-library/react';
import { lesson, playableCourse, prepareLearningPageTests } from '@/test/learningPageScene';

vi.mock('@/api', async () => (await import('@/test/learningApiDouble')).learningApi());

prepareLearningPageTests();

describe('learning experience', () => {
  it('groups the lesson list by course section only when there is more than one', async () => {
    const second = { ...lesson, id: 'lesson-2', position: 2, title: 'Postura' };
    await playableCourse([
      { ...lesson, sectionTitle: 'Introdução' },
      { ...second, sectionTitle: 'Prática' },
    ]);
    expect(await screen.findByText('Introdução')).toBeVisible();
    expect(screen.getByText('Prática')).toBeVisible();
  });

  it('hides the section heading for a course with a single section', async () => {
    await playableCourse([{ ...lesson, sectionTitle: 'Aula 1' }]);
    await screen.findByText('Vídeos do dia');
    expect(screen.queryByText('Aula 1')).not.toBeInTheDocument();
  });

  it('says once, under the video, that a watched video is done', async () => {
    const completedLesson = { ...lesson, isCompleted: true, watchedPercentage: 100 };
    const { container } = await playableCourse([completedLesson]);

    expect(container.querySelector('[data-day-controls] [data-day-status]')).toHaveTextContent('Concluído');
    expect(container.querySelectorAll('[data-day-status]')).toHaveLength(1);
  });

  it('shows what the video is about on the stage, without a window or empty tabs', async () => {
    await playableCourse();

    expect(screen.getByRole('region', { name: 'Sobre o vídeo' })).toHaveTextContent(lesson.description);
    expect(screen.queryByRole('button', { name: 'Ver detalhes do vídeo' })).not.toBeInTheDocument();
    expect(screen.queryByRole('tab', { name: 'Minhas anotações' })).not.toBeInTheDocument();
    expect(screen.queryByText('Quiz final')).not.toBeInTheDocument();
  });

  it('keeps the way forward under the video and the videos of the day on the side', async () => {
    const { container } = await playableCourse();

    expect(container.querySelector('[data-day-stage] [data-day-player] + [data-day-controls]')).toBeInTheDocument();
    expect(container.querySelector('[data-day-rail] [data-day-playlist]')).toBeInTheDocument();
    expect(screen.getByRole('complementary', { name: 'Conteúdo do dia' })).toBeVisible();
  });
});
