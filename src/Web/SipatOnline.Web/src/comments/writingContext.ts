import { createContext } from 'react';

/** Each field of the section says whether someone is writing in it: the cursor is there, or words not published yet. */
export const Writing = createContext<(field: string, writing: boolean) => void>(() => undefined);
