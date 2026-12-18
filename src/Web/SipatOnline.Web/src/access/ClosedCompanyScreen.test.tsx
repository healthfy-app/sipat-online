import { cleanup, render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import ClosedCompanyScreen from './ClosedCompanyScreen';

afterEach(cleanup);

describe('closed screen', () => {
  it('says when the SIPAT ended and lets the person leave', async () => {
    const onSignOut = vi.fn();
    render(<ClosedCompanyScreen accessUntil="2027-01-15" company="Aurora" onSignOut={onSignOut} />);
    expect(screen.getByText('A SIPAT da Aurora terminou em 15/01/2027.')).toBeVisible();
    await userEvent.click(screen.getByRole('button', { name: 'Sair' }));
    expect(onSignOut).toHaveBeenCalledOnce();
  });
});
