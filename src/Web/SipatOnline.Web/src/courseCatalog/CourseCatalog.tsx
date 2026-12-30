import { useState } from 'react';
import { Navigate, useNavigate } from 'react-router-dom';
import type { GameModule, PlatformCourse } from '@/api';
import { Button } from '@/components/ui/button';
import { Page } from '@/components/ui/page';
import { TabCount, Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import LoadingState from '@/components/LoadingState';
import { ErrorNote } from '@/components/ui/note';
import CatalogToolbar, { type CatalogTab } from './CatalogToolbar';
import CatalogDialogs from './CatalogDialogs';
import type { CatalogDialog } from './catalogDialog';
import type { CourseOwner } from './catalogFilters';
import CatalogHero from './CatalogHero';
import CourseStartOptions from './CourseStartOptions';
import CoursesPanel from './CoursesPanel';
import { useCourseCategories } from './useCourseCategories';
import GamesTab from './games/GamesTab';
import PlanSubjectsPanel from './plans/PlanSubjectsPanel';
import { useCatalogLists } from './useCatalogLists';
import { useCatalogView } from './useCatalogView';
import { useCourseActions } from './useCourseActions';
import { useGameActions } from './games/useGameActions';
import { useGameSubjects } from './games/useGameSubjects';

/** The tabs of the library, in the green of the participant's screen. */
const libraryTab = 'font-bold text-ink-soft hover:text-forest data-[state=active]:font-extrabold data-[state=active]:text-forest after:h-[3px] after:rounded-t-[3px] after:bg-forest';

export default function CourseCatalog({
  courses,
  owners,
  modules,
  isLoading,
  error,
  busy,
  onRetry,
  onOpen,
  onDuplicate,
  onCreated,
  onModulesChanged,
  onProgramsChanged,
  onError,
}: {
  courses: PlatformCourse[];
  /** The trainings that belong to a company, by training: whose, and where each stands. */
  owners: Map<string, CourseOwner>;
  modules: GameModule[];
  isLoading: boolean;
  error: string;
  busy: boolean;
  onRetry: () => void;
  onOpen: (course: PlatformCourse) => void;
  onDuplicate: (course: PlatformCourse) => void;
  onCreated: (course: PlatformCourse) => Promise<void>;
  onModulesChanged: (message: string) => Promise<void>;
  onProgramsChanged: (message: string) => Promise<void>;
  onError: (message: string) => void;
}) {
  const navigate = useNavigate();
  const { requestedTab, tab, filters, subjectFilter, gameType, patchParams, setTab, changeFilters, clearFilters, showEverything } = useCatalogView();
  const { categories, create: createCategory, reload: reloadCategories } = useCourseCategories();
  const [dialog, setDialog] = useState<CatalogDialog | null>(null);
  const [isDeleting, setIsDeleting] = useState(false);
  const { subjects, gameSubjects, subjectNames, loadSubjects } = useGameSubjects();

  const { shownCourses, companies, typeModules, shownModules, showGameTypes, hasUncategorized, isFiltered, countText, isEmptyCatalog, showTabs } =
    useCatalogLists({ courses, owners, modules, categories, gameSubjects, view: { tab, filters, subjectFilter, gameType }, isLoading, error });
  const tabs: { id: CatalogTab; label: string; count: number }[] = [
    { id: 'courses', label: 'Treinamentos', count: courses.length },
    { id: 'modules', label: 'Jogos e perguntas', count: modules.length },
    { id: 'plans', label: 'Planos', count: 4 },
  ];
  const { removeGame, createVersion, markRanking, gameMetrics } = useGameActions({ tab, gameSubjects, setBusy: setIsDeleting, onError, onModulesChanged });
  const courseActions = useCourseActions({ owners, setBusy: setIsDeleting, onOpen, onDuplicate, onError, onProgramsChanged });

  // the old Vídeos tab (links, the remembered view) now opens the video library
  if (requestedTab === 'videos') return <Navigate replace to="/platform/videos" />;

  const body = isLoading ? (
    <LoadingState>Carregando catálogo...</LoadingState>
  ) : null;

  return (
    <Page>
      <CatalogHero gameType={gameType?.value} onCreate={setDialog} tab={tab} trainings={courses.length} />

      {error && (
        <div className="flex flex-wrap items-center gap-3">
          <ErrorNote>{error}</ErrorNote>
          <Button disabled={isLoading} onClick={onRetry} variant="outline">Tentar novamente</Button>
        </div>
      )}

      <Tabs onValueChange={(value) => setTab(value as CatalogTab)} value={tab}>
        {showTabs && (
          <TabsList aria-label="Seções do catálogo">
            {tabs.map((item) => (
              <TabsTrigger className={libraryTab} key={item.id} value={item.id}>
                {item.label} <TabCount>{item.count}</TabCount>
              </TabsTrigger>
            ))}
          </TabsList>
        )}

        {showTabs && tab !== 'plans' && (
          <CatalogToolbar
            categories={categories}
            companies={companies}
            countText={countText}
            filters={filters}
            hasUncategorized={hasUncategorized}
            isFiltered={isFiltered}
            onChange={changeFilters}
            onClear={clearFilters}
            onManageCategories={() => setDialog({ kind: 'categories' })}
            onSubject={(value) => patchParams({ assunto: value })}
            subject={subjectFilter}
            subjects={subjects}
            tab={tab}
          />
        )}

        <TabsContent value="courses">
          {body ?? (isEmptyCatalog
            ? <CourseStartOptions onCreate={() => setDialog({ kind: 'create' })} onReuse={() => navigate('/platform/videos')} />
            : courses.length > 0 && <CoursesPanel actions={courseActions} busy={busy || isDeleting} categories={categories} courses={shownCourses} owners={owners} onClearFilters={showEverything} />)}
        </TabsContent>
        <TabsContent value="plans">
          {body ?? <PlanSubjectsPanel />}
        </TabsContent>
        <TabsContent value="modules">
          {body ?? <GamesTab busy={isDeleting} gameType={gameType} metrics={gameMetrics} modules={modules} onBackToTypes={() => patchParams({ tipo: null, q: null, assunto: null })}
            onClearFilters={clearFilters} onCreate={() => setDialog({ kind: 'game', module: null, type: gameType?.value })} onDelete={(module) => void removeGame(module)}
            onEdit={(module) => setDialog({ kind: 'game', module })} onMarkRanking={(games, counts) => void markRanking(games, counts)} onPickType={(type) => patchParams({ tipo: type })}
            onRemake={(start) => setDialog({ kind: 'game', module: null, start })}
            onVersion={(module, level) => void createVersion(module, level)} showGameTypes={showGameTypes} shownModules={shownModules} subjectNames={subjectNames} typeModules={typeModules} />}
        </TabsContent>
      </Tabs>

      <CatalogDialogs categories={categories} dialog={dialog} gameSubjects={gameSubjects} onClose={() => setDialog(null)} onCreateCategory={createCategory} onCreated={onCreated} subjects={subjects}
        onCategoriesChanged={async () => { await reloadCategories(); await onProgramsChanged('As categorias foram atualizadas.'); }}
        onGameSaved={async (message) => { await Promise.all([onModulesChanged(message), loadSubjects()]); }} />
    </Page>
  );
}
