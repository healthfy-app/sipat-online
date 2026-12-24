import { useMemo, useState } from 'react';
import { useResetOn } from './useResetOn';

/**
 * The rows picked in a list that comes in pages. Only what is on screen is ever picked, so an action never reaches a row
 * out of sight: `keys` name the list on screen (search, filters, page), and another one starts with nothing picked.
 */
export function useShownSelection(shownIds: readonly string[], keys: readonly unknown[]) {
  const [picked, setSelected] = useState<Set<string>>(() => new Set());
  useResetOn(keys, () => setSelected(new Set()));
  // a row that left the screen on its own (read again, renamed) is not acted on either
  const selected = useMemo(() => new Set(shownIds.filter(id => picked.has(id))), [shownIds, picked]);
  return { selected, setSelected };
}
