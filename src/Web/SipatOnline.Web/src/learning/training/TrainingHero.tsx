import type { ReactNode } from 'react';
import type { LearningExperience, LearningTrackCard } from '@/api';
import { cn } from '@/lib/utils';
import RankingBadge, { type useRankingStanding } from '@/ranking/RankingBadge';
import MyDrawBadge from '@/draws/mine/MyDrawBadge';
import { useMyDraws } from '@/draws/mine/useMyDraws';
import { HeroHeading } from './HeroHeading';
import { HeroNextPicture } from './HeroNextPicture';
import { HeroProgress } from './HeroProgress';
import { HeroTrophy } from './HeroTrophy';
import { HeroWaiting } from './HeroWaiting';
import { HeroWayIn } from './HeroWayIn';
import { stage } from '@/learning/Stage';
import type { Training } from '@/learning/trainings';
import { useNextStep } from './useNextStep';

/** The top of the page of a training: what it is, how far the person is and the way into what comes next. */
export function TrainingHero({ training, allTracks, experiences, participantId, standing, back }: {
  training: Training;
  allTracks: LearningTrackCard[];
  experiences: Readonly<Record<string, LearningExperience>>;
  participantId?: string;
  standing: ReturnType<typeof useRankingStanding>;
  back: ReactNode;
}) {
  const { state, word, waiting } = training;
  const isComplete = state === 'done';
  const next = useNextStep(training, allTracks, experiences);
  const { nextTrack, lesson, path, started } = next;
  const draws = useMyDraws(participantId);

  return <section aria-labelledby="training-title" className={cn(stage,
    'mb-7 grid gap-x-8 gap-y-6 rounded-[1.75rem] p-7 max-[800px]:rounded-[1.5rem] max-[800px]:p-5',
    nextTrack ? 'min-[801px]:grid-cols-[minmax(0,1fr)_minmax(14rem,19rem)]' : 'min-[801px]:grid-cols-[minmax(0,1fr)_auto]')}>
    <div className="grid min-w-0 content-start justify-items-start gap-4">
      {back}

      <HeroHeading training={training} />

      {/* the place in the games ranking, on a narrow screen: under the name (a wide one has it on the right, see below) */}
      <RankingBadge className="min-[801px]:hidden" gold={isComplete} standing={standing} />
      {/* the prize draw at the end of this training, where the company has one: what the days lead to */}
      <MyDrawBadge draws={draws} sipatEventId={training.id} />

      <HeroProgress training={training} />

      {/* the way in, and beside it what it opens */}
      {nextTrack && <HeroWayIn next={next} word={word} />}

      {/* all that is open was watched: when the next day opens, in the place of the way in */}
      {!nextTrack && waiting && <HeroWaiting started={started} waiting={waiting} word={word} />}
    </div>

    {/* the right of the stage: the place in the ranking stays in the top corner. The picture of what comes next keeps
        its place in the middle of what is left under it; the trophy sits right under the badge, centred on it.
        Without a badge, and on a narrow screen, this box steps aside and its pieces sit on the stage. */}
    <div className={!standing ? 'contents'
      : nextTrack ? 'grid min-w-0 grid-rows-[auto_minmax(0,1fr)] gap-4 self-stretch max-[800px]:contents'
        : 'grid w-fit min-w-0 content-start gap-3 self-start justify-self-end max-[800px]:contents'}>
      <RankingBadge className="justify-self-end max-[800px]:hidden" gold={isComplete} standing={standing} />
      {/* on a phone the way forward is the button, not a picture */}
      {nextTrack && <HeroNextPicture lesson={lesson} nextTrack={nextTrack} path={path} started={started} />}
      {isComplete && <HeroTrophy place={standing?.position} underBadge={!!standing} />}
    </div>
  </section>;
}
