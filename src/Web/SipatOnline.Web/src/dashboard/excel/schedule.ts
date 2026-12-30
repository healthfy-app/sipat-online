// The schedule of a training as the Excel report writes it: each day with its date and what it has, in the order people get it.
import type { GameModule, PlatformLibraryVideo, ProgramDay } from '@/api';

interface ScheduleItem { kind: 'video' | 'game'; title: string; /** Of a video; a game has none. */ durationMilliseconds?: number }
export interface ScheduleDay {
  /** From 1, as the progress rows count the days. */
  position: number;
  title: string;
  /** The subject the day was given, if any. */
  subject?: string | null;
  /** yyyy-mm-dd; null on a day with no date. */
  date: string | null;
  items: ScheduleItem[];
}
export interface TrainingSchedule { trainingId: string; title: string; startsAt: string; endsAt: string; days: ScheduleDay[] }

/** What the days can be made of, by id. */
interface ScheduleContent { videos: readonly PlatformLibraryVideo[]; games: readonly GameModule[] }

/** The library names its videos with a shelf code in front ("A1V4 - ", "BQ06 - "): the company reads the title without it. */
const withoutShelfCode = (title: string) => title.replace(/^(?:A\d+V\d+|BQ\d+)\s*[-–—]\s*/i, '');

/** The days as planned, with the names and lengths of what is in them; each game where it opens among the day's videos. */
export function scheduleDays(days: readonly ProgramDay[], { videos, games }: ScheduleContent): ScheduleDay[] {
  const videoOf = new Map(videos.map(({ video }) => [video.id, video]));
  const gameOf = new Map(games.map(game => [game.id, game]));
  const game = (id: string): ScheduleItem => ({ kind: 'game', title: gameOf.get(id)?.title ?? 'Jogo removido' });
  return days.map((day, index) => {
    const placeOf = new Map((day.gamePlaces ?? []).map(place => [place.gameId, place.afterVideo]));
    // a game with no place opens after the last video, as the participant gets it
    const gamesAfter = (video: number) => day.gameIds.filter(id => Math.min(placeOf.get(id) ?? day.videoIds.length, day.videoIds.length) === video).map(game);
    const items = [...gamesAfter(0), ...day.videoIds.flatMap((id, video): ScheduleItem[] => [
      { kind: 'video', title: withoutShelfCode(videoOf.get(id)?.title ?? 'Vídeo removido'), durationMilliseconds: videoOf.get(id)?.durationMilliseconds },
      ...gamesAfter(video + 1),
    ])];
    return { position: index + 1, title: day.title, subject: day.subject, date: day.date, items };
  });
}
