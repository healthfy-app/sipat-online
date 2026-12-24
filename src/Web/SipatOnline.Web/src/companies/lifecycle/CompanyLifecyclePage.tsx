import { useCallback, useEffect, useState } from 'react';
import { useParams } from 'react-router-dom';
import type { PlatformCompanyOverview } from '@/api';
import { Page, PageHeader, PageContent } from '@/components/ui/page';
import LoadingState from '@/components/LoadingState';
import { ErrorNote } from '@/components/ui/note';
import CompanyLifecycle from './CompanyLifecycle';
import { readCompany } from '@/companies/oneCompany';
import { getErrorMessage } from '@/lib/errorMessage';

/** "Ciclo de vida" in the company's menu, in the operation: the lifecycle of the company alone, read again after each move. */
export default function CompanyLifecyclePage() {
  const { companyId = '' } = useParams<{ companyId: string }>();
  const [company, setCompany] = useState<PlatformCompanyOverview | null>(null);
  const [error, setError] = useState('');
  const [reads, setReads] = useState(0);
  const again = useCallback(() => setReads(value => value + 1), []);

  useEffect(() => {
    let current = true;
    readCompany(companyId)
      .then(found => {
        if (!current) return;
        setCompany(found); setError(found ? '' : 'Empresa não encontrada.');
      })
      .catch((failure: unknown) => { if (current) setError(getErrorMessage(failure)); });
    return () => { current = false; };
  }, [companyId, reads]);

  return <PageContent>
    <Page>
      <PageHeader description="Onde a empresa está no caminho dela, quantas vezes renovou e o que dá para fazer a partir daqui." title="Ciclo de vida" />
      <ErrorNote>{error}</ErrorNote>
      {!company && !error && <LoadingState>Carregando a empresa...</LoadingState>}
      {company && <CompanyLifecycle company={company} onChanged={again} />}
    </Page>
  </PageContent>;
}
