import { useCallback, useEffect, useEffectEvent, useMemo, useRef, useState } from 'react';
import type { CourseOwner } from './catalogFilters';
import { useLocation, useNavigate, useParams } from 'react-router-dom';
import {
  duplicatePlatformCourse,
  inCompany,
  launchSipat,
  listGameModules,
  listPlatformCourses,
  listPlatformLibraryVideos,
  listSipatWeeks,
  type GameModule,
  type PlatformCourse,
  type PlatformLibraryVideo,
  type SipatWeek,
} from '../api';
import LoadingState from '@/components/LoadingState';
import CourseCatalog from './CourseCatalog';
import CourseEditor from '../courseEditor/CourseEditor';
import { cameUndelivered, deliverOnLeaving, notDelivered } from '../trainings/deliverOnLeaving';
import { useWhenUploaded } from '../videoUploads/useWhenUploaded';
import { getErrorMessage } from '@/lib/errorMessage';
import { useWhileSeen } from '@/lib/useWhileSeen';
import { DeadEnd, PageContent, SuccessMessage } from '@/components/ui/page';

/**
 * Página de conteúdo da plataforma: mostra o catálogo (treinamentos, vídeos e jogos)
 * ou, quando a rota traz um treinamento, o editor desse treinamento.
 */
export default function PlatformCoursesPage() {
  const navigate = useNavigate();
  const location = useLocation();
  const { courseId } = useParams();
  const [courses, setCourses] = useState<PlatformCourse[]>([]);
  const [library, setLibrary] = useState<PlatformLibraryVideo[]>([]);
  const [modules, setModules] = useState<GameModule[]>([]);
  // the SIPATs' weeks: trainings opened from a company's planner, edited here but never listed in Conteúdo
  const [weeks, setWeeks] = useState<SipatWeek[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [isDuplicating, setIsDuplicating] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');

  const openCourse = useCallback(
    (id: string | null) => navigate(id ? `/platform/courses/${id}/edit` : '/platform/courses'),
    [navigate],
  );

  const refresh = useCallback(async (propagateError = false) => {
    setError('');
    setIsLoading(true);
    try {
      const [courseList, libraryList, moduleList, weekList] = await Promise.all([
        listPlatformCourses(),
        listPlatformLibraryVideos(),
        listGameModules(),
        listSipatWeeks().catch(() => null),
      ]);
      // without them a company's training would pass for a template, and its changes would not be handed to anyone
      if (weekList) setWeeks(weekList);
      else setError('Não foi possível ler os treinamentos das empresas: eles podem aparecer como template. Recarregue a página antes de editar um deles.');
      setCourses(courseList);
      setLibrary(libraryList);
      setModules(moduleList);
    } catch (loadError) {
      setError(getErrorMessage(loadError));
      if (propagateError) throw loadError;
    } finally {
      setIsLoading(false);
    }
  }, []);

  useEffect(() => { void refresh(); }, [refresh]);

  // the courses and the library again, quietly: no loading state, and the editor stays open
  useWhenUploaded(() => Promise.all([listPlatformCourses(), listPlatformLibraryVideos()]).then(([courseList, libraryList]) => {
    setCourses(courseList);
    setLibrary(libraryList);
  }, () => undefined));

  // while a video is being converted, the library again until it is ready (or failed)
  const hasProcessing = library.some((item) => item.video.status === 'Processing');
  useWhileSeen(() => listPlatformLibraryVideos().then(setLibrary, () => undefined), hasProcessing ? 15_000 : null);

  async function duplicate(course: PlatformCourse) {
    setError('');
    setNotice('');
    setIsDuplicating(true);
    try {
      const copy = await duplicatePlatformCourse(course.id);
      await refresh();
      openCourse(copy.id);
      setNotice(`O treinamento "${copy.title}" foi criado como rascunho, usando os mesmos vídeos.`);
    } catch (duplicateError) {
      setError(getErrorMessage(duplicateError));
    } finally {
      setIsDuplicating(false);
    }
  }

  const selectedCourse = courseId ? courses.find((course) => course.id === courseId) ?? null : null;
  const week = selectedCourse ? weeks.find((item) => item.courseId === selectedCourse.id) : undefined;
  // Conteúdo lists the companies' trainings beside the models: whose each is, and where it stands
  const owners = useMemo(() => new Map<string, CourseOwner>(weeks.map((item) => [item.courseId,
    { tenantId: item.tenantId, companyName: item.companyName, status: item.sipatStatus ?? 'Draft', sipatEventId: item.sipatEventId, startsAt: item.startsAt, endsAt: item.endsAt, days: item.days }])), [weeks]);
  // back from a week: to that company's planner, which reads the days from the week's títulos
  const backToWeek = week ? () => navigate(`/platform/companies/${week.tenantId}/treinamentos/${week.sipatEventId}`) : undefined;

  // what changed in a company's published training goes to its participants when the editor closes
  const changed = useRef(false);
  const weeksNow = useRef(weeks);
  weeksNow.current = weeks;
  // what the address brought counts when the editor opens
  const broughtUndelivered = useEffectEvent(() => cameUndelivered(location.state));
  useEffect(() => {
    changed.current = broughtUndelivered();
    return () => {
      // left by another way (the browser's own back): what was saved goes to the participants all the same
      const left = weeksNow.current.find((item) => item.courseId === courseId);
      if (changed.current && left?.sipatStatus === 'Published') inCompany(left.tenantId, () => launchSipat(left.sipatEventId)).catch(failure => window.alert(notDelivered(getErrorMessage(failure))));
      changed.current = false;
    };
  }, [courseId]);
  async function leaveEditor(saved: boolean) {
    setError('');
    setNotice('');
    if (week?.sipatStatus === 'Published' && (saved || changed.current)
      && !(await deliverOnLeaving(() => inCompany(week.tenantId, () => launchSipat(week.sipatEventId))))) return;
    changed.current = false;
    if (backToWeek) backToWeek(); else openCourse(null);
  }

  return (
    <PageContent>
      {/* the editor of a training takes the whole screen: the notice floats over it */}
      {notice && <SuccessMessage floating={!!selectedCourse}>{notice}</SuccessMessage>}

      {courseId ? (
        selectedCourse ? (
          <CourseEditor
            course={selectedCourse}
            error={error}
            key={selectedCourse.id}
            library={library}
            // the operation's games and, in a company's training, the ones it made for itself
            modules={modules.filter(module => !module.tenantId || module.tenantId === week?.tenantId)}
            onBack={leaveEditor}
            onChanged={async (message, delivers = true) => { if (delivers) changed.current = true; await refresh(true); setNotice(message); }}
            onDuplicate={() => void duplicate(selectedCourse)}
            onError={setError}
            week={week ? { sipatTitle: week.sipatTitle, companyName: week.companyName } : undefined}
          />
        ) : isLoading ? (
          <LoadingState>Carregando treinamento...</LoadingState>
        ) : (
          <DeadEnd back="Voltar aos treinamentos" message={error ? 'Não foi possível carregar o treinamento.' : 'Treinamento não encontrado.'} onBack={() => openCourse(null)} />
        )
      ) : (
        <CourseCatalog
          busy={isDuplicating}
          courses={courses}
          owners={owners}
          error={error}
          isLoading={isLoading}
          modules={modules}
          onCreated={async (course) => {
            setError('');
            setCourses((current) => [course, ...current.filter((item) => item.id !== course.id)]);
            // a new template opens on its days, as a company's new training does
            navigate(`/platform/courses/${course.id}`);
          }}
          onDuplicate={(course) => void duplicate(course)}
          onError={setError}
          onModulesChanged={async (message) => { await refresh(); setNotice(message); }}
          onProgramsChanged={async (message) => { await refresh(); setNotice(message); }}
          onOpen={(course) => { setError(''); setNotice(''); openCourse(course.id); }}
          onRetry={() => void refresh()}
        />
      )}
    </PageContent>
  );
}
