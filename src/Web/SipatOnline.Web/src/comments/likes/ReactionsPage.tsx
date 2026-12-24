import { useEffect, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { listCompanyComments, type CompanyComments } from '@/api';
import { Field } from '@/components/ui/field';
import { NativeSelect } from '@/components/ui/input';
import { EmptyState, Page, PageHeader } from '@/components/ui/page';
import { TabCount, Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import LoadingState from '@/components/LoadingState';
import { CompanyCommentsList } from './CompanyCommentsList';
import { CompanyLikes } from './CompanyLikes';
import { LikesBoard, LikesPeriod } from './LikesBoard';
import { sayError } from '@/lib/errorMessage';

/**
 * What the participants think, in every company, for the operation: the likes of the videos together or of one company, and
 * the comments company by company, the ones with something waiting first. The tab and the company are in the address.
 */
export default function ReactionsPage({ eyebrow = 'OPERAÇÃO', description = 'O que os participantes curtem e escrevem nos vídeos, em todas as empresas.' }: {
  /** Whose page this is: the operation's, or a partner's (the same page, with its companies). */
  eyebrow?: string;
  description?: string;
} = {}) {
  const [params, setParams] = useSearchParams();
  const tab = params.get('aba') === 'comentarios' ? 'comentarios' : 'curtidas';
  const asked = params.get('empresa') ?? '';
  const [period, setPeriod] = useState('');
  const [companies, setCompanies] = useState<CompanyComments[] | null>(null);
  const [error, setError] = useState('');

  // without the companies the likes are still there: only the choice of one is missing
  useEffect(() => {
    let current = true;
    listCompanyComments().then(
      loaded => { if (current) setCompanies(loaded); },
      (failure: unknown) => { if (current) setError(sayError(failure)); });
    return () => { current = false; };
  }, []);

  const set = (name: string, value: string) => setParams(now => {
    const next = new URLSearchParams(now);
    if (value) next.set(name, value); else next.delete(name);
    return next;
  }, { replace: true });
  // a company that is not in the list is no company: the page shows all of them, and says so
  const companyId = companies && !companies.some(company => company.id === asked) ? '' : asked;
  const waiting = companies?.reduce((sum, company) => sum + company.questions + company.reported, 0) ?? 0;

  return (
    <Page>
      <PageHeader description={description} eyebrow={eyebrow} title="Curtidas e comentários" />
      <Tabs onValueChange={value => set('aba', value === 'comentarios' ? value : '')} value={tab}>
        <TabsList aria-label="Curtidas e comentários">
          <TabsTrigger value="curtidas">Curtidas</TabsTrigger>
          <TabsTrigger value="comentarios">Comentários {waiting > 0 && <TabCount className="bg-signal! font-bold text-on-signal!">{waiting.toLocaleString('pt-BR')}<span className="sr-only"> esperando</span></TabCount>}</TabsTrigger>
        </TabsList>
        <TabsContent value="curtidas">
          <div className="flex flex-wrap items-end gap-3">
            <Field className="min-w-52 flex-1 sm:max-w-sm" htmlFor="likes-company" label="Empresa">
              <NativeSelect id="likes-company" onChange={event => set('empresa', event.target.value)} value={companyId}>
                <option value="">Todas as empresas</option>
                {companies?.map(company => <option data-no-translate key={company.id} value={company.id}>{company.name}</option>)}
              </NativeSelect>
            </Field>
            <LikesPeriod onChange={setPeriod} value={period} />
          </div>
          <LikesBoard byCompany={likes => !companyId && companies && <CompanyLikes companies={companies} likes={likes} onChoose={id => set('empresa', id)} />}
            companyId={companyId || 'all'} key={companyId} period={period} />
        </TabsContent>
        <TabsContent value="comentarios">
          {error ? <EmptyState description={error} title="Não foi possível carregar os comentários" />
            : companies ? <CompanyCommentsList companies={companies} /> : <LoadingState>Carregando os comentários...</LoadingState>}
        </TabsContent>
      </Tabs>
    </Page>
  );
}
