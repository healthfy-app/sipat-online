import { DrillPanel, type DrillView } from '@/drill/DrillPanel';
import type { Drill } from '@/drill/useDrill';
import type { LibraryItem } from '../libraryItem';
import { EveryTraining, OwnTrainings } from './TrainingsWithVideo';
import { usesKind } from './usesStep';

/** Where the videos of the page are used. `company`: the page is a company's, and so are its trainings. */
export default function UsesDrill({ drill, items, company }: { drill: Drill; items: readonly LibraryItem[]; company: boolean }) {
  const ofVideo = (videoId: string): DrillView | null => {
    const item = items.find(({ video }) => video.id === videoId);
    if (!item) return null;
    return { title: item.video.title, named: true, description: 'Treinamentos em que este vídeo está', body: company ? <OwnTrainings trainings={item.trainings} /> : <EveryTraining videoId={videoId} /> };
  };
  return <DrillPanel drill={drill} views={{ [usesKind]: ofVideo }} />;
}
