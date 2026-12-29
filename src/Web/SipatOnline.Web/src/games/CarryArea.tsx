import { useState, type ReactNode } from 'react';
import { createPortal } from 'react-dom';
import {
  defaultDropAnimationSideEffects, DndContext, DragOverlay, PointerSensor, useSensor, useSensors, type ClientRect, type CollisionDetection, type DropAnimation, type Modifier,
} from '@dnd-kit/core';
import { CSS } from '@dnd-kit/utilities';

const middle = (box: ClientRect) => ({ x: box.left + box.width / 2, y: box.top + box.height / 2 });

/** Over the place its own middle is in, wherever it was held by. */
const byItsMiddle: CollisionDetection = ({ collisionRect, droppableContainers, droppableRects }) => {
  const { x, y } = middle(collisionRect);
  const under = droppableContainers.find(({ id }) => {
    const box = droppableRects.get(id);
    return !!box && x >= box.left && x <= box.right && y >= box.top && y <= box.bottom;
  });
  return under ? [{ id: under.id }] : [];
};

/** Held by its middle, so that what is over a place is what the mouse points at; a finger would cover it: it goes a little above. */
const heldByItsMiddle: Modifier = ({ activatorEvent, draggingNodeRect, transform }) => {
  if (!(activatorEvent instanceof PointerEvent) || !draggingNodeRect) return transform;
  const { x, y } = middle(draggingNodeRect);
  return { ...transform, x: transform.x + activatorEvent.clientX - x, y: transform.y + activatorEvent.clientY - y - (activatorEvent.pointerType === 'touch' ? 30 : 0) };
};

/** What did not stay goes back to where it was picked up, at the size it has there. */
const goBack: DropAnimation = {
  duration: 240,
  easing: 'cubic-bezier(0.16, 1, 0.3, 1)',
  keyframes({ active, dragOverlay, transform: { initial } }) {
    const home = middle(active.rect);
    const now = middle(dragOverlay.rect);
    const size = active.rect.width / dragOverlay.rect.width;
    return [
      { transform: CSS.Transform.toString(initial) },
      { transform: CSS.Transform.toString({ x: initial.x + home.x - now.x, y: initial.y + home.y - now.y, scaleX: size, scaleY: size }) },
    ];
  },
  sideEffects: defaultDropAnimationSideEffects({ styles: { active: { opacity: '0' } } }),
};

/** The games are played by the keys in another way (choose it, then choose its place) and say so themselves. */
const silent = () => undefined;
const quiet = { announcements: { onDragStart: silent, onDragOver: silent, onDragEnd: silent, onDragCancel: silent }, screenReaderInstructions: { draggable: '' } };

/** What was let go: over which place, and how far from the middle of it, in the size of the place. */
export interface Drop { id: string; place: string | null; from: { x: number; y: number } }

/**
 * Where something is carried to its place by the finger or the mouse (useDraggable and useDroppable inside). `carried` is
 * drawn over the whole page, so no box of the game cuts it; `onDrop` tells whether it stays where it was let go.
 */
export function CarryArea({ carried, onPick, onDrop, children }: {
  carried: ReactNode; onPick: (id: string | null) => void; onDrop: (drop: Drop) => boolean; children: ReactNode;
}) {
  const [stayed, setStayed] = useState(false);
  const sensors = useSensors(useSensor(PointerSensor, { activationConstraint: { distance: 6 } }));
  return <DndContext accessibility={quiet} collisionDetection={byItsMiddle} modifiers={[heldByItsMiddle]} sensors={sensors}
    onDragCancel={() => onPick(null)}
    onDragEnd={({ active, over }) => {
      const box = active.rect.current.translated;
      const from = box && over ? { x: (middle(box).x - middle(over.rect).x) / over.rect.width, y: (middle(box).y - middle(over.rect).y) / over.rect.height } : { x: 0, y: 0 };
      onPick(null);
      setStayed(onDrop({ id: String(active.id), place: over ? String(over.id) : null, from }));
    }}
    onDragStart={({ active }) => onPick(String(active.id))}>
    {children}
    {createPortal(<DragOverlay className="cursor-grabbing font-rank text-base leading-normal" dropAnimation={stayed ? null : goBack} zIndex={1100}>{carried}</DragOverlay>, document.body)}
  </DndContext>;
}
