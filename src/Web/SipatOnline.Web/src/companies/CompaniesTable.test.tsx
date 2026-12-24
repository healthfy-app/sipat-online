import { cleanup, render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { PlatformCompanyOverview } from '@/api';
import CompaniesTable, { type CompanyRowActions } from './CompaniesTable';

beforeEach(() => { vi.useFakeTimers({ toFake: ['Date'] }); vi.setSystemTime(new Date('2027-01-11T15:00:00Z')); });
afterEach(() => { cleanup(); vi.useRealTimers(); });

const company = (name: string, over: Partial<PlatformCompanyOverview> = {}): PlatformCompanyOverview => ({
  id: name, key: name.toLowerCase(), name, createdAt: '2026-11-01T00:00:00Z', isActive: true, plan: 'Diamante', employeeCount: 5, administratorCount: 1, totalUserCount: 6, ...over,
});
const none = () => undefined;
const actions: CompanyRowActions = { open: none, contract: none, admin: none, plan: none, limit: none, access: none, status: none, change: async () => undefined };
const sort = { key: 'name' as const, direction: 'ascending' as const, by: none };

describe('the Aberta até column', () => {
  it('reads the day and how soon it comes, the day it ended, or no term', () => {
    render(<MemoryRouter><CompaniesTable actions={actions} items={[
      company('Aurora', { accessUntil: '2027-01-15' }),
      company('Boreal', { accessUntil: '2026-12-11' }),
      company('Cedro'),
      company('Demo', { isDemo: true }),
      company('Demo datada', { isDemo: true, accessUntil: '2027-03-01' }),
    ]} label="Empresas" sort={sort} /></MemoryRouter>);
    expect(screen.getByText('01/03/2027')).toBeVisible();
    expect(screen.getByText('15/01/2027 · vence em 4 dias')).toBeVisible();
    expect(screen.getByText('Encerrada em 11/12/2026')).toBeVisible();
    expect(screen.getByText('Sem prazo')).toBeVisible();
    expect(screen.getByText('sem prazo · demonstração')).toBeVisible();
  });
});
