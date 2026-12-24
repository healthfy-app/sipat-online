import { Plus } from 'lucide-react';
import { useMemo, useState } from 'react';
import { Navigate, useNavigate } from 'react-router-dom';
import type { GameModule, GamificationGameType, PlatformCourse } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Hero, HeroCopy, heroActionPrimary, heroEyebrow, HeroLead, heroTitle, HeroToolbar } from '@/components/ui/hero';
import { Button } from '@/components/ui/button';
import { Dialog } from '@/components/ui/dialog';
import { Page } from '@/components/ui/page';
import { TabCount, Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { pluralize } from '@/courseEditor/courseFormat';
import LoadingState from '@/LoadingState';
import CatalogToolbar, { type CatalogTab } from './CatalogToolbar';
import { filterCourses, filterModules, hasCourseFilters, type CourseOwner } from './catalogFilters';
import CourseStartOptions from './CourseStartOptions';
import CoursesPanel from './CoursesPanel';
import CreateCourseDialog from './CreateCourseDialog';
import ManageCategoriesDialog from './ManageCategoriesDialog';
import { useCourseCategories } from './useCourseCategories';
import GameModuleForm from './GameModuleForm';
import GamesTab from './GamesTab';
import PlanSubjectsPanel from './PlanSubjectsPanel';
import { useCatalogView } from './useCatalogView';
import { useCourseActions } from './useCourseActions';
import { useGameActions } from './useGameActions';
import { useGameSubjects } from './useGameSubjects';

type CatalogDialog =
  | { kind: 'create' }
  | { kind: 'categories' }
  | { kind: 'game'; module: GameModule | null; type?: GamificationGameType }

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
  const [dialogBusy, setDialogBusy] = useState(false);
  const [isDeleting, setIsDeleting] = useState(false);
  const { subjects, gameSubjects, subjectNames, loadSubjects } = useGameSubjects();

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
  const tabs: { id: CatalogTab; label: string; count: number }[] = [
    { id: 'courses', label: 'Treinamentos', count: courses.length },
    { id: 'modules', label: 'Jogos e perguntas', count: modules.length },
    { id: 'plans', label: 'Planos', count: 4 },
  ];
  const { removeGame, createVersion, markRanking, gameMetrics } = useGameActions({ tab, gameSubjects, setBusy: setIsDeleting, onError, onModulesChanged });
  const courseActions = useCourseActions({ owners, setBusy: setIsDeleting, onOpen, onDuplicate, onError, onProgramsChanged });

  const primaryAction = {
    courses: <Button className={heroActionPrimary} onClick={() => setDialog({ kind: 'create' })}><Plus /> Criar treinamento</Button>,
    plans: undefined,
    videos: undefined,
    modules: <Button className={heroActionPrimary} onClick={() => setDialog({ kind: 'game', module: null, type: gameType?.value })}><Plus /> Novo jogo</Button>,
  }[tab];

  // the old Vídeos tab (links, the remembered view) now opens the video library
  if (requestedTab === 'videos') return <Navigate replace to="/platform/videos" />;

  const body = isLoading ? (
    <LoadingState>Carregando catálogo...</LoadingState>
  ) : null;

  return (
    <Page>
      <Hero>
        <HeroCopy>
          <p className={heroEyebrow}>Plataforma</p>
          <div className="flex flex-wrap items-center gap-3">
            <h1 className={heroTitle}>Conteúdos</h1>
            {import.meta.env.DEV && <Badge variant="outline">Apresentação demo</Badge>}
          </div>
          <HeroLead>{`${pluralize(courses.length, 'treinamento', 'treinamentos')}, entre templates e os das empresas`}</HeroLead>
        </HeroCopy>
        {primaryAction && <HeroToolbar>{primaryAction}</HeroToolbar>}
      </Hero>

      {error && (
        <div className="flex flex-wrap items-center gap-3">
          <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>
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
            onVersion={(module, level) => void createVersion(module, level)} showGameTypes={showGameTypes} shownModules={shownModules} subjectNames={subjectNames} typeModules={typeModules} />}
        </TabsContent>
      </Tabs>

      {dialog?.kind === 'create' && (
        <CreateCourseDialog categories={categories} onClose={() => setDialog(null)} onCreateCategory={createCategory} onCreated={async (course) => {
          setDialog(null);
          await onCreated(course);
        }} />
      )}

      {dialog?.kind === 'categories' && (
        <ManageCategoriesDialog categories={categories} onChanged={async () => { await reloadCategories(); await onProgramsChanged('As categorias foram atualizadas.'); }} onClose={() => setDialog(null)} />
      )}

      {dialog?.kind === 'game' && (
        <Dialog busy={dialogBusy} onClose={() => setDialog(null)} size="lg" title={dialog.module ? 'Editar jogo' : 'Novo jogo'}>
          <GameModuleForm
            initialType={dialog.type}
            module={dialog.module}
            onBusyChange={setDialogBusy}
            onCancel={() => setDialog(null)}
            onSaved={async (message) => {
              setDialog(null);
              await Promise.all([onModulesChanged(message), loadSubjects()]);
            }}
            subjectIds={dialog.module ? gameSubjects.get(dialog.module.id) ?? [] : []}
            subjects={subjects}
          />
        </Dialog>
      )}
    </Page>
  );
}
