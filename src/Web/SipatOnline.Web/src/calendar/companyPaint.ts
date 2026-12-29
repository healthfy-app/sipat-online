import type { CSSProperties } from 'react';
import type { CalendarCompany } from '@/api';
import { colorContrast, isBrandColor, mixColors, shownPrimary } from '@/branding';
import { colors } from '@/ui/colors';
import { companyColors } from './companyColors';

/**
 * What a company is painted with on the calendar: `fill` on the days of its training, `wash` on the days the training is
 * only open, and `ink` for what is written over the fill.
 */
export interface Paint { fill: string; wash: string; ink: string }

/** A mark has to be seen on the white of the page: a company whose colour is almost white is painted a little darker. */
const leastOnWhite = 2;
/** The wash is the same colour with white in it, and still a colour beside the page. */
const leastWashOnWhite = 1.2;
/** White is written over a colour from here on; over a lighter one the dark ink reads better. */
const leastForWhiteInk = 3.5;

/** A company chose no colour when the portal itself shows another one in the place of what is kept. */
const choseNone = (color: string): boolean => !isBrandColor(color) || shownPrimary(color) !== color;

/**
 * The colour of a company: the one it chose, else one of ours by the order it came in, which is the same in any month and
 * whatever is filtered: the colour is of the company, never of its place on the screen.
 */
export function colorOf(company: Pick<CalendarCompany, 'color' | 'arrival'>): string {
  return choseNone(company.color) ? companyColors[company.arrival % companyColors.length] : company.color.toLowerCase();
}

export function paintOf(company: Pick<CalendarCompany, 'color' | 'arrival'>): Paint {
  let fill = colorOf(company);
  while (colorContrast(fill, colors.white) < leastOnWhite) fill = mixColors(fill, colors.black, 0.9);

  let share = 0.22;
  let wash = mixColors(fill, colors.white, share);
  while (colorContrast(wash, colors.white) < leastWashOnWhite && share < 0.52) {
    share += 0.06;
    wash = mixColors(fill, colors.white, share);
  }

  return { fill, wash, ink: colorContrast(fill, colors.white) >= leastForWhiteInk ? colors.white : colors.ink };
}

/** The paint as the classes of the calendar read it. */
export const paintStyle = (paint: Paint): CSSProperties => ({
  '--company': paint.fill,
  '--company-wash': paint.wash,
  '--company-ink': paint.ink,
} as CSSProperties);
