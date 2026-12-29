import { fireEvent, render, screen } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { chooseWithArrows } from './arrows';

describe('the arrows in a group where one is chosen', () => {
  it('go to the next one and choose it, and are the browser’s when Alt is held', () => {
    const choose = vi.fn();
    render(<div onKeyDown={chooseWithArrows} role="radiogroup">
      {['Liso', 'Cacheado'].map(name => <button aria-checked={false} key={name} onClick={() => choose(name)} role="radio" type="button">{name}</button>)}
    </div>);
    const [first, second] = screen.getAllByRole('radio');
    first.focus();
    expect(fireEvent.keyDown(first, { key: 'ArrowLeft', altKey: true })).toBe(true);
    expect(choose).not.toHaveBeenCalled();
    fireEvent.keyDown(first, { key: 'ArrowRight' });
    expect(choose.mock.calls).toEqual([['Cacheado']]);
    expect(document.activeElement).toBe(second);
  });
});
