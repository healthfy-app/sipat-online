import type { LessonGroup } from './courseTrack';
import type { EditorLocks, OutlineActions } from './outlineContract';
import OutlineGroupAdd from './OutlineGroupAdd';
import OutlineGroupHeader from './OutlineGroupHeader';
import OutlineItem from './OutlineItem';

/** A título of the list: its name and arrows, its videos and games, and what can be added at its end. */
export default function OutlineGroup({ group, groupIndex, groupCount, isCollapsed, onToggle, selectedKey, flatItems, flatVideoIds, busy, gridBusy, actBusy, locks, actions }: {
  group: LessonGroup; groupIndex: number; groupCount: number; isCollapsed: boolean; onToggle: () => void; selectedKey: string | null;
  /** Every item and every video of the training in order. */
  flatItems: LessonGroup['items']; flatVideoIds: string[];
  busy: boolean; gridBusy: boolean; actBusy: boolean; locks: EditorLocks; actions: OutlineActions;
}) {
  // an arrow stops at the first place of the first título and at the last of the last one: a título with no videos is a place too
  const endsOf = (item: LessonGroup['items'][number]) => {
    const [index, last] = item.kind === 'video' ? [flatVideoIds.indexOf(item.video.id), flatVideoIds.length - 1] : [flatItems.indexOf(item), flatItems.length - 1];
    return { atStart: groupIndex === 0 && index === 0, atEnd: groupIndex === groupCount - 1 && index === last };
  };
  return (
    <section aria-label={group.title} className="grid gap-0.5" data-no-translate="hints">
      <OutlineGroupHeader actions={actions} gridBusy={gridBusy} group={group} groupCount={groupCount} groupIndex={groupIndex} isCollapsed={isCollapsed} onToggle={onToggle} />
      {!isCollapsed && (
        <div className="ml-4 grid gap-0.5 border-l border-border pl-2">
          <ol aria-label={`Vídeos de ${group.title}`} className="m-0 mt-1 grid list-none gap-0.5 p-0">
            {group.items.map((item) => (
              <OutlineItem {...endsOf(item)} actBusy={actBusy} actions={actions} gridBusy={gridBusy} item={item} key={item.key} selected={item.key === selectedKey} />
            ))}
          </ol>
          <OutlineGroupAdd actBusy={actBusy} actions={actions} busy={busy} gridBusy={gridBusy} group={group} locks={locks} />
        </div>
      )}
    </section>
  );
}
