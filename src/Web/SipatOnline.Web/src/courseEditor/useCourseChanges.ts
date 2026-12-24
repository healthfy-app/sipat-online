import { useState } from 'react';
import {
  setPlatformCourseModules, setPlatformCourseStructure, setVideoCheckpoints,
  type CourseLessonDraft, type CourseModulePlacement, type PlatformCourse,
} from '../api';
import type { EditorLocks } from './outlineContract';
import { addLesson, addVideoToLesson, toDrafts } from './courseStructure';
import type { GameTarget } from './GamePickerDialog';
import { getErrorMessage } from '@/lib/errorMessage';

/**
 * What is saved as it changes: the títulos and videos, and the games on the training or inside a video. A plan that
 * holds one of them offers the upgrade instead of saving.
 */
export function useCourseChanges({ course, locks, onChanged, onError, onSelect }: {
  course: PlatformCourse;
  locks?: EditorLocks;
  onChanged: (message: string, delivers?: boolean) => Promise<void>;
  onError: (message: string) => void;
  /** Selects the item of the list by its key. */
  onSelect: (key: string) => void;
}) {
  const [isMediaBusy, setIsMediaBusy] = useState(false);
  const [activeDialog, setActiveDialog] = useState<'video' | null>(null);
  const [addTarget, setAddTarget] = useState<string | null>(null);
  const [gameTarget, setGameTarget] = useState<GameTarget | null>(null);

  /** On a plan that holds it, what was tried is not kept: it offers the upgrade instead. Says whether it did. */
  function held(what: 'details' | 'grid' | 'activities'): boolean {
    if (!locks?.[what] || !locks.onLocked) return false;
    setActiveDialog(null);
    setGameTarget(null);
    locks.onLocked(what === 'activities' ? 'games' : what === 'details' ? 'cover' : 'grid');
    return true;
  }

  async function changeStructure(drafts: CourseLessonDraft[], message: string) {
    if (held('grid')) return;
    onError('');
    setIsMediaBusy(true);
    try {
      await setPlatformCourseStructure(course.id, drafts);
      await onChanged(message);
      setActiveDialog(null);
    } catch (changeError) {
      onError(getErrorMessage(changeError));
    } finally {
      setIsMediaBusy(false);
    }
  }

  const drafts = () => toDrafts(course);

  /**
   * The training's activities, saved as given (moved or one taken out). A game is known in the list by its place among
   * the training's games, which such a change moves: `reselect` puts the selection back on the right one.
   */
  async function saveActivities(placements: CourseModulePlacement[], message: string, reselect: () => void) {
    if (held('activities')) return;
    onError('');
    setIsMediaBusy(true);
    try {
      await setPlatformCourseModules(course.id, placements);
      await onChanged(message);
      reselect();
    } catch (activityError) {
      onError(getErrorMessage(activityError));
    } finally {
      setIsMediaBusy(false);
    }
  }

  /** The games that stop a video, saved as given. */
  async function saveCheckpoints(videoId: string, items: { timeMilliseconds: number; moduleId: string }[], message: string) {
    if (held('activities')) return;
    onError('');
    setIsMediaBusy(true);
    try {
      await setVideoCheckpoints(course.id, videoId, items);
      await onChanged(message);
    } catch (checkpointError) {
      onError(getErrorMessage(checkpointError));
    } finally {
      setIsMediaBusy(false);
    }
  }

  async function addActivity(moduleId: string, timeMilliseconds?: number) {
    if (!gameTarget) return;
    onError('');
    setIsMediaBusy(true);
    try {
      if (gameTarget.kind === 'during') {
        const video = course.videos.find((item) => item.id === gameTarget.videoId);
        const items = [...(video?.checkpoints ?? []), { timeMilliseconds: timeMilliseconds ?? 1000, moduleId }].sort((a, b) => a.timeMilliseconds - b.timeMilliseconds);
        await setVideoCheckpoints(course.id, gameTarget.videoId, items);
        await onChanged('O jogo foi colocado no meio do vídeo.');
      } else {
        await setPlatformCourseModules(course.id, [...course.modules, { moduleId, afterVideoCount: gameTarget.position }]);
        await onChanged('O jogo entrou no treinamento. Use as setas da lista para mudar o lugar.');
        // the new game shows on the preview, selected in the list with its arrows at hand
        onSelect(`activity-${course.modules.length}-${moduleId}`);
      }
      setGameTarget(null);
    } catch (activityError) {
      onError(getErrorMessage(activityError));
    } finally {
      setIsMediaBusy(false);
    }
  }

  function linkVideo(videoId: string) {
    const current = drafts();
    const base = current.length > 0 ? current : addLesson([]);
    const target = base.some((lesson) => lesson.id === addTarget) ? addTarget : base[base.length - 1].id;
    void changeStructure(addVideoToLesson(base, target, videoId), 'O vídeo foi vinculado ao treinamento.');
  }

  function openDialog(dialog: 'video') {
    onError('');
    setActiveDialog(dialog);
  }

  return {
    isMediaBusy, setIsMediaBusy, activeDialog, setActiveDialog, setAddTarget, gameTarget, setGameTarget,
    held, changeStructure, drafts, saveActivities, saveCheckpoints, addActivity, linkVideo, openDialog,
  };
}
