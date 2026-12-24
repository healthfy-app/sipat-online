import { MoreHorizontal } from 'lucide-react';
import { readsChatOnly, type ChatMessage } from '@/api';
import { MessageActions, type MessageTools } from './MessageActions';
import { Bubble, DayMark, sameDay } from './parts';

/** A message of the group, under the day it begins when it does, with its options when they are open. */
export function GroupMessage({ item, previous, moderates, open, onToggle, tools }: {
  item: ChatMessage; previous: ChatMessage | undefined; moderates: boolean; open: boolean; onToggle: () => void; tools: MessageTools;
}) {
  const first = !previous || previous.authorId !== item.authorId || previous.fromOperation !== item.fromOperation || !sameDay(previous.sentAt, item.sentAt);
  return (
    <div className="contents">
      {(!previous || !sameDay(previous.sentAt, item.sentAt)) && <DayMark at={item.sentAt} />}
      <Bubble author={item.author} body={item.body} first={first} mine={item.mine} operation={item.fromOperation} picture={item.picture} removed={item.removed} sentAt={item.sentAt}>
        {!item.removed && !readsChatOnly() && (
          <button aria-expanded={open} aria-label={`Opções da mensagem de ${item.mine ? 'você' : item.author}`}
            className="grid size-8 shrink-0 cursor-pointer place-items-center self-center rounded-full border-0 bg-transparent p-0 text-ink-soft transition-colors hover:bg-white hover:text-moss-757 focus-visible:opacity-100 focus-visible:outline-2 focus-visible:outline-ring"
            onClick={onToggle} type="button">
            <MoreHorizontal aria-hidden="true" className="size-4" />
          </button>
        )}
      </Bubble>
      {open && <MessageActions item={item} moderates={moderates} tools={tools} />}
    </div>
  );
}
