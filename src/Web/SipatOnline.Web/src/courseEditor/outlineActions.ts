import type { Dispatch, SetStateAction } from 'react';
import type { PlatformCourse } from '../api';
import type { CourseSettingsValues } from './CourseConfigureStep';
import type { OutlineActions } from './CourseOutlinePanel';
import { addLesson, moveLesson, moveVideoInStructure, removeLesson, removeVideo, renameLesson, retitleVideo } from './courseStructure';
import { lessonAt, moveActivity, placementsAfterMove, removeActivity, type groupTrackByLesson } from './courseTrack';
import { maxGameRows } from '@/sipatBuilder/model';
import type { useCourseChanges } from './useCourseChanges';

/** What the list of títulos, videos and games does, each change asked about first when it takes something with it. */
export function outlineActionsOf({ course, groups, week, dirty, changes, setSelectedKey, setValues, onDuplicate, onError }: {
  course: PlatformCourse;
  groups: ReturnType<typeof groupTrackByLesson>;
  week: boolean;
  dirty: boolean;
  changes: ReturnType<typeof useCourseChanges>;
  setSelectedKey: Dispatch<SetStateAction<string | null>>;
  setValues: Dispatch<SetStateAction<CourseSettingsValues>>;
  onDuplicate: () => void;
  onError: (message: string) => void;
}): OutlineActions {
  const { held, changeStructure, drafts, saveActivities, setAddTarget, setGameTarget, openDialog } = changes;
  // what a título is called where it is said to the person: a day, in the week of a company's training
  const place = week ? 'dia' : 'título';

  return {
    onSelect: setSelectedKey,
    onTitle: (title) => setValues((current) => ({ ...current, title })),
    onAddLesson: () => void changeStructure(addLesson(drafts()), 'O título foi criado.'),
    onAddVideo: (lessonId) => {
      setAddTarget(lessonId);
      openDialog('video');
    },
    onRenameLesson: (lessonId, title) => void changeStructure(renameLesson(drafts(), lessonId, title), 'O nome do título foi atualizado.'),
    onMoveLesson: (lessonId, offset) => void changeStructure(moveLesson(drafts(), lessonId, offset), 'A ordem dos títulos foi atualizada.'),
    onRemoveLesson: (lessonId) => {
      const lesson = groups.find((group) => group.id === lessonId);
      const videos = lesson?.items.filter((item) => item.kind === 'video').length ?? 0;
      if (held('grid')) return;
      if (videos > 0 && !window.confirm(`Remover o título "${lesson?.title}" e tirar ${videos} vídeo(s) do treinamento? Eles continuam na biblioteca.`)) return;
      void changeStructure(removeLesson(drafts(), lessonId), 'O título foi removido; os vídeos continuam na biblioteca.');
    },
    onRenameVideo: (videoId, title) => void changeStructure(retitleVideo(drafts(), videoId, title), 'O título do vídeo foi atualizado neste treinamento.'),
    // what is moved stays in hand: selected, with its arrows showing for the next step
    onMoveVideo: (videoId, offset) => {
      setSelectedKey(`video-${videoId}`);
      void changeStructure(moveVideoInStructure(drafts(), videoId, offset), 'A ordem dos vídeos foi atualizada.');
    },
    onRemoveVideo: (videoId) => {
      if (held('grid')) return;
      const video = course.videos.find((item) => item.id === videoId);
      const games = video?.checkpoints.length ?? 0;
      // the last video of a título takes the games that come after it too: without videos there is no place for them
      const titulo = groups.find((group) => group.items.some((item) => item.kind === 'video' && item.video.id === videoId));
      const alone = titulo?.items.filter((item) => item.kind === 'video').length === 1;
      if (alone && titulo.items.some((item) => item.kind === 'activity')) {
        if (!window.confirm(`Tirar “${video?.title}” do treinamento? “${titulo.title}” fica sem vídeos, e os jogos que estão nele saem junto.`)) return;
        void changeStructure(removeVideo(drafts(), videoId), 'O vídeo foi removido do treinamento; continua na biblioteca.');
        return;
      }
      // the games in the middle of a video leave the training with it: that is asked first
      if (games > 0 && !window.confirm(`Tirar “${video?.title}” do treinamento? ${games === 1 ? 'O jogo que está no meio dele sai junto.' : `Os ${games} jogos que estão no meio dele saem junto.`}`)) return;
      void changeStructure(removeVideo(drafts(), videoId), 'O vídeo foi removido do treinamento; continua na biblioteca.');
    },
    onMoveActivity: (placementIndex, delta) => {
      const placements = moveActivity(course, placementIndex, delta);
      const after = placementsAfterMove(course, placementIndex, delta);
      const from = course.modules[placementIndex];
      if (!placements || !after || !from) return;
      const at = after(placementIndex);
      // as on the board of days: a game sits on a título once, and a título takes so many games
      const target = lessonAt(course, placements[at].afterVideoCount);
      if (target && target.id !== lessonAt(course, from.afterVideoCount)?.id) {
        const there = placements.filter((item, index) => index !== at && lessonAt(course, item.afterVideoCount)?.id === target.id);
        if (there.some((item) => item.moduleId === from.moduleId)) {
          onError(`Este jogo já está em “${target.title}”. Um jogo entra uma vez só em cada ${place}.`);
          return;
        }
        if (there.length >= maxGameRows) {
          onError(`“${target.title}” já tem ${maxGameRows} jogos, o máximo de um ${place}.`);
          return;
        }
      }
      void saveActivities(placements, 'O jogo mudou de lugar.', () => setSelectedKey(`activity-${at}-${from.moduleId}`));
    },
    onRemoveActivity: (placementIndex) => void saveActivities(removeActivity(course, placementIndex), 'O jogo saiu do treinamento; continua na lista de jogos.',
      // the games after it come one place up in the training's list; the selection goes with the one it was on
      () => setSelectedKey((current) => {
        const match = /^activity-(\d+)-(.+)$/.exec(current ?? '');
        return match && Number(match[1]) > placementIndex ? `activity-${Number(match[1]) - 1}-${match[2]}` : current;
      })),
    onAddActivity: (afterVideoCount) => {
      onError('');
      const titulo = groups.find((group) => group.items.some((item) => item.kind === 'video' && item.videoIndex === afterVideoCount - 1));
      setGameTarget({
        kind: 'after', position: afterVideoCount,
        label: `O jogo entra no fim de “${titulo?.title ?? 'o treinamento'}”. Depois, as setas da lista levam para onde você quiser.`,
        taken: titulo?.items.flatMap((item) => (item.kind === 'activity' ? [item.module.id] : [])) ?? [],
        takenNote: `Já está neste ${place}`,
      });
    },
    onDuplicate: () => {
      if (!dirty || window.confirm('Há alterações não salvas. Deseja duplicar a versão salva?')) onDuplicate();
    },
  };
}
