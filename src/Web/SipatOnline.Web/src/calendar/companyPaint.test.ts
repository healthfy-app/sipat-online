import { describe, expect, it } from 'vitest';
import { colorContrast } from '@/branding';
import { calendarCompany as company } from '@/test/calendarSample';
import { colors } from '@/ui/colors';
import { companyColors } from './companyColors';
import { colorOf, paintOf, paintStyle } from './companyPaint';

const almostWhite = '#fffbeb';
const dark = '#111827';
const light = '#fde047';

describe('the colour of a company on the calendar', () => {
  it('is one of ours, by the order the company came in, when it chose none', () => {
    expect(colorOf(company('a', { arrival: 0 }))).toBe(companyColors[0]);
    expect(colorOf(company('b', { arrival: 3 }))).toBe(companyColors[3]);
    // the company after the last colour takes the first again
    expect(colorOf(company('c', { arrival: companyColors.length }))).toBe(companyColors[0]);
    expect(colorOf(company('d', { arrival: 1, color: 'verde' }))).toBe(companyColors[1]);
  });

  it('is the one it chose, whenever it came', () => {
    expect(colorOf(company('a', { arrival: 5, color: dark.toUpperCase() }))).toBe(dark);
  });
});

describe('the paint of a company', () => {
  it.each([...companyColors, dark, light, almostWhite])('shows %s on the white of the page, with a wash that is still a colour', color => {
    const paint = paintOf(company('a', { color }));
    const onWhite = (one: string) => colorContrast(one, colors.white);
    expect(onWhite(paint.fill)).toBeGreaterThanOrEqual(2);
    expect(onWhite(paint.wash)).toBeGreaterThanOrEqual(1.2);
    expect(onWhite(paint.wash)).toBeLessThan(onWhite(paint.fill));
    // what is written over the fill is read
    expect(colorContrast(paint.ink, paint.fill)).toBeGreaterThanOrEqual(3.5);
  });

  it('darkens a colour that is almost white until it is seen', () => {
    expect(paintOf(company('a', { color: almostWhite })).fill).not.toBe(almostWhite);
    expect(paintOf(company('a', { color: dark })).fill).toBe(dark);
  });

  it('writes in white over a dark colour and in ink over a light one', () => {
    expect(paintOf(company('a', { color: dark })).ink).toBe(colors.white);
    expect(paintOf(company('a', { color: light })).ink).toBe(colors.ink);
  });

  it('goes to the classes as the three variables they read', () => {
    expect(paintStyle({ fill: dark, wash: light, ink: almostWhite })).toEqual({ '--company': dark, '--company-wash': light, '--company-ink': almostWhite });
  });
});
