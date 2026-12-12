import { saveFile } from '@/lib/saveFile';
import { ArrowLeft, Ban, CalendarDays, Clock, Copy, Eye, FileDown, Film, Gamepad2, LockOpen, MoreHorizontal, ImagePlus, Link2, Pencil, Rocket, Save, Undo2, X } from 'lucide-react';
import { lazy, Suspense, useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { Link, useNavigate, useParams, useSearchParams } from 'react-router-dom';
import {
  acceptCompanyVideoTerms, cancelSipatEvent, companyEditorLinks, copySipatPlan, getCompanyRegistry, setTrainingCover, createSipatEvent, getCompanyCapabilities, getSipatCatalog, getSipatPlan, getTemplateDays, getTrainingSchedule, listCompanyVideos, listCourseCategories, listGameModules, listPlatformCourses, listPlatformLibraryVideos, listReadyTrainings, listSubjects, listVideoSubjects, saveTemplateDays, launchSipat, listSipatEvents, listSipatPlans, openSipatWeek, saveSipatPlan, updatePlatformCourse, updateSipatEvent,
  type AudienceTarget, type CompanyCapabilities, type CompanyRegistry, type PlatformCourse, type ReadyTraining, type SipatEvent, type SipatPlanSummary,
} from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button, buttonVariants } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuSeparator, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import { Input } from '@/components/ui/input';
import { EmptyState, Page } from '@/components/ui/page';
import { extrasSuffix, getErrorMessage, pluralize } from '@/courseEditor/courseFormat';
import { cn } from '@/lib/utils';
import LoadingState from '@/LoadingState';
import { CountUp } from '@/components/ui/count-up';
import '@/OpsIdentity.css';
import { partWord } from '@/trainings/partWord';
import { courseLessons as titlesOf } from '@/courseEditor/courseTrack';
import BuilderGrid from './BuilderGrid';
import BuilderSetup from './BuilderSetup';
import { openingLabel, OpeningSwitch } from './Opening';
// the participant's look (its player and styles) comes only when someone opens the preview
const TrainingPreview = lazy(() => import('./preview/TrainingPreview'));
import { planToCsv } from './csv';
import { daysOf, nextMonday } from './readyModel';
import UseReadyDialog from './UseReadyDialog';
import { isLocked } from '@/plans/offers';
import { usePlan } from '@/plans/PlanContext';
import { LockDot, PlanTag } from '@/plans/PlanPieces';
import PlanStrip from '@/plans/PlanStrip';
import TasteBanner from '@/plans/TasteBanner';
import AudiencePicker from '@/trainings/AudiencePicker';
import AudienceRow from '@/trainings/AudienceRow';
import { duplicateTraining, myGroups } from '@/trainings/duplicateTraining';
import { overNote } from '@/trainings/deliverOnLeaving';
import PublishDialog from '@/trainings/PublishDialog';
import TrainingTitle from '@/trainings/TrainingTitle';
import { periodLabel } from '@/trainings/trainingFormat';
import { useUnitScope } from '@/trainings/unitScope';
import { copyTrainingLink } from '@/trainings/trainingLink';
import { checkVideoFile, enqueueUploads, isActive, onVideoUploaded, titleFromFileName, useUploadQueue } from '@/videoUploads/uploadQueue';

/** The tag of an upload sent from a day: the day's key follows it. */
const dayTag = 'day:';
import { phaseGroup, phaseLabel, preparing as inPreparation, sipatPhase } from './sipatPhase';
import {
  addDays, buildCatalog, dayDuration, dayFromTitle, maxDays, dayVideoCounts, formatSpan, fromProgramDay, isValidDate, newDay, toProgramDay, withDayWord,
  type Catalog, type DaySlots,
} from './model';

/** On the phone (up to 760px) the hero buttons are 44px tall: "Mais" and "Salvar" share a row, the main action takes the next one. */
const phoneAction = 'max-[760px]:h-auto max-[760px]:min-h-11 max-[760px]:text-[0.9375rem]';
/**
 * A hero action that stands out from the white ones without being the main one: soft green. The hero paints its
 * buttons white with !important (OpsIdentity.css), so the classes carry the same parent to win over it.
 */
const heroTonal = '[.ops-hero-actions>&]:border-primary/35! [.ops-hero-actions>&]:bg-primary/10! [.ops-hero-actions>&]:text-primary! [.ops-hero-actions>&]:font-bold';
/** An action of the top row that is only its icon on the computer, so the row stays one line on a notebook; the phone has its name. */
const iconAction = 'min-[761px]:max-[1599px]:px-2.5!';
const iconName = 'min-[761px]:max-[1599px]:sr-only';

function download(name: string, text: string) {
  saveFile(new Blob([text], { type: 'text/csv;charset=utf-8' }), name);
}

/**
 * What still blocks saving, per day (by position) and for the name, in short phrases shown on the day itself.
 * `opensByDay`: each day opens to the participants on its own date, so none can be without one.
 */
export function findIssues(name: string, days: DaySlots[], opensByDay = false): { name: string | null; days: Record<number, string[]> } {
  const byDay: Record<number, string[]> = {};
  days.forEach((day, index) => {
    const list: string[] = [];
    if (!day.title.trim()) list.push('Falta o slogan do dia.');
    if (!day.videos.some(Boolean)) list.push('Falta um assunto com vídeos.');
    if (day.date && !isValidDate(day.date)) list.push('A data é inválida.');
    if (opensByDay && !day.date) list.push('Falta a data em que o dia abre.');
    if (list.length > 0) byDay[index] = list;
  });
  return { name: name.trim() ? null : 'Dê um nome ao treinamento.', days: byDay };
}

/**
 * One SIPAT of a company: a week of training. It is built as a draft (start date, days, a theme for each day),
 * can start from another SIPAT, and goes live when published. The company's administrator and the operator use it alike,
 * except on Bronze: there only the operator builds, and the company sees the grid, of its trainings and of the ready ones.
 * A coordinator builds what is only of their units, the same way; the company's that also reaches them opens to be seen.
 */
export default function SipatBuilderPage({ basePath, canEditThemes = false, template = false }: {
  basePath: string; canEditThemes?: boolean;
  /** A template of the operation (the route's `courseId`): the same board, of no company, so without dates, audience, link or publishing. */
  template?: boolean;
}) {
  const navigate = useNavigate();
  const params = useParams();
  const [search, setSearch] = useSearchParams();
  const unitScope = useUnitScope();
  const { ask, capabilities: portalCapabilities } = usePlan();
  // who a new training is for, asked in its first step and saved with it; null until it is said. A unit chosen at the top
  // comes marked; with the whole company there, nothing does, and it has to be chosen
  const [audience, setAudience] = useState<AudienceTarget[] | null>(null);
  const [audienceRegistry, setAudienceRegistry] = useState<CompanyRegistry | null>(null);
  const createTraining = (data: Parameters<typeof createSipatEvent>[0]) => createSipatEvent({ ...data, targets: audience ?? (unitScope.units.length > 0 ? undefined : []) });
  const isNew = !template && params.sipatId === 'nova';
  const templateId = template ? params.courseId ?? '' : '';
  // what the days can be made of: the company's catalog, or, for a template, everything the operation has
  const fetchContent = useCallback(async (): Promise<Awaited<ReturnType<typeof getSipatCatalog>>> => {
    if (!template) return getSipatCatalog();
    const [courses, videos, games, categories, subjects, videoSubjects] = await Promise.all([
      listPlatformCourses(), listPlatformLibraryVideos(), listGameModules(), listCourseCategories().catch(() => []), listSubjects().catch(() => []), listVideoSubjects().catch(() => [])]);
    // the ready trainings to drag from are the other templates: never a company's own, nor this one
    return { courses: courses.filter(course => !course.tenantId && course.id !== params.courseId), videos, games, categories, subjects, videoSubjects };
  }, [template, params.courseId]);
  const [catalog, setCatalog] = useState<Catalog | null>(null);
  const [others, setOthers] = useState<SipatEvent[]>([]);
  const [plans, setPlans] = useState<SipatPlanSummary[]>([]);
  // what the company's plan allows; unknown (null) leaves everything open and the server decides
  const [ownCapabilities, setCapabilities] = useState<CompanyCapabilities | null>(null);
  const capabilities = portalCapabilities ?? ownCapabilities;
  // the company's own side of the board, where what the plan does not have shows with a lock (the operation's has none)
  const company = !template && !canEditThemes;
  // a plan whose trainings are the operation's: the company sees the grid, and changes nothing of it
  const held = company && isLocked(capabilities, 'grid');
  // building it on that plan is a demonstration: the whole board moves, and nothing of it is kept
  const tasting = held && search.get('montar') === '1';
  const fixed = held && !tasting;
  const taste = (on: boolean) => setSearch(current => {
    const next = new URLSearchParams(current);
    if (on) next.set('montar', '1'); else next.delete('montar');
    return next;
  }, { replace: true });
  const [sipat, setSipat] = useState<SipatEvent | null>(null);
  // the address of one that does not exist, or that is of another unit
  const [missing, setMissing] = useState(false);
  // it also reaches others: a coordinator sees it, and nothing here changes it
  const watched = !!sipat && plans.find(plan => plan.sipatEventId === sipat.id)?.own === false;
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');

  const [stage, setStage] = useState<'setup' | 'grid'>(isNew ? 'setup' : 'grid');
  const [name, setName] = useState('');
  const [dayCount, setDayCount] = useState(5);
  const [startDate, setStartDate] = useState('');
  const [days, setDays] = useState<DaySlots[]>([]);
  const [dirty, setDirty] = useState(false);
  // the draft saves itself a few seconds after each change: 'saving' while it goes, 'saved' once it is on the server
  const [autoSave, setAutoSave] = useState<'idle' | 'saving' | 'saved' | 'failed'>('idle');
  // the save on its way, so a second one waits for it (and never creates the training twice)
  const saving = useRef<Promise<string | null> | null>(null);
  // a new name on its way to the server; answers whether it got there
  const naming = useRef<Promise<boolean> | null>(null);
  // what the screen holds right now, read after a save to know whether something changed meanwhile
  const latest = useRef({ name: '', days: [] as DaySlots[], limit: '', opensByDay: false });
  // the training once created, read by a save that waited for another
  const sipatRef = useRef<SipatEvent | null>(null);
  // the last day the training can be taken, when it runs past its last day ('': it ends with its last day)
  const [limit, setLimit] = useState('');
  // the days open to the participants each on its own date, instead of all at once
  const [opensByDay, setOpensByDay] = useState(false);
  const [busy, setBusy] = useState(false);
  // where the save is: a published training is saved and then goes to its participants, one after the other
  const [doing, setDoing] = useState<'saving' | 'updating' | null>(null);
  // saved, and what was saved did not get to the participants: the page does not let go of it before it is said
  const [undelivered, setUndelivered] = useState(false);
  const [copying, setCopying] = useState(false);
  const [confirmingLaunch, setConfirmingLaunch] = useState(false);
  // saying when the ready training on screen starts
  const [using, setUsing] = useState(false);
  // where the user tried to go while the SIPAT had unsaved changes
  const [leavingTo, setLeavingTo] = useState<string | null>(null);
  // the last day removed, kept for a few seconds so it can be put back
  const [removed, setRemoved] = useState<{ day: DaySlots; index: number } | null>(null);
  // videos sent from a day, already with the company, waiting to be prepared: they come onto that day when ready
  const [preparing, setPreparing] = useState<{ videoId: string; dayKey: string; title: string }[]>([]);
  const uploads = useUploadQueue();
  // problems are only shown after a save or publish attempt, then they update live as they get fixed
  const [showIssues, setShowIssues] = useState(false);
  const [confirmingEnd, setConfirmingEnd] = useState(false);
  // the training the way the participant sees it, from what is on the board now
  const [previewing, setPreviewing] = useState(false);
  // a new training of a company that has units: its first step asks who it is for, starting on the unit at the top
  const asksAudience = isNew && !held && unitScope.units.length > 0;
  const startsFor = unitScope.unitId;
  useEffect(() => {
    if (!asksAudience) return;
    let current = true;
    setAudience(startsFor ? [{ unitId: startsFor, sectorId: null }] : null);
    getCompanyRegistry().then(loaded => { if (current) setAudienceRegistry(loaded); }, (failure: unknown) => { if (current) setError(getErrorMessage(failure)); });
    return () => { current = false; };
  }, [asksAudience, startsFor]);
  // a template of the operation: what its name is saved with
  const [templateCourse, setTemplateCourse] = useState<PlatformCourse | null>(null);
  // the trainings of Conteúdo; starting from one makes a day of each of its Títulos
  const [trainings, setTrainings] = useState<PlatformCourse[]>([]);
  const [training, setTraining] = useState('');

  const applyContent = useCallback((loaded: Awaited<ReturnType<typeof getSipatCatalog>>) => {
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

  // back from the video editor (opened in another tab): the trainings and videos come again, the days being built stay as they are
  useEffect(() => {
    const refresh = () => { if (document.visibilityState === 'visible') fetchContent().then(applyContent, () => undefined); };
    document.addEventListener('visibilitychange', refresh);
    return () => document.removeEventListener('visibilitychange', refresh);
  }, [applyContent, fetchContent]);

  const load = useCallback(async () => {
    setLoading(true); setError('');
    try {
      if (template) {
        const [content, all] = await Promise.all([fetchContent(), listPlatformCourses()]);
        const found = all.find(item => item.id === templateId && !item.tenantId);
        applyContent(content);
        if (!found) { setError('Não encontrei este treinamento.'); return; }
        setTemplateCourse(found); setName(found.title);
        setDays((await getTemplateDays(templateId)).map(fromProgramDay));
        const schedule = await getTrainingSchedule(templateId).catch(() => null);
        setLimit(schedule?.endsOn ?? '');
        setOpensByDay(schedule?.opensByDay ?? false);
        return;
      }
      const [content, events, summaries, allowed] = await Promise.all([getSipatCatalog(), listSipatEvents(0, 100), listSipatPlans(), getCompanyCapabilities().catch(() => null)]);
      setCapabilities(allowed);
      applyContent(content);
      setPlans(summaries);
      setOthers(events.items);
      if (!isNew && params.sipatId) {
        const found = events.items.find(item => item.id === params.sipatId);
        setMissing(!found);
        if (!found) return;
        setSipat(found); setName(found.title);
        // the training ends the day before `endsAt`: its last day, or its limit date when that is further ahead
        setLimit(addDays(found.endsAt.slice(0, 10), -1));
        setOpensByDay(summaries.some(plan => plan.sipatEventId === found.id && plan.opensByDay));
        setDays((await getSipatPlan(found.id)).map(fromProgramDay));
      } else {
        const year = new Date().getFullYear();
        setName(current => current || `SIPAT ${year}`);
      }
    } catch (failure) {
      setError(getErrorMessage(failure));
    } finally { setLoading(false); }
  }, [isNew, params.sipatId, applyContent, template, templateId, fetchContent]);
  useEffect(() => { void load(); }, [load]);

  useEffect(() => {
    const unsaved = dirty || undelivered;
    const warn = (event: BeforeUnloadEvent) => { event.preventDefault(); };
    if (unsaved) window.addEventListener('beforeunload', warn);
    // links inside the portal (back link, sidebar) change the page without unloading it: ask before leaving
    const guardLinks = (event: MouseEvent) => {
      if (!unsaved && !naming.current) return;
      if (event.defaultPrevented || event.button !== 0 || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) return;
      const anchor = (event.target as Element | null)?.closest?.('a[href]') as HTMLAnchorElement | null;
      if (!anchor || anchor.target === '_blank' || anchor.hasAttribute('download')) return;
      const url = new URL(anchor.href, window.location.href);
      if (url.origin !== window.location.origin) return;
      const destination = `${url.pathname}${url.search}${url.hash}`;
      if (destination === `${window.location.pathname}${window.location.search}${window.location.hash}`) return;
      event.preventDefault();
      event.stopPropagation();
      if (unsaved) { setLeavingTo(destination); return; }
      // a new name still on its way: the page opens once it is there, already with it
      void naming.current?.then(saved => { if (saved) navigate(destination); });
    };
    document.addEventListener('click', guardLinks, true);
    return () => {
      window.removeEventListener('beforeunload', warn);
      document.removeEventListener('click', guardLinks, true);
    };
  }, [dirty, undelivered, navigate]);

  // success notices float at the bottom of the screen, where they are seen however the grid is scrolled, and leave on their own
  useEffect(() => {
    if (!notice) return;
    const timer = window.setTimeout(() => setNotice(''), 6000);
    return () => window.clearTimeout(timer);
  }, [notice]);

  useEffect(() => {
    if (!removed) return;
    const timer = window.setTimeout(() => setRemoved(null), 8000);
    return () => window.clearTimeout(timer);
  }, [removed]);

  // a video that finished sending is the company's now; sent from a day, it waits here to be prepared
  useEffect(() => onVideoUploaded(item => {
    const video = item.video;
    if (video && item.tag?.startsWith(dayTag)) setPreparing(current => [...current, { videoId: video.id, dayKey: item.tag!.slice(dayTag.length), title: item.title }]);
    fetchContent().then(applyContent, () => undefined);
  }), [applyContent, fetchContent]);
  // while one is being prepared, look again quietly
  useEffect(() => {
    if (preparing.length === 0) return;
    const timer = window.setInterval(() => { fetchContent().then(applyContent, () => undefined); }, 8000);
    return () => window.clearInterval(timer);
  }, [preparing.length, applyContent, fetchContent]);
  // ready: it goes onto the day it was sent from
  useEffect(() => {
    if (!catalog) return;
    const ready = preparing.filter(item => catalog.videos.has(item.videoId));
    if (ready.length === 0) return;
    setDays(current => current.map(day => {
      const placed = day.videos.filter((id): id is string => !!id);
      const mine = ready.filter(item => item.dayKey === day.key && !placed.includes(item.videoId)).map(item => item.videoId);
      return mine.length === 0 ? day : { ...day, videos: [...placed, ...mine] };
    }));
    setDirty(true);
    setPreparing(current => current.filter(item => !catalog.videos.has(item.videoId)));
    setNotice(ready.length === 1 ? `"${ready[0].title}" entrou no dia. Salve para guardar.` : `${ready.length} vídeos entraram nos dias. Salve para guardar.`);
  }, [catalog, preparing]);

  const totals = useMemo(() => !catalog ? { videos: 0, extras: 0, games: 0, time: 0 } : {
    videos: days.reduce((sum, day) => sum + dayVideoCounts(day.videos.filter((id): id is string => !!id), catalog).house, 0),
    extras: days.reduce((sum, day) => sum + dayVideoCounts(day.videos.filter((id): id is string => !!id), catalog).extras, 0),
    games: days.reduce((sum, day) => sum + day.games.filter(Boolean).length, 0),
    time: days.reduce((sum, day) => sum + dayDuration(day, catalog), 0),
  }, [days, catalog]);

  const cancelled = sipat?.status === 'Cancelled';
  const published = sipat?.status === 'Published';
  latest.current = { name, days, limit, opensByDay };
  sipatRef.current = sipat;
  /** Something changed here and waits to be saved; in a demonstration nothing is. */
  const touch = () => { if (!tasting) setDirty(true); };
  const edit = (next: DaySlots[]) => { setDays(next); touch(); setNotice(''); };

  // a training of the operation, open to be seen before the company uses it
  const readyId = held && isNew ? search.get('pronto') : null;
  const [ready, setReady] = useState<ReadyTraining | null>(null);
  const [lookedFor, setLookedFor] = useState<string | null>(null);
  const showReady = (shown: ReadyTraining) => { setName(shown.title); setDays(daysOf(shown)); setOpensByDay(shown.opensByDay === true); setStage('grid'); };
  useEffect(() => {
    if (!readyId) { setReady(null); setLookedFor(null); return; }
    let current = true;
    listReadyTrainings().catch(() => []).then(list => {
      if (!current) return;
      const found = list.find(item => item.courseId === readyId) ?? null;
      setReady(found); setLookedFor(readyId);
      if (found) showReady(found);
    });
    return () => { current = false; };
  }, [readyId]);
  // a new one, on a plan that does not build: the board opens to be tried
  const adrift = fixed && isNew && !readyId && !loading;
  // the updater of the address is new on every render
  // eslint-disable-next-line react-hooks/exhaustive-deps
  useEffect(() => { if (adrift) taste(true); }, [adrift]);

  // a demonstration starts on the board, with the days of a week (a ready training: its own days, dated)
  const startTaste = tasting && isNew && !loading && (readyId ? ready !== null : days.length === 0);
  useEffect(() => {
    if (!startTaste) return;
    const monday = nextMonday();
    setDays(current => (current.length > 0 ? current.map((day, index) => ({ ...day, date: addDays(monday, index) })) : Array.from({ length: 5 }, (_, index) => newDay(index, addDays(monday, index)))));
    setStage('grid');
  }, [startTaste]);
  /** Out of the demonstration: the training as it is, with nothing of what was tried; a new one goes back to the list. */
  function leaveTaste() {
    setRemoved(null); setNotice(''); setShowIssues(false);
    if (isNew && !ready) { navigate(basePath); return; }
    taste(false);
    if (ready) showReady(ready); else void load();
  }

  function start() {
    if (!isValidDate(startDate)) { setError('Escolha a data de início do treinamento.'); return; }
    setError('');
    const source = trainings.find(item => item.id === training);
    if (source && catalog) {
      const known = (ids: string[]) => ids.filter(id => catalog.videos.has(id));
      setDays(titlesOf(source).slice(0, maxDays).map((title, index) => dayFromTitle(index, addDays(startDate, index), title.title, known(title.videoIds))));
      setStage('grid'); setDirty(true);
      return;
    }
    setDays(Array.from({ length: dayCount }, (_, index) => newDay(index, addDays(startDate, index))));
    setStage('grid'); setDirty(true);
  }

  const dated = days.map(day => day.date).filter(isValidDate).sort();
  const firstDate = dated[0] ?? '';
  const lastDate = dated[dated.length - 1] ?? '';
  // the limit shown: the one chosen, never behind the last day
  const shownLimit = lastDate && (!isValidDate(limit) || limit < lastDate) ? lastDate : limit;
  /** A new start carries every day with it, keeping the gaps between them (and the limit as far ahead as it was). */
  function moveStart(next: string) {
    if (!isValidDate(next)) return;
    const shift = firstDate ? Math.round((Date.parse(`${next}T00:00:00Z`) - Date.parse(`${firstDate}T00:00:00Z`)) / 86_400_000) : 0;
    edit(days.map((day, index) => ({ ...day, date: firstDate ? (isValidDate(day.date) ? addDays(day.date, shift) : day.date) : addDays(next, index) })));
    if (firstDate && isValidDate(limit)) setLimit(addDays(limit, shift));
  }
  const issues = useMemo(() => findIssues(name, days, opensByDay), [name, days, opensByDay]);
  // the days still without the date they open on
  const unopened = opensByDay ? days.filter(day => !isValidDate(day.date)).length : 0;
  const issueCount = Object.keys(issues.days).length + (issues.name ? 1 : 0);

  /** Marks what is missing on the day itself and brings the first one into view. Returns true when nothing is missing. */
  function checkIssues(): boolean {
    if (issueCount === 0) return true;
    setShowIssues(true); setNotice('');
    requestAnimationFrame(() => document.querySelector('[data-day-issue], [data-name-issue]')
      ?.scrollIntoView?.({ behavior: 'smooth', block: 'nearest', inline: 'center' }));
    return false;
  }

  function removeDay(index: number) {
    setRemoved({ day: days[index], index });
    edit(days.filter((_, position) => position !== index));
  }

  function undoRemove() {
    if (!removed) return;
    const next = [...days];
    next.splice(Math.min(removed.index, next.length), 0, removed.day);
    edit(next);
    setRemoved(null);
  }

  /** Saves the SIPAT (creating it the first time) and its days; returns its id. A save already on its way goes first. */
  // the video editor fills the days itself, so opening it skips the grid's content checks
  async function save(skipChecks = false): Promise<string | null> {
    if (held) { ask('grid'); return null; }
    if (!skipChecks && !checkIssues()) return null;
    setBusy(true); setDoing('saving'); setError(''); setNotice('');
    if (saving.current) await saving.current.catch(() => null);
    if (naming.current) await naming.current;
    // a limit behind the last day would end the training before its days: it follows the last day then
    const endsOn = lastDate ? (isValidDate(limit) && limit > lastDate ? limit : lastDate) : null;
    try {
      if (template) {
        const saved = await saveTemplateDays(templateId, withDayWord(days, partWord(days.map(day => day.date))).map(toProgramDay), endsOn, opensByDay);
        setDays(saved.map(fromProgramDay)); setDirty(false);
        setNotice('Template salvo.');
        return templateId;
      }
      let current = sipatRef.current;
      if (!current) {
        // only a new training needs a schedule; days without dates (Módulos) keep the one it has
        const first = days.find(day => day.date)?.date ?? startDate;
        if (!isValidDate(first)) { setError('Escolha a data de início do treinamento.'); return null; }
        const last = [...days].reverse().find(day => day.date)?.date ?? first;
        const schedule = { startsAt: `${first}T00:00:00.000Z`, endsAt: `${addDays(last, 1)}T00:00:00.000Z` };
        current = await createTraining({ title: name.trim(), description: null, ...schedule });
      } else if (current.status === 'Draft' && current.title !== name.trim()) {
        current = await updateSipatEvent(current.id, { title: name.trim(), description: current.description, startsAt: current.startsAt, endsAt: current.endsAt });
      }
      // untyped names go out as the board shows them ("Módulo 2" without dates, "Dia 2" with)
      const saved = await saveSipatPlan(current.id, withDayWord(days, partWord(days.map(day => day.date))).map(toProgramDay), endsOn, opensByDay);
      // the training's period follows what was just saved
      if (firstDate && lastDate) current = { ...current, startsAt: `${firstDate}T00:00:00.000Z`, endsAt: `${addDays(endsOn ?? lastDate, 1)}T00:00:00.000Z` };
      setDays(saved.map(fromProgramDay)); setDirty(false); setSipat(current); setAutoSave('idle');
      // a published training is not done yet: its participants come next (see store)
      if (!published) setNotice('Rascunho salvo.');
      if (isNew) navigate(`${basePath}/${current.id}`, { replace: true });
      return current.id;
    } catch (failure) {
      setError(getErrorMessage(failure));
      return null;
    } finally { setBusy(false); setDoing(null); }
  }

  /** Hands the days, as they are saved, to who the training is for. False when they did not get there, with the reason on the page. */
  async function deliver(id: string): Promise<boolean> {
    setBusy(true); setDoing('updating'); setError('');
    try {
      const result = await launchSipat(id);
      setNotice(result.over ? `Salvo. ${overNote}`
        : !published ? result.created > 0 ? `Treinamento publicado: ${pluralize(result.created, 'dia entregue', 'dias entregues')} aos participantes.` : 'Treinamento publicado e atualizado para os participantes.'
          : result.created > 0 ? `Salvo e atualizado para os participantes: ${pluralize(result.created, 'dia novo', 'dias novos')}.`
            : 'Salvo e atualizado para os participantes.');
      setUndelivered(false);
      setSipat(current => current && { ...current, status: 'Published' });
      listSipatEvents(0, 100).then(events => {
        setOthers(events.items);
        setSipat(current => events.items.find(item => item.id === id) ?? current);
      }, () => undefined);
      return !result.over;
    } catch (failure) {
      setUndelivered(published);
      setError(`${published ? 'As alterações estão salvas, mas os participantes não foram atualizados' : 'Os dias estão salvos, mas o treinamento não foi publicado'}: ${getErrorMessage(failure)}`);
      return false;
    } finally { setBusy(false); setDoing(null); }
  }

  /**
   * The one way a training is saved by hand. In a published one, saving it and updating who takes it are the same thing,
   * done in that order, wherever it is saved from. Answers what got done; null when not even the saving was.
   */
  async function store(skipChecks = false): Promise<{ id: string; delivered: boolean } | null> {
    const id = await save(skipChecks);
    if (!id) return null;
    if (!published) return { id, delivered: true };
    // a day still without its videos is saved as it is (the pencil opens it), and is nothing to hand to anyone yet
    return { id, delivered: !(skipChecks && issueCount > 0) && await deliver(id) };
  }

  /**
   * The draft saving itself, quietly: nothing is locked and nothing is checked, the days keep being edited meanwhile.
   * The server takes a half-built draft (days without videos, names filled in). A new training is created on the first one.
   */
  async function saveQuietly(): Promise<string | null> {
    const sent = latest.current;
    const endsOn = lastDate ? (isValidDate(limit) && limit > lastDate ? limit : lastDate) : null;
    setAutoSave('saving');
    try {
      if (naming.current) await naming.current;
      let current = sipatRef.current;
      if (!current) {
        const first = sent.days.find(day => day.date)?.date ?? startDate;
        if (!isValidDate(first)) { setAutoSave('idle'); return null; }
        const last = [...sent.days].reverse().find(day => day.date)?.date ?? first;
        current = await createTraining({ title: sent.name.trim() || `SIPAT ${new Date().getFullYear()}`, description: null, startsAt: `${first}T00:00:00.000Z`, endsAt: `${addDays(last, 1)}T00:00:00.000Z` });
        sipatRef.current = current;
        // the address becomes the training's, so a reload opens it; without the router, which would load the page again
        if (isNew) window.history.replaceState(window.history.state, '', `${basePath}/${current.id}`);
      } else if (current.status === 'Draft' && sent.name.trim() && current.title !== sent.name.trim()) {
        current = await updateSipatEvent(current.id, { title: sent.name.trim(), description: current.description, startsAt: current.startsAt, endsAt: current.endsAt });
        sipatRef.current = current;
      }
      const saved = await saveSipatPlan(current.id, withDayWord(sent.days, partWord(sent.days.map(day => day.date))).map(toProgramDay), endsOn, sent.opensByDay);
      // the new days get the ids the server gave them, so the next save updates them instead of adding them again
      const idByKey = new Map(sent.days.map((day, index) => [day.key, saved[index]?.id]));
      setDays(known => known.map(day => (day.id ? day : { ...day, id: idByKey.get(day.key) })));
      if (firstDate && lastDate) current = { ...current, startsAt: `${firstDate}T00:00:00.000Z`, endsAt: `${addDays(endsOn ?? lastDate, 1)}T00:00:00.000Z` };
      sipatRef.current = current;
      setSipat(current);
      // edited while it went: still unsaved, and the next round saves it
      const now = latest.current;
      if (now.days === sent.days && now.name === sent.name && now.limit === sent.limit && now.opensByDay === sent.opensByDay) setDirty(false);
      setAutoSave('saved');
      return current.id;
    } catch {
      setAutoSave('failed');
      return null;
    }
  }

  // a draft saves itself 3 seconds after the last change: one save per pause, never on a timer while nothing changes
  const canAutoSave = !template && !held && stage === 'grid' && !loading && !busy && (sipat === null || sipat.status === 'Draft');
  useEffect(() => {
    if (!dirty || !canAutoSave) return;
    const timer = window.setTimeout(() => {
      if (saving.current) return;
      saving.current = saveQuietly().finally(() => { saving.current = null; });
    }, 3000);
    return () => window.clearTimeout(timer);
    // saveQuietly reads the latest state through refs
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [dirty, canAutoSave, name, days, limit, opensByDay]);

  /**
   * The name typed in the title is saved by itself, at once and for everyone, whatever the training's status; one not
   * created yet takes it along when it is.
   */
  function rename(title: string): Promise<void> | undefined {
    if (tasting || (template ? !templateCourse : !sipat)) { setName(title); touch(); return undefined; }
    // one at a time, and after the save on its way: each one sends the training as the other left it
    const before = [saving.current, naming.current];
    const renaming = Promise.allSettled(before).then(async () => {
      if (template && templateCourse) {
        const { description, status, gamificationEnabled, gameType } = templateCourse;
        setTemplateCourse(await updatePlatformCourse(templateId, { title, description, status, gamificationEnabled, gameType }));
      } else if (sipatRef.current) {
        const { id, description, startsAt, endsAt } = sipatRef.current;
        const saved = await updateSipatEvent(id, { title, description, startsAt, endsAt });
        // a save waiting for this one reads the ref before the page is drawn again
        if (sipatRef.current) sipatRef.current = { ...sipatRef.current, title: saved.title };
        setSipat(known => known && { ...known, title: saved.title });
      }
      setName(title);
      setNotice('Nome do treinamento trocado.');
    });
    const queued: Promise<boolean> = renaming.then(() => true, () => false).finally(() => { if (naming.current === queued) naming.current = null; });
    naming.current = queued;
    return renaming;
  }

  /** The pencil: saves what is pending and opens this same training in the video editor. */
  async function editWeek() {
    // a name just typed goes first, and the editor reads it; refused, it is in its field with the reason
    if (naming.current && !(await naming.current)) return;
    // the plan holds the training as it is: the editor (or, for a ready one, the board) opens to be tried
    if (held) { if (sipat) navigate(`${basePath}/${sipat.id}/editar`); else if (fixed) taste(true); else ask('grid'); return; }
    if (template) {
      if (dirty && !(await save(true))) return;
      navigate(`/platform/courses/${templateId}/edit`);
      return;
    }
    const stored = dirty || !sipat ? await store(true) : { id: sipat.id, delivered: !undelivered };
    if (!stored) return;
    const { id } = stored;
    // what did not get to the participants from here goes when the editor closes
    const state = { undelivered: !stored.delivered };
    // the company's administrator has its own editor page; the operation edits in Conteúdo
    if (!canEditThemes) { navigate(`${basePath}/${id}/editar`, { state }); return; }
    setBusy(true); setError('');
    try {
      const { courseId } = await openSipatWeek(id);
      setDirty(false); setUndelivered(false);
      navigate(`/platform/courses/${courseId}/edit`, { state });
    } catch (failure) {
      setError(getErrorMessage(failure));
      setBusy(false);
    }
  }

  /** Sends videos from a day: they become the company's, and come onto that day when they are ready. */
  async function sendToDay(dayKey: string, files: File[]) {
    setError('');
    try {
      if (!(await listCompanyVideos()).termsAccepted) {
        // it is the company that says so, once
        if (unitScope.mine) { setError('Antes do primeiro envio, o administrador da empresa precisa confirmar que os vídeos são dela.'); return; }
        if (!window.confirm('Os vídeos que você enviar são da sua empresa: ela tem o direito de usá-los e a autorização de imagem de quem aparece neles. Concorda?')) return;
        await acceptCompanyVideoTerms();
      }
      const refused = files.map(file => ({ file, problem: checkVideoFile(file) })).find(item => item.problem);
      if (refused) setError(`${refused.file.name}: ${refused.problem}`);
      enqueueUploads(files.filter(file => !checkVideoFile(file)).map(file => ({ file, title: titleFromFileName(file.name) })), undefined, `${dayTag}${dayKey}`);
    } catch (failure) { setError(getErrorMessage(failure)); }
  }

  // what is on its way to each day: still sending, or with the company and being prepared
  const arriving = new Map<string, { id: string; title: string; status: string }[]>();
  const onItsWay = (dayKey: string, row: { id: string; title: string; status: string }) => arriving.set(dayKey, [...(arriving.get(dayKey) ?? []), row]);
  for (const item of uploads.items) {
    if (!item.tag?.startsWith(dayTag) || !(isActive(item.status) || item.status === 'failed')) continue;
    onItsWay(item.tag.slice(dayTag.length), {
      id: item.id, title: item.title,
      status: item.status === 'failed' ? 'não enviado' : `${item.totalBytes > 0 ? Math.round((item.sentBytes / item.totalBytes) * 100) : 0}%`,
    });
  }
  for (const item of preparing) onItsWay(item.dayKey, { id: item.videoId, title: item.title, status: 'preparando…' });

  // the picture of the training's card, changed from here too
  const coverPicker = useRef<HTMLInputElement>(null);
  async function changeCover(image: File) {
    const courseId = plans.find(item => item.sipatEventId === sipat?.id)?.courseId;
    if (!courseId) { setError('Salve o treinamento antes de escolher a capa.'); return; }
    setError('');
    try {
      await setTrainingCover(courseId, image);
      setPlans(await listSipatPlans());
      setNotice('Capa do treinamento trocada. Ela aparece no card da lista.');
    } catch (failure) { setError(getErrorMessage(failure)); }
  }

  /** A draft of theirs with the same days, made from one they only see. */
  async function makeMine() {
    if (!sipat) return;
    setBusy(true); setError('');
    try {
      const copy = await duplicateTraining(sipat, { hasDays: days.length > 0, targets: myGroups(unitScope) });
      navigate(`${basePath}/${copy}?para-quem=1`);
    } catch (failure) { setError(getErrorMessage(failure)); } finally { setBusy(false); }
  }

  /** The link to hand to the people who will take the training: they sign in and land on it. */
  async function share() {
    if (!sipat) return;
    setError('');
    try {
      const { link, copied } = await copyTrainingLink(sipat.id, basePath, canEditThemes);
      setNotice(copied ? 'Link copiado. Quem abrir entra com o seu login e cai neste treinamento.' : `Link do treinamento: ${link}`);
    } catch (failure) { setError(getErrorMessage(failure)); }
  }

  async function publish() {
    setConfirmingLaunch(false);
    const id = await save();
    if (id) await deliver(id);
  }

  async function endThis() {
    if (!sipat) return;
    setConfirmingEnd(false);
    setBusy(true); setError('');
    if (naming.current) await naming.current;
    try {
      const cancelled = await cancelSipatEvent(sipat.id);
      setSipat(cancelled); setDirty(false);
      setNotice('Treinamento encerrado.');
    } catch (failure) {
      setError(getErrorMessage(failure));
    } finally { setBusy(false); }
  }

  /** Starts from a template of the operation: each of its Títulos becomes a day, with its videos; the dates follow the start chosen, or stay open. */
  function copyFromTemplate(source: PlatformCourse) {
    if (!catalog) return;
    setCopying(false);
    if (fixed) { ask('duplicate'); return; }
    const base = isValidDate(startDate) ? startDate : firstDate;
    const known = (ids: string[]) => ids.filter(id => catalog.videos.has(id));
    setDays(titlesOf(source).slice(0, maxDays).map((title, index) => dayFromTitle(index, base ? addDays(base, index) : '', title.title, known(title.videoIds))));
    setOpensByDay(source.opensByDay === true);
    setStage('grid'); touch();
    setNotice(`Dias copiados de "${source.title}". Confira as datas e os vídeos antes de salvar.`);
  }

  async function copyFrom(sourceId: string) {
    setCopying(false);
    if (held) { ask('duplicate'); return; }
    setBusy(true); setError('');
    try {
      let target = sipat?.id;
      if (!target) {
        const first = isValidDate(startDate) ? startDate : new Date().toISOString().slice(0, 10);
        const created = await createTraining({ title: name.trim() || `SIPAT ${new Date().getFullYear()}`, description: null, startsAt: `${first}T00:00:00.000Z`, endsAt: `${addDays(first, 1)}T00:00:00.000Z` });
        setSipat(created); target = created.id;
      }
      const copied = (await copySipatPlan(target, sourceId)).map(fromProgramDay);
      const base = isValidDate(startDate) ? startDate : null;
      setDays(copied.map((day, index) => ({ ...day, date: base ? addDays(base, index) : '' })));
      // the copy opens as the training it came from
      setOpensByDay(plans.some(plan => plan.sipatEventId === sourceId && plan.opensByDay));
      setStage('grid'); setDirty(true);
      setNotice('Dias copiados. Defina as datas e confira os assuntos antes de publicar.');
      if (isNew) navigate(`${basePath}/${target}`, { replace: true });
    } catch (failure) {
      setError(getErrorMessage(failure));
    } finally { setBusy(false); }
  }

  if (loading || adrift || readyId !== lookedFor) return <LoadingState>Carregando o treinamento...</LoadingState>;
  if (!catalog) {
    return <Page><div className="grid justify-items-start gap-3">
      <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error || 'Não foi possível carregar o catálogo.'}</p>
      <Button onClick={() => void load()} variant="outline">Tentar novamente</Button>
    </div></Page>;
  }

  if (missing) {
    return <Page><EmptyState action={<Link className={buttonVariants()} to={basePath}>Ver os treinamentos</Link>}
      description={unitScope.mine ? 'Ele não existe mais, ou é de outra unidade.' : 'Ele não existe mais, ou o endereço está incompleto.'} title="Não encontrei este treinamento" /></Page>;
  }

  if (readyId && !ready) {
    return <Page><EmptyState action={<Link className={buttonVariants()} to={basePath}>Ver os treinamentos</Link>}
      description="Ele saiu da lista de treinamentos prontos da sua empresa. Escolha outro." title="Este treinamento pronto não está mais disponível" /></Page>;
  }

  // the operation builds for any company; on Bronze (sipatonline.com.br/plans.html) the company only sees what it built
  const canCustomizeGrid = canEditThemes || tasting || capabilities?.customizeGrid !== false;
  const emptyDraft = fixed && !days.some(day => day.videos.some(Boolean));
  const sources = others.filter(item => item.id !== sipat?.id && (plans.find(plan => plan.sipatEventId === item.id)?.days ?? 0) > 0);
  // the operation's templates to start from, beside the company's own trainings
  const templateSources = trainings.filter(item => titlesOf(item).length > 0);
  const canCopy = sources.length > 0 || templateSources.length > 0;
  const phase = sipat ? sipatPhase(sipat, days.filter(day => day.videos.some(Boolean)).length) : null;
  const label = phase && (held && phaseGroup(phase) === 'draft' ? inPreparation : phaseLabel[phase]);
  // the name is edited in the title itself, whatever the training's status
  const canRename = tasting || (!held && !watched && stage === 'grid' && (!template || templateCourse !== null));
  const exportCsv = () => download(`${(name || 'sipat').trim().toLowerCase().replace(/[^a-z0-9]+/gi, '-')}.csv`, planToCsv(days, catalog));

  return <Page className="builder-page">
    <header className="ops-hero max-[760px]:gap-4! max-[760px]:px-4! max-[760px]:pt-3! max-[760px]:pb-4!" data-slot="page-header">
      {/* two rows on the computer, so the days start high on a notebook: where it is and what is done with it, then its name and its dates */}
      <div className="flex w-full flex-wrap items-center justify-between gap-x-6 gap-y-2 max-[760px]:contents">
        <div className="flex min-w-0 flex-wrap items-center gap-x-5 gap-y-1 max-[760px]:w-full">
          <Link className="ops-hero-back m-0! flex-none! max-[760px]:min-h-11" to={basePath}><ArrowLeft aria-hidden="true" /> Todos os treinamentos</Link>
          {/* who it is for: the whole company, or the units and sectors marked */}
          {stage === 'grid' && sipat && !cancelled && <AudienceRow canEdit={!watched} company={watched} onLocked={held && !watched ? () => ask('audience') : undefined} openAtStart={search.get('para-quem') === '1'} sipatId={sipat.id} whole={!unitScope.mine} />}
        </div>
        {stage === 'grid' && <div className="ops-hero-actions ml-auto max-[760px]:order-last max-[760px]:ml-0 max-[760px]:grid! max-[760px]:w-full max-[760px]:grid-cols-[auto_minmax(0,1fr)] max-[760px]:gap-2">
          <DropdownMenu modal={false}>
            <DropdownMenuTrigger asChild><Button aria-label="Mais ações" className={cn(phoneAction, 'min-[761px]:px-2.5!')} disabled={busy} title="Mais ações" variant="ghost"><MoreHorizontal /> <span className="min-[761px]:hidden">Mais</span></Button></DropdownMenuTrigger>
            <DropdownMenuContent>
              {watched
                ? !held && <DropdownMenuItem onSelect={() => void makeMine()}><Copy /> {unitScope.units.length === 1 ? 'Fazer um igual para a minha unidade' : 'Fazer um igual para as minhas unidades'}</DropdownMenuItem>
                : held
                ? <DropdownMenuItem onSelect={() => (tasting && canCopy ? setCopying(true) : ask('duplicate'))}><Copy /> Duplicar de outro treinamento <PlanTag className="ml-auto" compact plan="Prata" /></DropdownMenuItem>
                : canCopy && <DropdownMenuItem onSelect={() => setCopying(true)}><Copy /> Duplicar de outro treinamento</DropdownMenuItem>}
              <DropdownMenuItem disabled={days.length === 0} onSelect={exportCsv}><FileDown /> Exportar CSV</DropdownMenuItem>
              {sipat && !watched && (held
                ? <DropdownMenuItem onSelect={() => ask('cover')}><ImagePlus /> Capa do treinamento <PlanTag className="ml-auto" compact plan="Prata" /></DropdownMenuItem>
                : <DropdownMenuItem onSelect={() => coverPicker.current?.click()}><ImagePlus /> Capa do treinamento</DropdownMenuItem>)}
              {sipat && !cancelled && !watched && <>
                <DropdownMenuSeparator />
                <DropdownMenuItem onSelect={() => (held ? ask('stage') : setConfirmingEnd(true))} variant="destructive"><Ban /> Encerrar este treinamento {held && <PlanTag className="ml-auto" compact plan="Prata" />}</DropdownMenuItem>
              </>}
            </DropdownMenuContent>
          </DropdownMenu>
          {/* a published training has one button, with one name: it saves the screen and then updates the participants (with nothing to save, it updates them again) */}
          {!fixed && !watched && <Button aria-busy={doing !== null} className={cn(phoneAction, published && 'min-[761px]:order-last max-[760px]:order-first max-[760px]:col-span-full')} disabled={busy || (!dirty && !published && !tasting)} onClick={() => void (tasting ? ask('grid') : store())} variant="outline">
            <Save /> {doing === 'saving' ? 'Salvando...' : doing === 'updating' ? (published ? 'Atualizando participantes...' : 'Publicando...')
              : template ? 'Salvar' : published ? 'Salvar e atualizar participantes' : 'Salvar rascunho'} {tasting && <PlanTag compact plan="Prata" />}
          </Button>}
          {published && <Button className={phoneAction} disabled={busy} onClick={() => void share()} variant="outline"><Link2 /> Copiar link</Button>}
          {watched && !held && <Button className={cn(phoneAction, heroTonal)} disabled={busy} onClick={() => void makeMine()} variant="outline"><Copy /> Fazer um igual</Button>}
          {/* who builds it opens the full editor from the list of videos ("Mais opções"); without that list, from here */}
          {fixed && !watched && <Button className={cn(phoneAction, heroTonal, 'max-[760px]:hidden')} disabled={busy || days.length === 0} onClick={() => void editWeek()} variant="outline"><Pencil /> Editar treinamento {held && <PlanTag compact plan="Prata" />}</Button>}
          {/* a draft still has to be published, and a ready one taken */}
          {(!template && !cancelled && !published && !watched && (!fixed || ready))
            ? <>
              <Button className={cn(phoneAction, heroTonal, iconAction, !fixed && 'max-[760px]:col-span-full')} disabled={days.length === 0} onClick={() => setPreviewing(true)} title="Visão do participante" variant="outline"><Eye /> <span className={iconName}>Visão do participante</span></Button>
              {fixed
                ? <Button className={cn('ops-primary', phoneAction, 'max-[760px]:col-span-full max-[760px]:min-h-12 max-[760px]:text-base')} onClick={() => setUsing(true)}><Rocket /> Usar este treinamento</Button>
                : <Button className={cn('ops-primary', phoneAction, 'max-[760px]:col-span-full max-[760px]:min-h-12 max-[760px]:text-base')} disabled={busy || days.length === 0} onClick={() => { if (tasting) ask('grid'); else if (checkIssues()) setConfirmingLaunch(true); }}><Rocket /> Publicar {tasting && <PlanTag compact plan="Prata" />}</Button>}
            </>
            : <Button className={cn(phoneAction, heroTonal, iconAction, 'min-[761px]:order-first max-[760px]:col-span-full')} disabled={days.length === 0 || emptyDraft} onClick={() => setPreviewing(true)} title="Visão do participante" variant="outline"><Eye /> <span className={iconName}>Visão do participante</span></Button>}
        </div>}
      </div>
      <div className="flex w-full flex-wrap items-center justify-between gap-x-6 gap-y-3">
      <div className={cn('ops-hero-copy max-[760px]:gap-2!', stage === 'grid' && 'min-[761px]:flex-[1_1_27rem]!')}>
        <p className="ops-hero-eyebrow">{template ? 'Template' : fixed && ready ? 'Treinamento pronto' : 'Treinamento'}</p>
        <div className="flex min-w-0 flex-[0_0_100%] flex-wrap items-center gap-x-2.5 gap-y-1.5 max-[760px]:min-w-0 max-[760px]:basis-full max-[760px]:gap-x-2 max-[760px]:gap-y-1.5">
          <TrainingTitle className="ops-hero-title max-[760px]:text-[1.5rem]!" editable={canRename} fallback={isNew && stage === 'setup' ? 'Novo treinamento' : 'Treinamento'}
            invalid={showIssues && !!issues.name} onCommit={rename} value={isNew && stage === 'setup' ? '' : name} />
          {fixed && !watched && !cancelled && <Button aria-label="Renomear o treinamento, disponível a partir do plano Prata" className="relative max-[760px]:-my-1.5 max-[760px]:size-11 max-[760px]:min-h-11" onClick={() => ask('grid')} size="icon-sm" title="Renomear (a partir do plano Prata)" variant="ghost"><Pencil /><LockDot className="max-[760px]:right-2 max-[760px]:bottom-2" /></Button>}
          {label && <Badge variant={label.variant}>{label.text}</Badge>}
          {fixed && ready && <Badge variant="success">Pronto</Badge>}
          {watched && <Badge variant="outline">Da empresa</Badge>}
          {template && <Badge variant="outline">Sem empresa</Badge>}
          {canAutoSave && autoSave === 'saving'
            ? <Badge variant="outline">Salvando...</Badge>
            : dirty
              ? <Badge variant="outline">{canAutoSave ? (autoSave === 'failed' ? 'Não foi possível salvar sozinho: use Salvar rascunho' : 'Salvando em instantes...') : 'Alterações não salvas'}</Badge>
              : undelivered ? <Badge variant="warning">Participantes ainda não atualizados</Badge>
                : canAutoSave && autoSave === 'saved' && <Badge variant="outline">Rascunho salvo automaticamente</Badge>}
        </div>
        {/* on the board of who builds it, the list of videos says the same on the computer */}
        <p className={cn('ops-hero-lead is-keep', stage === 'grid' && !fixed && !watched && 'min-[761px]:hidden', 'max-[760px]:text-[0.875rem]! max-[760px]:leading-[1.45]')}>{watched ? 'Este treinamento é da empresa e também chega a outras pessoas. Aqui você vê a grade e acompanha quem é da sua unidade; quem muda é o administrador.' : fixed ? ready ? 'Montado pela SIPAT Online. Veja a grade de cada dia e, se for o que você procura, use na sua empresa.' : 'Preparado pela SIPAT Online para a sua empresa. Aqui você vê a grade de cada dia.' : stage === 'setup' ? 'Defina quando começa, quantos dias tem e o assunto de cada dia.' : 'Escolha um assunto para cada dia e confira os vídeos e os jogos.'}</p>
        {stage === 'grid' && <ul aria-label="Resumo do treinamento" className="ops-hero-stats max-[760px]:mt-1! max-[760px]:grid! max-[760px]:basis-full max-[760px]:grid-cols-2 max-[760px]:gap-2! max-[760px]:*:min-w-0 max-[760px]:*:flex-wrap max-[760px]:*:rounded-xl max-[760px]:*:bg-muted max-[760px]:*:px-3 max-[760px]:*:py-2 max-[760px]:*:text-sm">
          <li><strong><CountUp duration={0.6} value={days.length} /></strong> {days.length === 1 ? 'dia' : 'dias'}</li>
          <li><Film aria-hidden="true" /><strong><CountUp duration={0.6} value={totals.videos} /></strong> {totals.videos === 1 ? 'vídeo' : 'vídeos'}{extrasSuffix(totals.extras)}</li>
          {company && isLocked(capabilities, 'games')
            ? <li><button className="m-0 inline-flex cursor-pointer items-center gap-1.5 border-0 bg-transparent p-0 text-inherit underline-offset-4 hover:underline" onClick={() => ask('games')} type="button"><Gamepad2 aria-hidden="true" />Jogos <PlanTag compact plan="Diamante" /></button></li>
            : <li><Gamepad2 aria-hidden="true" /><strong><CountUp duration={0.6} value={totals.games} /></strong> {totals.games === 1 ? 'jogo' : 'jogos'}</li>}
          <li><Clock aria-hidden="true" />{totals.time > 0 ? formatSpan(totals.time) : 'sem vídeos'}</li>
        </ul>}
      </div>
      {stage === 'grid' && <div className="grid gap-1.5 max-[760px]:w-full">
        {/* when it runs: from its first day to its limit date, which can go past the last day */}
        {stage === 'grid' && (fixed || watched) && sipat && firstDate && <p className="m-0 flex flex-wrap items-center gap-x-2 gap-y-1 text-sm">
          <CalendarDays aria-hidden="true" className="size-4 text-muted-foreground" />
          <span className="text-muted-foreground">Quando:</span>
          <strong className="font-semibold">{periodLabel(sipat.startsAt, sipat.endsAt)}</strong>
          {!watched && <Button aria-label="Mudar as datas do treinamento" onClick={() => ask('stage')} size="sm" variant="outline">Mudar <PlanTag compact plan="Prata" /></Button>}
        </p>}
        {stage === 'grid' && (fixed || watched) && sipat && firstDate && <p className="m-0 flex flex-wrap items-center gap-x-2 gap-y-1 text-sm">
          <LockOpen aria-hidden="true" className="size-4 text-muted-foreground" />
          <span className="text-muted-foreground">Liberação dos conteúdos:</span>
          <strong className="font-semibold">{openingLabel(opensByDay)}</strong>
          {!watched && <Button aria-label="Mudar a liberação dos conteúdos" onClick={() => ask('stage')} size="sm" variant="outline">Mudar <PlanTag compact plan="Prata" /></Button>}
        </p>}
        {!fixed && !watched && <div className="flex flex-wrap items-end gap-3">
          <label className="grid gap-1 text-xs font-semibold text-muted-foreground">Início
            <Input aria-label="Início do treinamento" className="h-9 w-auto text-sm" disabled={busy} onChange={event => moveStart(event.target.value)} type="date" value={firstDate} />
          </label>
          <label className="grid gap-1 text-xs font-semibold text-muted-foreground">Data limite
            <Input aria-label="Data limite do treinamento" className="h-9 w-auto text-sm" disabled={busy || !lastDate} min={lastDate || undefined}
              onChange={event => { setLimit(event.target.value); touch(); }} type="date" value={shownLimit} />
          </label>
          <OpeningSwitch byDay={opensByDay} disabled={busy} onChange={value => { setOpensByDay(value); touch(); setNotice(''); }} />
        </div>}
        <p aria-live="polite" className="m-0 text-xs font-medium text-warning empty:hidden">{unopened > 0 && !fixed && !watched
          && `Falta a data de ${unopened === days.length ? 'todos os dias' : pluralize(unopened, 'dia', 'dias')}: cada um abre na sua.`}</p>
      </div>}
      </div>
    </header>

    <input accept="image/png,image/jpeg,image/webp" aria-label="Capa do treinamento" className="sr-only" onChange={event => { const file = event.target.files?.[0]; event.target.value = ''; if (file) void changeCover(file); }} ref={coverPicker} tabIndex={-1} type="file" />
    {cancelled && <p className="m-0 rounded-md bg-muted px-3 py-2 text-sm text-muted-foreground" role="status">Este treinamento está encerrado: os participantes não o veem.{!held && !watched && ' Você pode editá-lo; para publicar de novo, reative-o na lista de treinamentos.'}</p>}
    {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
    {showIssues && issueCount > 0 && stage === 'grid' && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">
      {issues.name ? 'Dê um nome ao treinamento. ' : ''}
      {Object.keys(issues.days).length > 0 && `${pluralize(Object.keys(issues.days).length, 'dia precisa', 'dias precisam')} de ajuste antes de salvar. Eles estão marcados em vermelho na grade.`}
    </p>}
    {tasting
      ? <div className="grid gap-3">
        <TasteBanner lock="grid" text="Monte à vontade: arraste os vídeos, mude o nome, as datas e os dias. É uma demonstração e nada fica salvo; para publicar do seu jeito, é só fazer o upgrade." />
        <Button className="justify-self-start" onClick={leaveTaste} variant="outline"><Undo2 /> Sair da demonstração</Button>
      </div>
      : company && <PlanStrip />}
    {emptyDraft && <EmptyState action={<Link className={buttonVariants({ variant: 'outline' })} to={basePath}>Ver os outros treinamentos</Link>}
      description="Os dias e os vídeos deste treinamento ainda estão sendo montados. Assim que ficarem prontos, eles aparecem aqui." title="Em preparação pela SIPAT Online" />}
    {catalog.subjects.length === 0 && !held && <p className="m-0 rounded-md bg-warning-soft px-3 py-2 text-sm text-warning" role="status">O acervo ainda não tem assuntos publicados. Peça à operação para publicar os assuntos.</p>}

    {stage === 'setup'
      ? <BuilderSetup
        audience={asksAudience && (audienceRegistry
          ? <AudiencePicker canCreate={!unitScope.mine} key={startsFor ?? 'none'} onChange={setAudience} onRegistryChanged={setAudienceRegistry} registry={audienceRegistry} value={startsFor ? [{ unitId: startsFor, sectorId: null }] : null} whole={!unitScope.mine} />
          : <p className="m-0 text-sm text-muted-foreground">Carregando as unidades...</p>)}
        audienceSaid={!asksAudience || audience !== null}
        dayCount={dayCount} name={name} onDayCount={setDayCount} limit={limit} onLimit={setLimit} onName={setName} onStart={start}
        onStartDate={setStartDate} startDate={startDate}
        onOpensByDay={setOpensByDay} opensByDay={opensByDay}
        onCopy={canCopy ? () => setCopying(true) : undefined}
        // what it starts from says how its days open; it can be changed right below
        onTraining={id => { setTraining(id); const source = trainings.find(item => item.id === id); if (source) setOpensByDay(source.opensByDay === true); }} training={training}
        trainings={trainings.map(item => ({ id: item.id, title: item.title, titles: titlesOf(item).length }))} />
      : !emptyDraft && <BuilderGrid held={fixed && !watched} undated={fixed && !!ready} onBuild={() => taste(true)} lacks={company && !watched ? { videos: isLocked(capabilities, 'videos'), games: isLocked(capabilities, 'games') } : undefined} locked={fixed || watched} readOnly={watched}
        onLocked={company && !watched ? ask : undefined} canCustomizeGrid={canCustomizeGrid} canEditThemes={canEditThemes} catalog={catalog} days={days} issues={showIssues ? issues.days : undefined}
        onChange={edit} onRemoveDay={removeDay} opensByDay={opensByDay}
        onMore={() => void editWeek()} moreDisabled={busy || days.length === 0}
        onEdit={watched ? undefined : () => { if (!busy) void editWeek(); }}
        // every day has its own "Enviar vídeo", for a company that has its own videos (Diamante)
        arriving={arriving} onSendToDay={capabilities?.internalVideos && !watched ? (dayKey, files) => void sendToDay(dayKey, files) : undefined}
        // a game edited or duplicated from the board: its name and texts come again with the catalog
        onGamesChanged={async message => { applyContent(await fetchContent()); setNotice(message); }}
        template={template} />}

    {copying && <Dialog description="Escolha o treinamento de onde vêm os assuntos. Os dias são copiados para este rascunho e as datas ficam em aberto." onClose={() => setCopying(false)} title="Duplicar de outro treinamento">
      <div className="grid max-h-[60vh] gap-4 overflow-auto">
      {sources.length > 0 && <section className="grid gap-2">
      <h3 className="m-0 text-xs font-semibold uppercase tracking-[0.06em] text-muted-foreground">{template ? 'Treinamentos' : 'Da empresa'}</h3>
      <ul className="m-0 grid list-none gap-2 p-0">
        {sources.map(item => {
          const plan = plans.find(entry => entry.sipatEventId === item.id);
          return <li key={item.id}>
            <button className="flex w-full items-center justify-between gap-3 rounded-lg border border-border bg-card px-3 py-2.5 text-left hover:border-primary" onClick={() => void copyFrom(item.id)} type="button">
              <span className="grid"><strong className="text-sm">{item.title}</strong>
                <span className="text-xs text-muted-foreground">{new Date(item.startsAt).getUTCFullYear()} · {plan ? `${pluralize(plan.days, 'dia', 'dias')} · ${pluralize(plan.videos, 'vídeo', 'vídeos')}` : ''}</span></span>
              <Badge variant={phaseLabel[sipatPhase(item, plan?.days ?? 0)].variant}>{phaseLabel[sipatPhase(item, plan?.days ?? 0)].text}</Badge>
            </button>
          </li>;
        })}
      </ul>
      </section>}
      {templateSources.length > 0 && <section className="grid gap-2">
        <h3 className="m-0 text-xs font-semibold uppercase tracking-[0.06em] text-muted-foreground">Templates da operação</h3>
        <ul className="m-0 grid list-none gap-2 p-0">
          {templateSources.map(item => <li key={item.id}>
            <button className="flex w-full items-center justify-between gap-3 rounded-lg border border-border bg-card px-3 py-2.5 text-left hover:border-primary" onClick={() => copyFromTemplate(item)} type="button">
              <span className="grid"><strong className="text-sm">{item.title}</strong>
                <span className="text-xs text-muted-foreground">{pluralize(titlesOf(item).length, 'dia', 'dias')} · {pluralize(item.videos.length, 'vídeo', 'vídeos')}</span></span>
              <Badge variant="outline">Template</Badge>
            </button>
          </li>)}
        </ul>
      </section>}
      </div>
      <DialogActions><Button onClick={() => setCopying(false)} variant="outline">Cancelar</Button></DialogActions>
    </Dialog>}

    {(notice || removed) && <div className="pointer-events-none fixed bottom-6 left-1/2 z-40 grid -translate-x-1/2 justify-items-center gap-2 max-[760px]:right-4 max-[760px]:bottom-[calc(1rem+env(safe-area-inset-bottom,0px))] max-[760px]:left-4 max-[760px]:translate-x-0 max-[760px]:*:w-full max-[760px]:*:justify-between">
      {notice && <div className="builder-undo pointer-events-auto flex items-center gap-3 rounded-xl bg-foreground py-2 pr-2 pl-4 text-sm text-background shadow-overlay" role="status">
        <span>{notice}</span>
        <Button aria-label="Fechar aviso" className="text-background/80 hover:bg-background/15 hover:text-background" onClick={() => setNotice('')} size="icon-sm" variant="ghost"><X /></Button>
      </div>}
      {removed && <div className="builder-undo pointer-events-auto flex items-center gap-3 rounded-xl bg-foreground py-2 pr-2 pl-4 text-sm text-background shadow-overlay" role="status">
        <span>{removed.day.title.trim() ? `"${removed.day.title.trim()}" removido.` : `${partWord(days.map(day => day.date))} ${removed.index + 1} removido.`}</span>
        <Button className="bg-background/15 text-background hover:bg-background/25 hover:text-background" onClick={undoRemove} size="sm" variant="ghost"><Undo2 /> Desfazer</Button>
        <Button aria-label="Fechar aviso" className="text-background/80 hover:bg-background/15 hover:text-background" onClick={() => setRemoved(null)} size="icon-sm" variant="ghost"><X /></Button>
      </div>}
    </div>}

    {previewing && <Suspense fallback={<div className="fixed inset-0 z-50 grid place-items-center bg-[rgb(11_36_31/0.55)] animate-overlay-in"><LoadingState>Abrindo a prévia...</LoadingState></div>}>
      <TrainingPreview catalog={catalog} days={days} games={capabilities?.quizzes !== false} name={name} onClose={() => setPreviewing(false)} opensByDay={opensByDay} word={partWord(days.map(day => day.date))} />
    </Suspense>}

    {using && ready && <UseReadyDialog onClose={() => setUsing(false)} ready={ready}
      onTaken={id => { setUsing(false); setNotice('Treinamento publicado: ele já está com os participantes da sua empresa.'); navigate(`${basePath}/${id}`, { replace: true }); }} />}

    {confirmingEnd && sipat && <Dialog description="Ele deixa de aparecer para os participantes e fica bloqueado para edição. Dá para reativá-lo depois na lista de treinamentos."
      onClose={() => setConfirmingEnd(false)} title={`Encerrar "${sipat.title}"?`}>
      <DialogActions>
        <Button onClick={() => setConfirmingEnd(false)} variant="outline">Voltar</Button>
        <Button onClick={() => void endThis()} variant="destructive"><Ban /> Encerrar treinamento</Button>
      </DialogActions>
    </Dialog>}

    {leavingTo && <Dialog description={dirty ? `As alterações deste treinamento ainda não foram salvas${published ? ' nem chegaram aos participantes' : ''}. Se sair agora, elas se perdem.`
      : 'As alterações estão salvas, mas ainda não chegaram aos participantes.'} onClose={() => setLeavingTo(null)} title={dirty ? 'Sair sem salvar?' : 'Sair sem atualizar os participantes?'}>
      <DialogActions>
        <Button onClick={() => setLeavingTo(null)} variant="outline">Continuar editando</Button>
        <Button onClick={() => { const to = leavingTo; setDirty(false); setUndelivered(false); setLeavingTo(null); navigate(to); }} variant="destructive">{dirty ? 'Sair sem salvar' : 'Sair sem atualizar'}</Button>
        <Button disabled={busy} onClick={() => { const to = leavingTo; setLeavingTo(null); void store().then(done => { if (done?.delivered) navigate(to); }); }}><Save /> {!published ? 'Salvar e sair' : dirty ? 'Salvar, atualizar e sair' : 'Atualizar e sair'}</Button>
      </DialogActions>
    </Dialog>}

    {/* only a draft is published from here: a published one is saved and updated by its own button */}
    {confirmingLaunch && <PublishDialog onClose={() => setConfirmingLaunch(false)} onPublish={() => void publish()} opensByDay={opensByDay}
      sipatId={sipat?.id} targets={sipat ? undefined : audience ?? []} title={name.trim()} />}
  </Page>;
}
