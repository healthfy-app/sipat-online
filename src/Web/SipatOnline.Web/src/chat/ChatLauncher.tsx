import { LifeBuoy, MessageCircle } from 'lucide-react';
import { cn } from '@/lib/utils';

/** The green round button at the bottom right that opens the chat, with what is new in it. */
export function ChatLauncher({ unread, alone, groups, aboveBottomBar, onOpen }: {
  unread: number;
  /** Who has nothing here but the help. */
  alone: boolean;
  /** The company has the groups on. */
  groups: boolean;
  aboveBottomBar: boolean;
  onOpen: () => void;
}) {
  return (
    <button
      aria-label={unread > 0 ? `Abrir o chat, ${unread} ${unread === 1 ? 'novidade' : 'novidades'}` : 'Abrir o chat'}
      className={cn(
        'fixed right-4 bottom-4 z-40 grid size-14 cursor-pointer place-items-center rounded-full border-0 bg-sipat p-0 text-white',
        'shadow-[0_10px_28px_-8px_--alpha(var(--color-ink)/55%)] transition-[transform,background-color] duration-200 ease-out',
        'hover:bg-sipat-deep motion-safe:hover:scale-105 active:scale-95 motion-safe:animate-rise-in',
        'focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-sipat',
        'max-[680px]:right-3 max-[680px]:size-11',
        aboveBottomBar && 'max-[680px]:bottom-18',
        // never on paper, nor over the controls of the full screen editor
        'print:hidden in-[html:has([data-course-editor])]:hidden',
      )}
      onClick={onOpen}
      title={alone ? 'Pedir ajuda' : undefined}
      type="button"
    >
      {groups ? <MessageCircle aria-hidden="true" className="size-6.5" strokeWidth={2.1} /> : <LifeBuoy aria-hidden="true" className="size-6.5" strokeWidth={2.1} />}
      {unread > 0 && (
        <span className="absolute -top-1 -right-1 grid min-w-5.5 place-items-center rounded-full bg-signal px-1.5 py-0.5 text-[0.6875rem] font-bold leading-none text-on-signal ring-2 ring-white">
          {unread > 99 ? '99+' : unread}
        </span>
      )}
    </button>
  );
}
