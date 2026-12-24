import { useCallback, useState } from 'react';
import {
  companyEditorLinks, getSipatCatalog, listCourseCategories, listGameModules, listPlatformCourses, listPlatformLibraryVideos, listSubjects, listVideoSubjects,
  type PlatformCourse,
} from '@/api';
import { buildCatalog, type Catalog } from './model';
import { useCatalogRefresh } from './useCatalogRefresh';

export type BuilderContent = Awaited<ReturnType<typeof getSipatCatalog>>;

/** What the days can be made of: the company's catalog, or, for a template, everything the operation has. */
export function useBuilderContent({ template, canEditThemes, courseId, preparing }: {
  template: boolean; canEditThemes: boolean; courseId: string | undefined;
  /** A video sent from a day is being prepared: the catalog is asked again meanwhile. */
  preparing: boolean;
}) {
  const fetchContent = useCallback(async (): Promise<BuilderContent> => {
    if (!template) return getSipatCatalog();
    const [courses, videos, games, categories, subjects, videoSubjects] = await Promise.all([
      listPlatformCourses(), listPlatformLibraryVideos(), listGameModules(), listCourseCategories().catch(() => []), listSubjects().catch(() => []), listVideoSubjects().catch(() => [])]);
    // a template reaches every company: the ready trainings to drag from are the other templates, never a company's own nor
    // this one, and so are the games
    return {
      courses: courses.filter(course => !course.tenantId && course.id !== courseId), videos, games: games.filter(game => !game.tenantId),
      categories, subjects, videoSubjects,
    };
  }, [template, courseId]);
  const [catalog, setCatalog] = useState<Catalog | null>(null);
  // the trainings of Conteúdo; starting from one makes a day of each of its Títulos
  const [trainings, setTrainings] = useState<PlatformCourse[]>([]);

  const applyContent = useCallback((loaded: BuilderContent) => {
    // the catalog's video links are the operation's routes: a company's administrator plays them (with every version)
    // from the company's own, as in its editor; the operation inside a company keeps them, and a template has no company
    const content = template ? loaded : companyEditorLinks(loaded);
    // an <img> cannot send the company header the admin route needs: the operator loads the photo from the platform route
    const courses = canEditThemes
      ? content.courses.map(course => ({ ...course, coverUrl: course.coverUrl?.replace('/api/admin/sipat-catalog/courses/', '/api/platform/catalog/courses/') ?? null }))
      : content.courses;
    setCatalog(buildCatalog(courses, content.videos, content.games, content.categories ?? [], content.subjects ?? [], content.videoSubjects ?? []));
    setTrainings(courses);
  }, [canEditThemes, template]);

  // back from the video editor (opened in another tab), and while a video is prepared: the trainings and videos come again, the days being built stay as they are
  const refreshContent = useCatalogRefresh(fetchContent, applyContent, preparing);

  return { catalog, trainings, fetchContent, applyContent, refreshContent };
}
