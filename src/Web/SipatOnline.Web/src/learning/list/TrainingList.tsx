import { cn } from '@/lib/utils';
import type { LearningExperience, LearningTrackCard, MyDraw } from '@/api';
import { cascade } from '@/ui/motion';
import type { useCoverTravel } from '@/learning/coverTravel';
import { useLearnerDoor } from '@/learning/door/useLearnerDoor';
import TrainingBox from './TrainingBox';
import { getPlayPath, type Training } from '@/learning/trainings';

/** How many boxes fit side by side, by how many there are and by the room there is for them. */
const columns = (count: number) => cn(
  count > 1 && '@min-[42rem]:grid-cols-2',
  count === 3 && '@min-[62rem]:grid-cols-3',
  count === 4 && '@min-[80rem]:grid-cols-4',
  count > 4 && '@min-[64rem]:grid-cols-3 @min-[88rem]:grid-cols-4',
);

/** The boxes of the trainings listed. */
export function TrainingList({ listed, trainings, tracks, experiences, draws, onOpen }: {
  listed: Training[];
  /** All of the person's, listed or not: the address and the room of a box depend on them. */
  trainings: Training[];
  tracks: LearningTrackCard[];
  experiences: Readonly<Record<string, LearningExperience>>;
  draws: MyDraw[];
  onOpen: ReturnType<typeof useCoverTravel>;
}) {
  const { paths } = useLearnerDoor();
  return <ul aria-label="Seus treinamentos" className={cn('m-0 grid list-none gap-6 p-0', columns(trainings.length), cascade)}>
    {listed.map((training, index) => <li className={cn('min-w-0', trainings.length === 1 && 'mx-auto w-full max-w-[72rem]')} key={training.id}>
      <TrainingBox alone={trainings.length === 1} draw={draws.some(draw => draw.sipatEventId === training.id)} eager={index < 4} onOpen={event => onOpen(event, training.id)} playTo={getPlayPath(training, tracks, experiences, paths)}
        to={paths.training(training, trainings)} training={training} />
    </li>)}
  </ul>;
}
