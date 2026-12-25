import { useState } from 'react';
import type { CompanyPlan } from '@/api';
import { ErrorNote } from '@/components/ui/note';
import { planOf } from '@/plans/offers';
import PlanCategoryGroup from './PlanCategoryGroup';
import PlanColumnHeads from './PlanColumnHeads';
import PlanToolbar from './PlanToolbar';
import { useCourseCategories } from '@/courseCatalog/useCourseCategories';
import { usePlanGroups } from './usePlanGroups';
import { usePlanSubjects } from './usePlanSubjects';

/**
 * Which treinamentos each plan can use. Every treinamento starts available to every plan; the operator takes one out of a plan
 * here, and the companies of that plan stop seeing it when they build a SIPAT.
 */
export default function PlanSubjectsPanel() {
  const { categories } = useCourseCategories();
  const { data, error, busy, companies, save, giveTo } = usePlanSubjects();
  const [query, setQuery] = useState('');
  /** Categories the operator folded away; a search opens every one so no match stays hidden. */
  const [collapsed, setCollapsed] = useState<Set<string>>(() => new Set());
  const groups = usePlanGroups(data, query, categories);

  if (!data) return error
    ? <ErrorNote>{error}</ErrorNote>
    : <p className="m-0 text-sm text-muted-foreground" role="status">Carregando os planos...</p>;

  const excludedOf = (target: CompanyPlan) => new Set(data.excluded[target] ?? []);
  const toggle = (target: CompanyPlan, courseId: string) => {
    const set = excludedOf(target);
    if (!set.delete(courseId)) set.add(courseId);
    void save(target, [...set]);
  };
  // an treinamento of one company is not part of any plan's list
  const shared = data.courses.filter(course => !course.companyId);
  const offered = (target: CompanyPlan) => shared.filter(course => !excludedOf(target).has(course.id)).length;

  const searching = query.trim() !== '';
  const isOpen = (name: string) => searching || !name || !collapsed.has(name);
  const toggleGroup = (name: string) => setCollapsed(current => {
    const next = new Set(current);
    if (!next.delete(name)) next.add(name);
    return next;
  });
  const named = groups.filter(group => group.name).map(group => group.name);
  const allCollapsed = named.length > 0 && named.every(name => collapsed.has(name));

  return <section aria-label="Treinamentos por plano" className="grid w-full max-w-5xl min-w-0 gap-4">
    <PlanToolbar allCollapsed={allCollapsed} foldable={named.length > 1 && !searching} onFoldAll={() => setCollapsed(allCollapsed ? new Set() : new Set(named))} onQuery={setQuery} query={query} />

    <ErrorNote>{error}</ErrorNote>

    <div className="rounded-2xl border border-border bg-card shadow-card">
      <PlanColumnHeads offered={offered} total={shared.length} />

      {groups.length === 0
        ? <p className="m-0 px-4 py-10 text-center text-sm text-muted-foreground">{query.trim()
          ? <>Nenhum treinamento com “<span data-no-translate>{query.trim()}</span>”.</>
          : 'Ainda não há template publicado com vídeos. Publique um template em Treinamentos e ele aparece aqui, para você escolher quais planos podem usá-lo.'}</p>
        : groups.map(group => <PlanCategoryGroup busy={busy} companies={companies} excluded={data.excluded} group={group} key={group.name || 'todos'} onFold={() => toggleGroup(group.name)}
          onGiveTo={(courseId, companyId) => void giveTo(courseId, companyId)} onToggle={toggle} open={isOpen(group.name)} searching={searching} />)}
    </div>

    <p className="m-0 text-xs text-muted-foreground">
      {`Um treinamento com os vídeos internos de uma empresa fica só para ela, e só no plano ${planOf('videos')}: escolha a empresa no lugar de “Para todas as empresas”.`}
    </p>
  </section>;
}
