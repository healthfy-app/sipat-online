import { ArrowRight, Check, ChevronDown, Play } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { getAssignedLearningTrack, type LearningLessonProgress, type LearningTrackCard } from '@/api';
import { getCourseCover } from '@/courseCover';
import LessonPicture from './LessonPicture';
import { formatDuration, getTrackDisplayTitle, getTrackPath, type DayGroup } from './learningHelpers';
import { partWord } from '@/trainings/partWord';
import ProgressBar from './ProgressBar';
import './WeekVideos.css';

const weekday = new Intl.DateTimeFormat('pt-BR', { weekday: 'long', day: '2-digit', month: '2-digit', timeZone: 'UTC' });

/** "2026-11-09" -> "segunda-feira, 09/11". */
export function formatDayDate(date: string | null | undefined): string | null {
  if (!date || !/^\d{4}-\d{2}-\d{2}$/.test(date)) return null;
  const value = new Date(`${date}T00:00:00Z`);
  return Number.isNaN(value.getTime()) ? null : weekday.format(value);
}

type LessonsByTrack = Record<string, LearningLessonProgress[] | 'error'>;

/** The videos of the SIPAT week, grouped by day. Each video opens the day at that video. */
export default function WeekVideos({ days, allTracks, known }: {
  days: DayGroup[]; allTracks: LearningTrackCard[];
  /** The videos of the days that already came with the home; a day missing here is asked for. */
  known?: Readonly<Record<string, LearningLessonProgress[]>>;
}) {
  const [asked, setLessons] = useState<LessonsByTrack>({});
  const lessons: LessonsByTrack = { ...asked, ...known };
  // the days start closed but one: the day to watch now (the first with a video left; the first day once all is watched).
  // The participant opens and closes any of them as they like; `toggled` keeps the days they changed.
  const [toggled, setToggled] = useState<ReadonlySet<string>>(new Set());
  const toggle = (key: string) => setToggled(known => { const next = new Set(known); if (!next.delete(key)) next.add(key); return next; });
  const startsOpen = (days.find(day => day.tracks.some(track => track.completedLessonCount < track.lessonCount)) ?? days[0])?.key;
  const trackIds = days.flatMap(day => day.tracks.map(track => track.id)).join(',');
  // "Dia" when the training has dates, "Módulo" when none of its parts has one
  const word = partWord(days.flatMap(day => day.tracks.map(track => track.dayDate)));

  useEffect(() => {
    let current = true;
    for (const id of trackIds.split(',').filter(Boolean)) {
      if (known?.[id]) continue;
      getAssignedLearningTrack(id)
        .then(result => { if (current) setLessons(known => ({ ...known, [id]: result.lessons })); })
        .catch(() => { if (current) setLessons(known => ({ ...known, [id]: 'error' })); });
    }
    return () => { current = false; };
    // the days that came with the home need no call of their own
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [trackIds, known === undefined]);

  return <section aria-labelledby="week-videos-title" className="week-videos">
    <div className="week-videos-heading">
      <h2 id="week-videos-title">Vídeos do treinamento</h2>
      <p>Vídeos e progresso organizados por dia.</p>
    </div>

    <div className="week-videos-days">
      {days.map((day, dayIndex) => {
        const total = day.tracks.reduce((sum, track) => sum + track.lessonCount, 0);
        const done = day.tracks.reduce((sum, track) => sum + track.completedLessonCount, 0);
        const date = formatDayDate(day.tracks[0]?.dayDate);
        const complete = total > 0 && done === total;
        const headingId = `week-day-${dayIndex}`;
        const bodyId = `week-day-body-${dayIndex}`;
        const open = (day.key === startsOpen) !== toggled.has(day.key);
        return <section aria-labelledby={headingId} className={`week-day${open ? '' : ' is-collapsed'}`} key={day.key}>
          <header className="week-day-header">
            <span aria-hidden="true" className={`week-day-number${complete ? ' is-done' : done > 0 ? ' is-progress' : ''}`}>
              {complete ? <Check /> : day.position ?? '•'}
            </span>
            <div className="week-day-heading">
              {/* a day without a slogan is named "Dia 2" already: say it once */}
              <h3 id={headingId}>{day.position && day.title.trim().toLowerCase() !== `${word} ${day.position}`.toLowerCase() ? `${word} ${day.position} · ` : ''}{day.title}</h3>
              <p>{date ? `${date} · ` : ''}{done === 0 ? `Ainda não começou · ${total} ${total === 1 ? 'vídeo' : 'vídeos'}` : `${done} de ${total} ${total === 1 ? 'vídeo assistido' : 'vídeos assistidos'}`}</p>
            </div>
            <div className="week-day-progress">
              <ProgressBar label={`Progresso de ${day.title}`} value={total === 0 ? 0 : Math.round((done / total) * 100)} />
            </div>
            {day.tracks[0] && <Link
              aria-label={`Ir para o ${day.position ? `${word} ${day.position}` : day.title}`}
              className="week-day-open"
              to={getTrackPath(day.tracks[0], allTracks)}
            >Abrir dia <ArrowRight aria-hidden="true" /></Link>}
            <button
              aria-controls={bodyId}
              aria-expanded={open}
              aria-label={`${open ? 'Recolher' : 'Abrir'} ${day.position ? `${word} ${day.position}` : day.title}`}
              className="week-day-toggle"
              onClick={() => toggle(day.key)}
              type="button"
            ><ChevronDown aria-hidden="true" /></button>
          </header>
          <div className="week-day-body" id={bodyId} inert={!open}>
          <div className="week-day-body-inner">

          {day.tracks.map(track => {
            const items = lessons[track.id];
            const path = getTrackPath(track, allTracks);
            const cover = track.coverUrl ?? getCourseCover(track.title);
            const subject = getTrackDisplayTitle(track.title);
            const nextId = Array.isArray(items) ? items.find(lesson => !lesson.isBonus && !lesson.isCompleted)?.id : undefined;
            return <div className="week-day-track" key={track.id}>
              {(day.tracks.length > 1 || subject !== day.title) && <p className="week-day-subject">{subject}</p>}
              {items === undefined && <p className="week-videos-note" role="status">Carregando os vídeos...</p>}
              {items === 'error' && <p className="week-videos-note">
                Não foi possível listar os vídeos. <Link to={path}>Abrir o dia</Link>
              </p>}
              {Array.isArray(items) && <ol className="week-video-grid">
                {items.map((lesson, index) => {
                  // an extra is an appendix: no progress, no number
                  const houseNumber = items.slice(0, index + 1).filter(item => !item.isBonus).length;
                  const state = lesson.isBonus ? 'todo' : lesson.isCompleted ? 'done' : lesson.watchedPercentage > 0 ? 'progress' : lesson.id === nextId ? 'next' : 'todo';
                  return <li key={lesson.id}>
                    <Link className={`week-video is-${state}${lesson.isBonus ? ' is-extra' : ''}`} to={`${path}?video=${encodeURIComponent(lesson.id)}`}>
                      <span className="week-video-cover">
                        <LessonPicture cover={cover} lesson={lesson} />
                        <span aria-hidden="true" className="week-video-play">{lesson.isCompleted ? <Check /> : <Play />}</span>
                        {!lesson.isBonus && <span className="week-video-time">{formatDuration(lesson.durationMilliseconds)}</span>}
                        {state === 'progress' && <span aria-hidden="true" className="week-video-bar"><span style={{ width: `${lesson.watchedPercentage}%` }} /></span>}
                      </span>
                      <span className="week-video-body">
                        <span className="week-video-kicker">{lesson.isBonus ? 'Extra' : `Vídeo ${houseNumber}`}</span>
                        <strong>{lesson.title}</strong>
                        <span className="week-video-state">
                          {lesson.isBonus ? `Extra · ${lesson.provider ?? 'externo'}` : state === 'done' ? 'Assistido' : state === 'progress' ? `Continuar · ${Math.round(lesson.watchedPercentage)}%` : state === 'next' ? 'Próximo' : 'Para assistir'}
                        </span>
                      </span>
                    </Link>
                  </li>;
                })}
              </ol>}
            </div>;
          })}
          </div>
          </div>
        </section>;
      })}
    </div>
  </section>;
}
