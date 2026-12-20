import { afterEach, describe, expect, it, vi } from 'vitest';
import { configureCompanyAdministration } from '@/api';
import { addressBeside, insideCompanyAddress } from './insideCompanyAddress';

const at = (host: string) => vi.stubGlobal('location', { host, hostname: host, origin: `https://${host}` });

describe('the address a company is reached at', () => {
  afterEach(() => { configureCompanyAdministration(null); vi.unstubAllGlobals(); });

  it('is the company’s, not the partner’s, for the manager inside it', () => {
    at('parceiro.sipatonline.com');
    configureCompanyAdministration('company-1');
    expect(insideCompanyAddress('empresa')).toBe('https://empresa.sipatonline.com');
  });

  it('is the company’s for the operation inside it', () => {
    at('ops.sipatonline.com');
    configureCompanyAdministration('company-1');
    expect(insideCompanyAddress('empresa')).toBe('https://empresa.sipatonline.com');
  });

  it('is the one on screen for the company’s own administrator', () => {
    at('empresa.sipatonline.com');
    expect(insideCompanyAddress('empresa')).toBe('https://empresa.sipatonline.com');
  });

  it('changes only the first name', () => {
    at('ops.dev.sipatonline.com');
    expect(addressBeside('empresa')).toBe('https://empresa.dev.sipatonline.com');
  });
});
