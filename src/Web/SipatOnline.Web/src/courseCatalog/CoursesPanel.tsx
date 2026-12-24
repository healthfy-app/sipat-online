import { useMemo } from 'react';
import type { CourseOwner } from './catalogFilters';
import type { CourseCategory, PlatformCourse } from '@/api';
import { Button } from '@/components/ui/button';
import { EmptyState } from '@/components/ui/page';
import { cascade } from '@/ui/motion';
import CourseCard from './CourseCard';
import { trainingGrid } from '@/trainings/trainingGrid';

/** What the list does with a training. The ones about where it stands (publish, end, bring back, the link) are of a company's training. */
export interface CourseActions {
  onEdit: (course: PlatformCourse) => void;
  onDuplicate: (course: PlatformCourse) => void;
  onDelete: (course: PlatformCourse) => void;
  onPublish: (course: PlatformCourse, owner: CourseOwner) => void;
  onEnd: (course: PlatformCourse, owner: CourseOwner) => void;
  onReactivate: (course: PlatformCourse, owner: CourseOwner) => void;
  onShare: (course: PlatformCourse, owner: CourseOwner) => void;
}

/**
 * The trainings as cards, the same card a company sees: the operation's templates and every company's trainings. The
 * list arrives already filtered by the toolbar above the tabs.
 */
export default function CoursesPanel({
  courses,
  owners,
  categories,
  onClearFilters,
  busy,
  actions,
}: {
  courses: PlatformCourse[];
  owners?: Map<string, CourseOwner>;
  categories: CourseCategory[];
  onClearFilters: () => void;
  busy: boolean;
  actions: CourseActions;
}) {
  const categoryNames = useMemo(() => new Map(categories.map((item) => [item.id, item.name])), [categories]);

  return (
    <section aria-label="Treinamentos cadastrados" className="grid min-w-0 grid-cols-[minmax(0,1fr)] gap-4">
      {courses.length === 0 ? (
        <EmptyState
          action={<Button onClick={onClearFilters} variant="outline">Ver todos os treinamentos</Button>}
          title="Nenhum treinamento corresponde aos filtros."
        />
      ) : (
        <ul className={`${trainingGrid} ${cascade}`}>
          {courses.map((course) => <li key={course.id}>
            <CourseCard actions={actions} busy={busy} category={course.categoryId ? categoryNames.get(course.categoryId) : null} course={course} owner={owners?.get(course.id)} />
          </li>)}
        </ul>
      )}
    </section>
  );
}
