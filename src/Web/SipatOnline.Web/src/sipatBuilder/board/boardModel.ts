import type { CSSProperties } from 'react';
import { partWord } from '@/trainings/partWord';
import { weekDays } from './EmptyDays';
import type { Catalog, DaySlots } from '@/sipatBuilder/model';

/** The columns of the board: up to 7 days always fit the width of the page; beyond that they keep a minimum width and scroll. */
export function boardLayout(days: number, canAddDay: boolean) {
  const fits = days <= 7;
  const columns = Math.max(days, weekDays);
  return { '--columns': `repeat(${columns}, ${!fits ? 'minmax(11rem, 1fr)' : days < weekDays ? 'minmax(9.5rem, 1fr)' : 'minmax(0, 1fr)'})${canAddDay ? ' 3.5rem' : ''}` } as CSSProperties;
}

/** "Dia" when the training has dates, "Módulo" when none of its parts has one; a template, which never has dates, says "Dia". */
export const boardWord = (days: DaySlots[], undated: boolean) => (undated ? 'Dia' : partWord(days.map(day => day.date)));

/** Personalized grid: the assuntos of the videos are only filters; Bronze picks a ready training per day. */
export const boardThemes = (catalog: Catalog, canCustomizeGrid: boolean) => (canCustomizeGrid ? (catalog.filters ?? []) : catalog.subjects.filter(subject => subject.id !== 'none'));
