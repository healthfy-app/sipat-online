import { useCallback, useEffect, useState } from 'react';
import { useParams } from 'react-router-dom';
import { getPlatformDashboard, type PlatformCompanyOverview } from '@/api';
import { Page, PageHeader } from '@/components/ui/page';
import { getErrorMessage } from '@/courseEditor/courseFormat';
import LoadingState from '@/LoadingState';
import CompanyLifecycle from './CompanyLifecycle';

/** "Ciclo de vida" in the company's menu, in the operation: the lifecycle of the company alone, read again after each move. */
export default function CompanyLifecyclePage() {
  const { companyId = '' } = useParams<{ companyId: string }>();
  const [company, setCompany] = useState<PlatformCompanyOverview | null>(null);
  const [error, setError] = useState('');
  const [reads, setReads] = useState(0);
  const again = useCallback(() => setReads(value => value + 1), []);

  useEffect(() => {
    let current = true;
    getPlatformDashboard()
      .then(companies => {
        if (!current) return;
        const found = companies.find(item => item.id === companyId) ?? null;
        setCompany(found); setError(found ? '' : 'Empresa não encontrada.');
      })
      .catch((failure: unknown) => { if (current) setError(getErrorMessage(failure)); });
    return () => { current = false; };
  }, [companyId, reads]);

  return <div className="page-content">
    <Page className="max-w-5xl">
      <PageHeader description="Onde a empresa está no caminho dela, quantas vezes renovou e o que dá para fazer a partir daqui." title="Ciclo de vida" />
      {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
      {!company && !error && <LoadingState>Carregando a empresa...</LoadingState>}
      {company && <CompanyLifecycle company={company} onChanged={again} />}
    </Page>
  </div>;
}
