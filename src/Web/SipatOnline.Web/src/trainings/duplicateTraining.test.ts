import { describe, expect, it } from 'vitest';
import { limits } from '@/lib/limits';
import { copyTitle } from './duplicateTraining';

describe('the name of a copy', () => {
  it('says it is one, however long the name it comes from is', () => {
    expect(copyTitle('SIPAT 2026')).toBe('SIPAT 2026 (cópia)');
    const longest = copyTitle('a'.repeat(limits.trainingTitle));
    expect(longest).toHaveLength(limits.trainingTitle);
    expect(longest).toMatch(/a \(cópia\)$/);
  });

  it('is never cut in the middle of an emoji', () => {
    const before = 'a'.repeat(limits.trainingTitle - ' (cópia)'.length - 1);
    expect(copyTitle(`${before}🦺 e mais`)).toBe(`${before} (cópia)`);
  });
});
