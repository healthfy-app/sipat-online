import { describe, expect, it } from 'vitest';
import { dateOrNull, excelDay } from './excelValues';

describe('the dates of the Excel report', () => {
  it('writes an instant near midnight with the Brasília day and clock, whatever the browser zone', () => {
    const zone = process.env.TZ;
    try {
      for (const browser of ['Europe/Lisbon', 'Pacific/Kiritimati', 'America/Sao_Paulo']) {
        process.env.TZ = browser;
        expect(dateOrNull('2026-12-08T02:30:00Z')?.toISOString()).toBe('2026-12-07T23:30:00.000Z');
        expect(excelDay('2026-12-08').toISOString()).toBe('2026-12-08T00:00:00.000Z');
      }
    } finally {
      if (zone === undefined) delete process.env.TZ;
      else process.env.TZ = zone;
    }
  });
});
