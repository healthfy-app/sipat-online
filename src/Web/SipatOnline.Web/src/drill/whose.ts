import { createContext, useContext, useEffect } from 'react';

/** Somebody's name for the top of the panel, and what goes under it. */
export interface Whose { title: string; description?: string }

/** How what is on the panel tells it whose record this is. */
export const SayWhose = createContext<(whose: Whose) => void>(() => undefined);

/** A step that only knows whose it is after reading it says so here, and the panel puts the name on top. */
export function useWhose(title: string | undefined, description?: string) {
  const say = useContext(SayWhose);
  useEffect(() => { if (title) say({ title, description }); }, [say, title, description]);
}
