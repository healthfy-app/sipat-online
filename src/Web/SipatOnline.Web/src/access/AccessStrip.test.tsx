import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { CompanyCapabilities } from '@/api';
import { PlanProvider } from '@/plans/PlanContext';
import AccessStrip from './AccessStrip';
import * as renew from './renew';

vi.mock('./renew', () => ({ startRenewal: vi.fn() }));

const gold: CompanyCapabilities = { customizeGrid: true, customBranding: true, customCertificate: true, quizzes: true, internalVideos: true, plan: 'Diamante' };
const withTerm = (accessUntil: string | null, closed = false): CompanyCapabilities => ({ ...gold, accessUntil, closed });

// 12:00 in Brasília is 15:00 UTC
const today = (day: string) => { vi.useFakeTimers({ toFake: ['Date'] }); vi.setSystemTime(new Date(`${day}T15:00:00Z`)); };
const show = (capabilities: CompanyCapabilities | null, operator = false) => render(
  <MemoryRouter><PlanProvider capabilities={capabilities} companyName="Aurora" operator={operator} settled><AccessStrip /></PlanProvider></MemoryRouter>);

beforeEach(() => vi.mocked(renew.startRenewal).mockReset());
afterEach(() => { cleanup(); vi.useRealTimers(); });

describe('strip of the term', () => {
  it('shows the 7-day strip with the date', () => {
    today('2027-01-08');
    show(withTerm('2027-01-15'));
    expect(screen.getByText('Sua SIPAT fica aberta até 15/01/2027. Depois disso, os relatórios e certificados continuam aqui para você.')).toBeVisible();
    expect(screen.getByRole('button', { name: 'Fazer outra SIPAT' })).toBeVisible();
  });

  it('no strip 8 days before', () => {
    today('2027-01-07');
    show(withTerm('2027-01-15'));
    expect(screen.queryByText(/Sua SIPAT fica aberta/)).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Fazer outra SIPAT' })).not.toBeInTheDocument();
  });

  it('no strip for a company without a term', () => {
    today('2027-01-08');
    show(withTerm(null));
    expect(screen.queryByRole('button', { name: 'Fazer outra SIPAT' })).not.toBeInTheDocument();
  });

  it('closed strip with the button', () => {
    today('2027-01-20');
    show(withTerm('2027-01-15', true));
    expect(screen.getByText('SIPAT encerrada em 15/01/2027 · os relatórios e certificados ficam guardados aqui.')).toBeVisible();
    vi.mocked(renew.startRenewal).mockResolvedValue(undefined);
    fireEvent.click(screen.getByRole('button', { name: 'Fazer outra SIPAT' }));
    expect(renew.startRenewal).toHaveBeenCalledOnce();
  });

  it('operator sees the strip and no locks', () => {
    today('2027-01-20');
    show(withTerm('2027-01-15', true), true);
    expect(screen.getByText(/SIPAT encerrada em 15\/01\/2027/)).toBeVisible();
    expect(screen.queryByRole('button', { name: 'Fazer outra SIPAT' })).not.toBeInTheDocument();
  });
});
