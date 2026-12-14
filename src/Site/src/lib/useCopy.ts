import { useState } from 'react';

/**
 * Copies a text and tells how it went. A browser without a clipboard, or that does not let the page use it, has to say so:
 * whoever pastes what was not copied pays something else, or nothing.
 */
export function useCopy(): [state: 'idle' | 'copied' | 'failed', copy: (text: string) => Promise<void>] {
  const [state, setState] = useState<'idle' | 'copied' | 'failed'>('idle');
  const copy = async (text: string) => {
    try {
      await navigator.clipboard.writeText(text);
      setState('copied');
    } catch {
      setState('failed');
    }
  };
  return [state, copy];
}
