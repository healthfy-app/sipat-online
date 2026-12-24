import { describe, expect, it } from 'vitest';
import { opensWhen } from './dayOpening';
import { brasiliaToday } from '@/access/dates';

describe('when a day opens', () => {
  it('counts the days in Brasília, wherever the device is', () => {
    expect(brasiliaToday(new Date('2026-12-08T02:59:59Z'))).toBe('2026-12-07');
    expect(brasiliaToday(new Date('2026-12-08T03:00:00Z'))).toBe('2026-12-08');
  });

  it('says tomorrow by its name and any other day by its date', () => {
    const monday = new Date('2026-12-07T15:00:00Z');
    expect(opensWhen('2026-12-08', monday)).toBe('amanhã');
    expect(opensWhen('2026-12-10', monday)).toBe('qui, 10/12');
    expect(opensWhen('2027-01-01', new Date('2026-12-31T15:00:00Z'))).toBe('amanhã');
    // its date came and the page has not asked again yet
    expect(opensWhen('2026-12-07', monday)).toBe('hoje');
  });
});
