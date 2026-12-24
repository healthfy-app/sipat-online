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
import LoadingState from '../LoadingState';
import CourseCatalog from './CourseCatalog';
import CourseEditor from '../courseEditor/CourseEditor';
import { cameUndelivered, deliverOnLeaving } from '../trainings/deliverOnLeaving';
import { onVideoUploaded } from '../videoUploads/uploadQueue';
import { getErrorMessage } from '@/lib/errorMessage';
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
        listSipatWeeks().catch(() => [] as SipatWeek[]),
      ]);
      setWeeks(weekList);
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

  // Each video the background upload finishes: reload the courses and the library quietly (no loading state,
  // the editor stays open). Many finishing close together cause one reload.
  useEffect(() => {
    let timer: number | undefined;
    const stop = onVideoUploaded(() => {
      window.clearTimeout(timer);
      timer = window.setTimeout(() => {
        Promise.all([listPlatformCourses(), listPlatformLibraryVideos()]).then(([courseList, libraryList]) => {
          setCourses(courseList);
          setLibrary(libraryList);
        }, () => undefined);
      }, 1500);
    });
    return () => { stop(); window.clearTimeout(timer); };
  }, []);

  // While a video is being converted, reload the library quietly until it is ready (or failed); a hidden tab waits.
  const hasProcessing = library.some((item) => item.video.status === 'Processing');
  useEffect(() => {
    if (!hasProcessing) return;
    const timer = window.setInterval(() => {
      if (!document.hidden) listPlatformLibraryVideos().then(setLibrary, () => undefined);
    }, 15_000);
    return () => window.clearInterval(timer);
  }, [hasProcessing]);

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
      if (changed.current && left?.sipatStatus === 'Published') inCompany(left.tenantId, () => launchSipat(left.sipatEventId)).catch(() => undefined);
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
