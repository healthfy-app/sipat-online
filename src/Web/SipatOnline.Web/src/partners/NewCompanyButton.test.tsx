import { act, cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, expect, it, vi } from 'vitest';
import { partnerPurchasePage } from './api';
import NewCompanyButton from './NewCompanyButton';

vi.mock('./api', () => ({ partnerPurchasePage: vi.fn() }));
afterEach(() => { cleanup(); vi.resetAllMocks(); });

it('is free again when the browser shows the kept page on "back"', async () => {
  vi.mocked(partnerPurchasePage).mockReturnValue(new Promise(() => {}));
  render(<NewCompanyButton />);
  fireEvent.click(screen.getByRole('button', { name: 'Nova empresa' }));
  expect(screen.getByRole('button', { name: 'Abrindo o pagamento...' })).toBeDisabled();

  act(() => { window.dispatchEvent(Object.assign(new Event('pageshow'), { persisted: true })); });

  expect(screen.getByRole('button', { name: 'Nova empresa' })).toBeEnabled();
});
