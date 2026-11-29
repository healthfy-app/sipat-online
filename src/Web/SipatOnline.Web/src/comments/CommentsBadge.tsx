import { useEffect, useState } from 'react';
import { getCommentAttention } from '@/api';

/** Said by whatever changes what waits for the company, so the number in the menu follows without a reload. */
export const commentsChanged = 'sipat:comments-changed';
const EVERY = 5 * 60_000;

/** In the menu, beside "Comentários": how many reported comments and unanswered questions wait for someone of the company. */
export function CommentsBadge() {
  const [count, setCount] = useState(0);
  useEffect(() => {
    let current = true;
    const load = () => getCommentAttention().then(value => { if (current) setCount(value.reported + value.questions); }, () => undefined);
    void load();
    const timer = window.setInterval(() => { if (!document.hidden) void load(); }, EVERY);
    window.addEventListener(commentsChanged, load);
    return () => { current = false; window.clearInterval(timer); window.removeEventListener(commentsChanged, load); };
  }, []);
  if (count === 0) return null;
  return (
    <span className="ml-auto inline-grid min-w-5.5 place-items-center rounded-full bg-signal px-1.5 py-1 text-[0.6875rem] leading-none font-bold tabular-nums text-[#3d2c00]">
      {count > 99 ? '99+' : count}<span className="sr-only"> para ver</span>
    </span>
  );
}
