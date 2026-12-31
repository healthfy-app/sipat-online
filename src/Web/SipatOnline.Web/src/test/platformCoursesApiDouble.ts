import { vi } from 'vitest';

/** What stands for `../api` in these tests. */
export const platformCoursesApi = async (importOriginal: <T>() => Promise<T>) => {
  const original = await importOriginal<typeof import('@/api')>();
  return {
    ...original,
    createGameModule: vi.fn(),
    createCourseCategory: vi.fn(),
    deleteCourseCategory: vi.fn(),
    listCourseCategories: vi.fn(),
    renameCourseCategory: vi.fn(),
    setCourseCategory: vi.fn(),
    deletePlatformCourse: vi.fn(),
    deletePlatformVideo: vi.fn(),
    createPlatformCourse: vi.fn(),
    deleteGameModule: vi.fn(),
    duplicatePlatformCourse: vi.fn(),
    getLibraryGameMetrics: vi.fn().mockResolvedValue([]),
    listGameModules: vi.fn(),
    listLibraryGamePlayers: vi.fn(),
    listTrainingsWithGame: vi.fn(),
    listPlatformCourses: vi.fn(),
    listPlatformLibraryVideos: vi.fn(),
    listSipatWeeks: vi.fn().mockResolvedValue([]),
    setPlatformCourseCover: vi.fn(),
    setPlatformCourseModules: vi.fn(),
    setPlatformCourseStructure: vi.fn(),
    updatePlatformCourse: vi.fn(),
    uploadPlatformVideo: vi.fn(),
    createExternalPlatformVideo: vi.fn(),
  };
};
