import { describe, expect, it } from 'vitest';
import { askOf, densityOf, limitsOf, paramsOf, spans } from './calendarView';

const ask = (query: string) => askOf(new URLSearchParams(query));

describe('what the address asks of the calendar', () => {
  it('is, with nothing in it, the three months that are coming, drawn', () => {
    expect(ask('')).toEqual({ month: null, span: 3, list: false });
    expect(paramsOf({ month: null, span: 3, list: false })).toEqual({});
  });

  it('reads the first month, how many months and the list in the place of the drawing', () => {
    expect(ask('mes=2027-02&meses=12&ver=lista')).toEqual({ month: '2027-02', span: 12, list: true });
  });

  it('takes what somebody typed wrong as not asked', () => {
    expect(ask('mes=2027-13&meses=5&ver=tabela')).toEqual({ month: null, span: 3, list: false });
    expect(ask('mes=amanha&meses=-1')).toEqual({ month: null, span: 3, list: false });
  });

  it.each(spans)('writes an address that reads back the same, with %i months', span => {
    const asked = { month: '2027-02', span, list: true };
    expect(askOf(new URLSearchParams(paramsOf(asked)))).toEqual(asked);
  });
});

describe('the room of a day', () => {
  it('is larger the fewer months are shown, and so is the number of lines that fit', () => {
    expect(spans.map(densityOf)).toEqual(['roomy', 'cozy', 'compact', 'compact']);
    expect(limitsOf.roomy.most).toBeGreaterThan(limitsOf.cozy.most);
    expect(limitsOf.cozy.most).toBeGreaterThan(limitsOf.compact.most);
  });
});
