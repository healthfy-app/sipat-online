import { describe, expect, it } from 'vitest';
import { isKey, keyFrom, reservedKeys } from './address';

describe('the address of a portal', () => {
  it('comes from the name of the company', () => {
    expect(keyFrom('Boa Safra Alimentos')).toBe('boa-safra-alimentos');
    expect(keyFrom('  Ação & Cia. ')).toBe('acao-cia');
    expect(keyFrom(`${'a'.repeat(62)} b`)).toBe('a'.repeat(62));
  });

  it('follows the rule of the platform and leaves its own names alone', () => {
    expect(isKey('boa-safra')).toBe(true);
    expect(['-a', 'a-', 'A', 'a b', ''].some(isKey)).toBe(false);
    expect(reservedKeys.some(isKey)).toBe(false);
  });
});
