import { describe, expect, it } from 'vitest';
import { lifecycleStage } from './lifecycleStage';

const today = '2027-01-10';
const company = (over: Partial<Parameters<typeof lifecycleStage>[0]> = {}) => ({ isActive: true, accessUntil: null, ...over });

describe('lifecycleStage', () => {
  it('puts a company that was turned off among the inactive ones', () => {
    expect(lifecycleStage(company({ isActive: false, accessUntil: '2027-03-01' }), today)).toBe('inactive');
  });

  it('puts a company whose boleto waits for the operation among the waiting ones, though it is off until let in', () => {
    expect(lifecycleStage(company({ isActive: false, entry: 'Waiting' }), today)).toBe('waiting');
    expect(lifecycleStage(company({ isActive: false, entry: 'Blocked' }), today)).toBe('inactive');
  });

  it('puts an active company with no date among the ones with no term', () => {
    expect(lifecycleStage(company(), today)).toBe('noTerm');
    expect(lifecycleStage(company({ accessUntil: undefined }), today)).toBe('noTerm');
  });

  it('keeps the last day open, and closes the company the day after', () => {
    expect(lifecycleStage(company({ accessUntil: today }), today)).toBe('soon');
    expect(lifecycleStage(company({ accessUntil: '2027-01-09' }), today)).toBe('closed');
  });

  it('warns from seven days before the end, and not before', () => {
    expect(lifecycleStage(company({ accessUntil: '2027-01-17' }), today)).toBe('soon');
    expect(lifecycleStage(company({ accessUntil: '2027-01-18' }), today)).toBe('open');
  });
});
