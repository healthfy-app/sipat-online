import { useCallback, useEffect, useRef, useState, type RefObject } from 'react';
import type { LearningLessonProgress } from '@/api';

/**
 * What the video on stage is going through (playing, a game over it, someone writing a comment) and the countdown to
 * what comes next. Everything about one video is forgotten when another comes to the stage.
 */
export function useCountdown(selectedLessonId: string | null, selectedLessonRef: RefObject<LearningLessonProgress | null>) {
  const [isPlaying, setIsPlaying] = useState(false);
  // a game is open over the page: the next video waits for it to close before its countdown starts
  const [playingGame, setPlayingGame] = useState(false);
  // the games opened since the video came to the stage, in whatever way: "Próximo" goes on from them
  const [openedGames, setOpenedGames] = useState<readonly string[]>([]);
  const handlePlayingGame = useCallback((activityId: string | null) => {
    setPlayingGame(activityId !== null);
    if (activityId) setOpenedGames(known => [...known, activityId]);
  }, []);
  /** The video on stage ended: what comes next in the list of the day, a video or a game, starts by itself after a countdown. */
  const [goingOn, setGoingOn] = useState(false);
  useEffect(() => { setGoingOn(false); setOpenedGames([]); setIsPlaying(false); }, [selectedLessonId]);
  // who is writing a comment is not taken to the next video: the countdown stops, and does not start
  const commentDrafts = useRef(new Map<string, string>());
  const writingComment = useRef(false);
  // two places to write: the comments under the video and the small box that comes after a like
  const writingIn = useRef({ comments: false, likeBox: false });
  const writingAt = useCallback((place: 'comments' | 'likeBox', writing: boolean) => {
    writingIn.current[place] = writing;
    writingComment.current = writingIn.current.comments || writingIn.current.likeBox;
    if (writing) setGoingOn(false);
  }, []);
  const handleWriting = useCallback((writing: boolean) => writingAt('comments', writing), [writingAt]);
  const handleLikeBoxWriting = useCallback((writing: boolean) => writingAt('likeBox', writing), [writingAt]);

  /** The video ended and counts: the day goes on by itself, unless the person is writing or already left this video. */
  const goOnAfter = useCallback((lessonId: string) => {
    // not at once: a countdown over the finished video, then what comes next in the list starts by itself
    if (selectedLessonRef.current?.id === lessonId && !writingComment.current) setGoingOn(true);
  }, [selectedLessonRef]);

  return {
    isPlaying, setIsPlaying, playingGame, handlePlayingGame, openedGames, setOpenedGames,
    goingOn, setGoingOn, goOnAfter, commentDrafts, handleWriting, handleLikeBoxWriting,
  };
}
