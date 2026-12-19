import { cleanup, render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import ClosedCompanyScreen from './ClosedCompanyScreen';

afterEach(() => { cleanup(); vi.unstubAllGlobals(); });

const certificate = { id: 'c1', participantName: 'Ana Souza', companyName: 'Aurora', issuedAt: '2027-01-10T12:00:00Z', isDemonstration: false };
const training = (over: object) => ({ sipatEventId: 's1', eventTitle: 'SIPAT 2027', totalCourses: 5, completedCourses: 5, isEligible: true, hasCompanyLogo: false, certificate: null, ...over });

function answer(items: object[]) {
  const calls: string[] = [];
  vi.stubGlobal('fetch', vi.fn(async (url: string, init?: RequestInit) => {
    calls.push(`${init?.method ?? 'GET'} ${url}`);
    if (url === '/api/learning/certificates') return Response.json(items);
    if (url === '/api/identity/antiforgery') return Response.json({ requestToken: 't' });
    if (url === '/api/learning/sipats/s2/certificate') return Response.json({ ...certificate, id: 'c2' });
    throw new Error(`Unexpected request: ${url}`);
  }));
  return calls;
}

describe('closed screen', () => {
  it('says when the SIPAT ended and lets the person leave', async () => {
    const onSignOut = vi.fn();
    render(<ClosedCompanyScreen accessUntil="2027-01-15" company="Aurora" onSignOut={onSignOut} />);
    expect(screen.getByText('A SIPAT da Aurora terminou em 15/01/2027.')).toBeVisible();
    await userEvent.click(screen.getByRole('button', { name: 'Sair' }));
    expect(onSignOut).toHaveBeenCalledOnce();
  });

  it('gives who is signed in their certificates to see and download', async () => {
    answer([training({ certificate }), training({ sipatEventId: 's3', eventTitle: 'Integração', isEligible: false })]);
    render(<ClosedCompanyScreen accessUntil="2027-01-15" certificates company="Aurora" onSignOut={vi.fn()} />);
    expect(await screen.findByText('SIPAT 2027')).toBeVisible();
    expect(screen.getByText('Emitido em 10/01/2027')).toBeVisible();
    expect(screen.getByRole('link', { name: 'Baixar' })).toHaveAttribute('href', '/api/learning/certificates/c1/pdf');
    expect(screen.getByRole('link', { name: 'Ver' })).toHaveAttribute('href', '/api/learning/certificates/c1/pdf?inline=true');
    expect(screen.getByText('Não concluído · sem certificado')).toBeVisible();
    expect(screen.getAllByRole('link')).toHaveLength(2);
  });

  it('still issues the certificate of a training the person finished', async () => {
    const calls = answer([training({ sipatEventId: 's2' })]);
    render(<ClosedCompanyScreen certificates company="Aurora" onSignOut={vi.fn()} />);
    await userEvent.click(await screen.findByRole('button', { name: 'Emitir certificado' }));
    expect(await screen.findByRole('link', { name: 'Baixar' })).toHaveAttribute('href', '/api/learning/certificates/c2/pdf');
    expect(calls).toContain('POST /api/learning/sipats/s2/certificate');
  });

  it('says so when there is no certificate in their name', async () => {
    answer([]);
    render(<ClosedCompanyScreen certificates company="Aurora" onSignOut={vi.fn()} />);
    expect(await screen.findByText('Não há certificado no seu nome nesta SIPAT.')).toBeVisible();
  });
});
