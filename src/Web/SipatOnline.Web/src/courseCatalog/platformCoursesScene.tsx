import { afterEach, beforeEach, vi } from 'vitest';
import { cleanup, render as renderView } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import type { ReactElement } from 'react';
import * as api from '../api';

export function render(element: ReactElement, path = '/platform/courses') {
  return renderView(<MemoryRouter initialEntries={[path]}><Routes>
    <Route path="/platform/videos" element={<p>Biblioteca de vídeos aberta</p>} />
    <Route path="/platform/courses" element={element} />
    <Route path="/platform/courses/:courseId" element={<p>Tela de dias aberta</p>} />
    <Route path="/platform/courses/:courseId/edit" element={element} />
  </Routes></MemoryRouter>);
}

export function makeVideo(id: string, title: string): api.PlatformCourseVideo {
  return {
    id,
    title,
    contentType: 'video/mp4',
    sizeBytes: 1024,
    durationMilliseconds: 90000,
    createdAt: '2026-11-10T12:00:00Z',
    fileUrl: `/videos/${id}`,
    checkpoints: [],
    status: 'Ready',
    processingError: null,
    hasSd480: true,
  };
}

export const opening = makeVideo('v-1', 'Abertura');
export const closing = makeVideo('v-2', 'Encerramento');
export const memoryModule: api.GameModule = {
  id: 'g-1',
  title: 'Memória: equipamentos e funções',
  gameType: 'Memory',
  questions: [],
  createdAt: '2026-11-02T12:00:00Z',
  usageCount: 0,
};

export const ergonomics: api.PlatformCourse = {
  id: 'c-1',
  title: 'Ergonomia',
  description: 'Postura',
  createdAt: '2026-11-02T12:00:00Z',
  status: 'Published',
  gamificationEnabled: true,
  gameType: 'Quiz',
  videos: [opening, closing],
  modules: [],
  coverUrl: null,
};

export const fire: api.PlatformCourse = {
  id: 'c-2',
  title: 'Combate a incêndio',
  description: null,
  createdAt: '2026-11-03T12:00:00Z',
  status: 'Draft',
  gamificationEnabled: false,
  gameType: 'Quiz',
  videos: [],
  modules: [],
  coverUrl: null,
};

/** The catalog the server answers with, before each test. */
export function preparePlatformCoursesTests() {
  beforeEach(() => {
    sessionStorage.clear();
    vi.mocked(api.createPlatformCourse).mockReset();
    vi.mocked(api.setPlatformCourseCover).mockReset();
    Object.defineProperty(URL, 'createObjectURL', { configurable: true, value: vi.fn(() => 'blob:course-cover') });
    Object.defineProperty(URL, 'revokeObjectURL', { configurable: true, value: vi.fn() });
    vi.mocked(api.listGameModules).mockReset().mockResolvedValue([]);
    vi.mocked(api.listCourseCategories).mockReset().mockResolvedValue([
      { id: 'cat-food', name: 'Alimentação', courseCount: 0 },
      { id: 'cat-safe', name: 'Segurança no trabalho', courseCount: 0 },
    ]);
    vi.mocked(api.createCourseCategory).mockReset();
    vi.mocked(api.setCourseCategory).mockReset().mockResolvedValue(undefined);
    vi.mocked(api.renameCourseCategory).mockReset().mockResolvedValue(undefined);
    vi.mocked(api.deleteCourseCategory).mockReset().mockResolvedValue(undefined);
    vi.mocked(api.deletePlatformCourse).mockReset();
    vi.mocked(api.deletePlatformVideo).mockReset();
    vi.mocked(api.listPlatformCourses).mockReset().mockResolvedValue([ergonomics, fire]);
    vi.mocked(api.listPlatformLibraryVideos).mockReset().mockResolvedValue([
      { video: opening, courseCount: 1 },
      { video: closing, courseCount: 1 },
    ]);
    vi.mocked(api.uploadPlatformVideo).mockReset();
    vi.mocked(api.createExternalPlatformVideo).mockReset();
    vi.mocked(api.duplicatePlatformCourse).mockReset();
    vi.mocked(api.setPlatformCourseStructure).mockReset();
    vi.mocked(api.setPlatformCourseModules).mockReset();
    vi.mocked(api.updatePlatformCourse).mockReset();
  });

  afterEach(() => {
    cleanup();
  });
}
