import { useMemo } from 'react';
import type { CourseCategory, PlanSubjects } from '@/api';
import { plain } from '@/lib/search';

type Course = PlanSubjects['courses'][number];

export function usePlanGroups(data: PlanSubjects | null, query: string, categories: CourseCategory[]) {
  /** The treinamentos that match the search, grouped by category (the ones without a category last). */
  return useMemo(() => {
    const term = plain(query.trim());
    const courses = (data?.courses ?? []).filter(course => !term || plain(course.title).includes(term));
    const byName = new Map<string, Course[]>();
    for (const course of courses) {
      const name = (course.categoryId && categories.find(item => item.id === course.categoryId)?.name) || '';
      byName.set(name, [...(byName.get(name) ?? []), course]);
    }
    return [...byName.entries()]
      .sort(([a], [b]) => (a === '' ? 1 : b === '' ? -1 : a.localeCompare(b, 'pt-BR')))
      .map(([name, items]) => ({ name: name || (byName.size > 1 ? 'Sem categoria' : ''), items }));
  }, [data, query, categories]);
}
