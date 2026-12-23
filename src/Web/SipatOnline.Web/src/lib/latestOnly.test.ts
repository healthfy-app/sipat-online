import { describe, expect, it } from 'vitest';
import { latestOnly } from './latestOnly';

describe('only the last question counts', () => {
  it('drops an answer once another was asked for, or everything was forgotten', () => {
    const questions = latestOnly();
    const first = questions.ask();
    const second = questions.ask();
    expect([first(), second()]).toEqual([false, true]);
    questions.forget();
    expect(second()).toBe(false);
  });
});
