import { describe, expect, it } from 'vitest';
import { pageShape } from './vitals';

describe('pageShape', () => {
  it('keeps the screen and drops what identifies a record', () => {
    expect(pageShape('/learning/treinamentos/3F2C1E9A-1B2C-4D5E-8F90-A1B2C3D4E5F6')).toBe('/learning/treinamentos/{id}');
    expect(pageShape('/platform/companies/123/ranking')).toBe('/platform/companies/{id}/ranking');
  });

  it('is never longer than four parts', () => {
    expect(pageShape('/a/b/c/d/e/f')).toBe('/a/b/c/d');
    expect(pageShape('/')).toBe('/');
  });
});
