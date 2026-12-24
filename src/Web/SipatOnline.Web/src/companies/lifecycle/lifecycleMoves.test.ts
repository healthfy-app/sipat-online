import { describe, expect, it } from 'vitest';
import { landing, lifecycleMove, movesOf } from './lifecycleMoves';
import type { Stage } from './lifecycleStage';

const today = '2027-01-10';
const company = (over: Partial<Parameters<typeof lifecycleMove>[0]> = {}) => ({ isActive: true, accessUntil: null, isDemo: false, ...over });
const open = company({ accessUntil: '2027-02-09' });
const soon = company({ accessUntil: '2027-01-12' });
const closed = company({ accessUntil: '2027-01-05' });
const noTerm = company();
const waiting = company({ isActive: false, entry: 'Waiting' });
const inactive = company({ isActive: false, accessUntil: '2027-02-09' });
const targets = (moving: Parameters<typeof movesOf>[0]) => Object.fromEntries(movesOf(moving, today).map(({ to, move }) => [to, move]));

describe('lifecycleMove', () => {
  it('gives a company with no term a date', () => {
    expect(targets(noTerm)).toEqual({ open: 'open', inactive: 'deactivate' });
  });

  it('extends an open company, closes it today or takes its term away', () => {
    expect(targets(open)).toEqual({ open: 'extend', closed: 'close', noTerm: 'clear', inactive: 'deactivate' });
    expect(targets(soon)).toEqual({ open: 'extend', closed: 'close', noTerm: 'clear', inactive: 'deactivate' });
  });

  it('reopens a closed company, or takes its term away', () => {
    expect(targets(closed)).toEqual({ open: 'reopen', noTerm: 'clear', inactive: 'deactivate' });
  });

  it('lets in or keeps out a company that waits, as Pendentes does', () => {
    expect(targets(waiting)).toEqual({ open: 'letIn', inactive: 'block' });
  });

  it('turns an inactive company back on where its date puts it', () => {
    expect(targets(inactive)).toEqual({ open: 'reactivate' });
    expect(targets(company({ isActive: false }))).toEqual({ noTerm: 'reactivate' });
    expect(targets(company({ isActive: false, accessUntil: '2027-01-05' }))).toEqual({ closed: 'reactivate' });
    expect(landing(company({ isActive: false, accessUntil: '2027-01-12' }), today)).toBe('open');
  });

  it('lets nobody into the waiting ones, nor into the last seven days', () => {
    for (const moving of [open, soon, closed, noTerm, inactive]) {
      expect(lifecycleMove(moving, today, 'waiting')).toBeNull();
      expect(lifecycleMove(moving, today, 'soon')).toBeNull();
    }
  });

  it('refuses the moves the rules do not have', () => {
    const refused: [Parameters<typeof lifecycleMove>[0], Stage][] = [
      [noTerm, 'closed'], [soon, 'soon'], [noTerm, 'noTerm'], [closed, 'closed'], [waiting, 'noTerm'], [waiting, 'closed'], [inactive, 'closed'], [inactive, 'noTerm'],
    ];
    for (const [moving, to] of refused) expect(lifecycleMove(moving, today, to)).toBeNull();
  });

  it('moves the date of a demonstration like any other, but never closes it', () => {
    expect(targets({ ...open, isDemo: true })).toEqual({ open: 'extend', noTerm: 'clear', inactive: 'deactivate' });
    expect(targets({ ...noTerm, isDemo: true })).toEqual({ open: 'open', inactive: 'deactivate' });
    expect(targets({ ...closed, isDemo: true })).toEqual({ open: 'reopen', noTerm: 'clear', inactive: 'deactivate' });
    expect(lifecycleMove({ ...soon, isDemo: true }, today, 'closed')).toBeNull();
  });
});
