import { describe, expect, it } from 'vitest';
import { asText, csv } from './csv';

describe('csv', () => {
  it('never hands a spreadsheet a formula', () => {
    for (const value of ['=1+1', '+55', '-2', '@soma', '\tx']) expect(asText(value)).toBe(`'${value}`);
    expect(asText('Ana = Maria')).toBe('Ana = Maria');
    expect(csv([['=HYPERLINK("x")', 'a;b', null]])).toBe('\uFEFF"\'=HYPERLINK(""x"")";"a;b";""');
  });
});
