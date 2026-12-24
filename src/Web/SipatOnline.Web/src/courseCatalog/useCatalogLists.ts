import { useMemo } from 'react';
import type { CourseCategory, GameModule, PlatformCourse } from '@/api';
import { pluralize } from '@/courseEditor/courseFormat';
import { filterCourses, filterModules, hasCourseFilters, type CourseOwner } from './catalogFilters';
import type { useCatalogView } from './useCatalogView';

/** What each tab of the library shows of what there is, by what was searched and filtered, and how many that is. */
export function useCatalogLists({ courses, owners, modules, categories, gameSubjects, view, isLoading, error }: {
  courses: PlatformCourse[]; owners: Map<string, CourseOwner>; modules: GameModule[]; categories: CourseCategory[];
  gameSubjects: Parameters<typeof filterModules>[3];
  view: Pick<ReturnType<typeof useCatalogView>, 'tab' | 'filters' | 'subjectFilter' | 'gameType'>;
  isLoading: boolean; error: string;
}) {
  const { tab, filters, subjectFilter, gameType } = view;
  const { query, status, category, owner } = filters;
  const shownCourses = useMemo(() => filterCourses(courses, categories, { query, status, category, owner }, owners), [courses, categories, owners, query, status, category, owner]);
  // the companies that have trainings, by name, for the filter
  const companies = useMemo(() => [...new Map([...owners.values()].map((owner) => [owner.tenantId, owner.companyName])).entries()]
    .map(([id, name]) => ({ id, name })).sort((a, b) => a.name.localeCompare(b.name, 'pt-BR')), [owners]);
  const typeModules = useMemo(() => (gameType ? modules.filter((module) => module.gameType === gameType.value) : modules), [modules, gameType]);
  const shownModules = useMemo(() => filterModules(typeModules, filters.query, subjectFilter, gameSubjects), [typeModules, filters.query, subjectFilter, gameSubjects]);
  // with nothing searched and no kind chosen, the tab shows the kinds instead of every game
  const showGameTypes = !gameType && filters.query.trim() === '' && subjectFilter === '' && modules.length > 0;
  const knownCategories = new Set(categories.map((item) => item.id));
  const hasUncategorized = courses.some((course) => !course.categoryId || !knownCategories.has(course.categoryId));
  const isFiltered = tab === 'courses' ? hasCourseFilters(filters) : filters.query.trim() !== '' || (tab === 'modules' && subjectFilter !== '');
  const countText = {
    courses: isFiltered ? `${shownCourses.length} de ${courses.length}` : pluralize(courses.length, 'treinamento', 'treinamentos'),
    videos: '',
    modules: isFiltered ? `${shownModules.length} de ${typeModules.length}` : pluralize(typeModules.length, 'jogo', 'jogos'),
    plans: '',
  }[tab];
  const isEmptyCatalog = !isLoading && !error && courses.length === 0;
  const showTabs = !isEmptyCatalog || tab !== 'courses';

  return { shownCourses, companies, typeModules, shownModules, showGameTypes, hasUncategorized, isFiltered, countText, isEmptyCatalog, showTabs };
}
