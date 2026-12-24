import { createContext } from 'react';

/** Where the lines of the side menu are drawn: in the bar itself, or in the panel the phone opens. */
export const MenuPlace = createContext<'bar' | 'sheet'>('bar');
