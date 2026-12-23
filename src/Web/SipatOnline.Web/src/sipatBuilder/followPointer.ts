import type { Modifier } from '@dnd-kit/core';
import { getEventCoordinates } from '@dnd-kit/utilities';

/**
 * The carried card is smaller than what was grabbed (a whole Título bar is far wider), and it starts at the grabbed
 * element's top-left corner: grabbed from the middle, the card would trail far from the pointer. This keeps the card's
 * icon under the pointer wherever the bar was grabbed. The keyboard has no pointer, so it keeps the plain movement.
 */
const pointerGrip = 28;
export const followPointer: Modifier = ({ activatorEvent, draggingNodeRect, transform }) => {
  const pointer = activatorEvent && draggingNodeRect ? getEventCoordinates(activatorEvent) : null;
  if (!pointer || !draggingNodeRect || activatorEvent instanceof KeyboardEvent) {
    return transform;
  }
  return {
    ...transform,
    x: transform.x + pointer.x - draggingNodeRect.left - pointerGrip,
    y: transform.y + pointer.y - draggingNodeRect.top - draggingNodeRect.height / 2,
  };
};
