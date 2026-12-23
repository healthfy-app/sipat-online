import type { RefObject } from 'react';
import { isExternal, type PlatformCourse } from '../api';
import type { ItemBarActions } from './CourseItemBar';
import { retitleVideo } from './courseStructure';
import type { useCourseChanges } from './useCourseChanges';

/** What the bar over the preview does with the video selected: games that stop it, and its title. */
export function itemBarActionsOf({ course, preview, changes, onError }: {
  course: PlatformCourse;
  preview: RefObject<HTMLElement | null>;
  changes: ReturnType<typeof useCourseChanges>;
  onError: (message: string) => void;
}): ItemBarActions {
  const { changeStructure, drafts, saveCheckpoints, setGameTarget } = changes;
  return {
    onAddCheckpoint: (videoId) => {
      const video = course.videos.find((item) => item.id === videoId);
      if (!video || isExternal(video)) return;
      onError('');
      // starts at the moment the preview is paused at, or in the middle of a video that was not played yet
      const playing = preview.current?.querySelector('video')?.currentTime ?? 0;
      setGameTarget({
        kind: 'during', videoId, videoTitle: video.title, durationSeconds: video.durationMilliseconds / 1000, startSeconds: playing || video.durationMilliseconds / 2000,
        taken: video.checkpoints.map((checkpoint) => checkpoint.moduleId),
      });
    },
    onRemoveCheckpoint: (videoId, index) => {
      const video = course.videos.find((item) => item.id === videoId);
      if (video) void saveCheckpoints(videoId, video.checkpoints.filter((_, itemIndex) => itemIndex !== index), 'O jogo saiu do vídeo; continua na lista de jogos.');
    },
    onRestoreTitle: (videoId) => void changeStructure(retitleVideo(drafts(), videoId, null), 'O vídeo voltou ao título da biblioteca.'),
  };
}
