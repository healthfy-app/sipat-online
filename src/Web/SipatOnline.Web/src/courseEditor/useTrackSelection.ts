import { useEffect, useMemo, useRef, useState } from 'react';
import type { GameModule, PlatformCourse } from '../api';
import { buildTrack, groupTrackByLesson } from './courseTrack';

/** The training in the order it is taken, and the item selected in it. */
export function useTrackSelection(course: PlatformCourse, modules: GameModule[]) {
  const [selectedKey, setSelectedKey] = useState<string | null>(
    () => (course.videos[0] ? `video-${course.videos[0].id}` : null),
  );
  const track = useMemo(() => buildTrack(course, modules), [course, modules]);
  const groups = useMemo(() => groupTrackByLesson(course, track), [course, track]);
  const foundIndex = track.findIndex((item) => item.key === selectedKey);
  // what was selected is gone (taken out of the training): the selection stays at that place of the order
  const lastIndex = useRef(0);
  const selectedIndex = foundIndex >= 0 ? foundIndex : Math.min(lastIndex.current, Math.max(0, track.length - 1));
  useEffect(() => { lastIndex.current = selectedIndex; }, [selectedIndex]);
  const selectedItem = track[selectedIndex];

  return { track, groups, selectedIndex, selectedItem, setSelectedKey };
}
