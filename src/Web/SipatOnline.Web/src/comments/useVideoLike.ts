import { useEffect, useState } from 'react';
import type { VideoLike } from '@/api';
import { useLearnerDoor } from '@/learning/door/useLearnerDoor';
import { sayError } from '@/lib/errorMessage';

/** The participant's like on one video: what the server says, the tap answered at once, and what the tap opens. */
export function useVideoLike(trackId: string, lessonId: string) {
  const { likes } = useLearnerDoor();
  const [state, setState] = useState<VideoLike | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [asking, setAsking] = useState(false);
  // a new like plays the burst once; coming back to a video already liked shows it still
  const [popped, setPopped] = useState(0);

  useEffect(() => {
    let current = true;
    likes.of(trackId, lessonId).then(loaded => { if (current) setState(loaded); }, () => undefined);
    return () => { current = false; };
  }, [likes, trackId, lessonId]);

  const toggle = async () => {
    if (busy || !state) return;
    const liked = !state.liked;
    const before = state;
    // the tap answers at once; the server confirms, or the button goes back as it was. A like taken back takes its comment.
    setState({ liked, count: Math.max(0, state.count + (liked ? 1 : -1)), comment: liked ? state.comment : null });
    setError('');
    if (liked) setPopped(value => value + 1);
    // every like whose comment is empty asks for it
    setAsking(liked && !state.comment);
    setBusy(true);
    try {
      setState(await likes.save(trackId, lessonId, liked));
    } catch (failure) {
      setState(before);
      setAsking(false);
      setError(sayError(failure));
    } finally { setBusy(false); }
  };

  return { state, setState, error, asking, setAsking, popped, toggle };
}
