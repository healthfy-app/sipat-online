import { normalize } from '@/sipatBuilder/model';

const palette = ['#2563eb', '#d97706', '#059669', '#7c3aed', '#dc2626', '#0d9488', '#db2777', '#4f46e5'];
const none = '#94a3b8';

/** The same subject always gets the same colour, like the coloured blocks of the sheet. */
export function subjectColor(subject: string): string {
  if (!subject.trim()) return none;
  let hash = 0;
  for (const char of normalize(subject)) hash = (hash * 31 + char.charCodeAt(0)) >>> 0;
  return palette[hash % palette.length];
}
