import { Heart } from 'lucide-react';
import { motion, useReducedMotion } from 'motion/react';
import { useState } from 'react';
import type { VideoComment } from '@/api';
import type { CommentWriting } from '@/learning/door/learnerDoor';
import { plural } from '@/lib/format';
import { cn } from '@/lib/utils';
import { easeOut } from '@/ui/motion';
import { heartRed, pressable } from './commentStyles';

/** The heart of a comment: a tap likes it (with a small pop), another takes the like back. The number says how many liked it. */
export function CommentHeart({ item, onLike }: { item: VideoComment; onLike: CommentWriting['like'] }) {
  const reduced = useReducedMotion();
  const [state, setState] = useState({ liked: item.liked ?? false, likes: item.likes ?? 0 });
  const [busy, setBusy] = useState(false);
  const [popped, setPopped] = useState(0);
  const toggle = async () => {
    if (busy) return;
    const before = state;
    const liked = !state.liked;
    setState({ liked, likes: Math.max(0, state.likes + (liked ? 1 : -1)) });
    if (liked) setPopped(value => value + 1);
    setBusy(true);
    try { setState(await onLike(item.id, liked)); } catch { setState(before); } finally { setBusy(false); }
  };
  return <button aria-label={state.liked ? `Você curtiu. Tocar desfaz a curtida${state.likes > 1 ? ` (${state.likes} curtidas)` : ''}` : `Curtir o comentário${state.likes ? ` (${state.likes} curtidas)` : ''}`}
    aria-pressed={state.liked} onClick={() => void toggle()} type="button"
    className={cn(pressable, 'min-h-10! gap-1.5 rounded-full border-transparent px-2.5 text-sm!',
      state.liked ? 'bg-heart/10 text-heart-deep hover:not-disabled:bg-heart/16' : 'bg-transparent text-muted-foreground hover:not-disabled:bg-secondary hover:not-disabled:text-foreground')}>
    <motion.span animate={popped && state.liked && !reduced ? { scale: [1, 1.4, 0.9, 1] } : { scale: 1 }} className="grid place-items-center" key={popped}
      transition={{ duration: 0.4, ease: easeOut }}>
      <Heart aria-hidden="true" className="size-4" fill={state.liked ? heartRed : 'none'} stroke={state.liked ? heartRed : 'currentColor'} strokeWidth={2.25} />
    </motion.span>
    {state.likes > 0 ? <span className="tabular-nums">{state.likes.toLocaleString('pt-BR')}</span> : <span>Curtir</span>}
  </button>;
}

/** How many liked a comment, for who only reads it. */
export function CommentLikes({ likes }: { likes: number }) {
  if (likes === 0) return null;
  return <p className="m-0 inline-flex items-center gap-1.5 text-sm font-semibold text-muted-foreground tabular-nums">
    <Heart aria-hidden="true" className="size-4" strokeWidth={2.25} />{plural(likes, 'curtida', 'curtidas')}
  </p>;
}
