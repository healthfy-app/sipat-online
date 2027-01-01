import { Link2 } from 'lucide-react';
import { useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { getCompanyAdministrationId } from '@/api';
import { addressBeside } from '@/companies/insideCompanyAddress';
import { Button } from '@/components/ui/button';
import { Page, PageHeader, PageContent } from '@/components/ui/page';
import LoadingState from '@/components/LoadingState';
import { ErrorNote } from '@/components/ui/note';
import { useDrill } from '@/drill/useDrill';
import { placeStep } from '@/registry/people/placeStep';
import { useUnitScope } from '@/trainings/audience/unitScope';
import { DeskColumns } from './DeskColumns';
import { DeskDrill, placesStep } from './DeskDrill';
import { DeskSummary } from './DeskSummary';
import { DeskWarnings } from './DeskWarnings';
import { SignupDoorCard } from './SignupDoorCard';
import { signupChanged } from '@/signup/signupText';
import { useDeskColumns } from './useDeskColumns';
import { useSignupDesk } from './useSignupDesk';

/**
 * The signup of the company's people: who is waiting to be let in, the ways in (the login page and the links handed out)
 * and the HR list, side by side, each scrolling by itself so that the three are always in sight. The operation uses the same page inside a company; the links are always of the company's own address.
 * A coordinator has who waits for their units and the links of them: the login page and the HR list are of the company.
 * `changesDoor`: whoever looks is of the operation, the only one who changes the signup of the login page.
 */
export default function SignupDeskPage({ company, logo, companyId, changesDoor = false }: { company: string; logo: string | null; companyId?: string; changesDoor?: boolean }) {
  const { mine } = useUnitScope();
  const [params] = useSearchParams();
  const [creating, setCreating] = useState(false);
  const [adding, setAdding] = useState(false);
  const { desk, error, load } = useSignupDesk();
  // from the operation's own address the page is of the operation: whose badge and poster it is comes from the company
  const identity = companyId && desk ? { company: desk.companyName, logo: desk.logoReference } : { company, logo };

  const drill = useDrill();
  const columns = useDeskColumns(desk, params.get('aba'));
  const waitingBy = (wayIn: string | null) => columns.show('queue', { wayIn });
  const origin = desk && (companyId || getCompanyAdministrationId()) ? addressBeside(desk.companyKey) : window.location.origin;
  const changed = async () => { await load(); window.dispatchEvent(new Event(signupChanged)); };

  return <PageContent className="xl:-mb-8 xl:h-[calc(100dvh-3rem)] xl:min-h-[34rem] xl:grid-rows-[minmax(0,1fr)]">
    <Page className="xl:flex xl:flex-col">
      <PageHeader actions={<Button data-write onClick={() => setCreating(true)}><Link2 aria-hidden="true" />Novo link</Button>}
        description={mine ? 'As pessoas da unidade se cadastram sozinhas. Isso só deixa pedir: quem põe para dentro é você.'
          : 'As pessoas se cadastram sozinhas, pela tela de login ou por um link da empresa. Isso só deixa pedir: quem põe para dentro é você.'}
        eyebrow={mine ? 'Gestão da unidade' : 'Gestão da empresa'} title="Autocadastro" />
      <ErrorNote retry={load}>{error}</ErrorNote>
      {!desk && !error && <LoadingState>Carregando o autocadastro...</LoadingState>}
      {desk && <DeskSummary columns={columns} desk={desk} mine={mine} onPeople={() => drill.open(placeStep())} />}
      {desk && <DeskWarnings desk={desk} onShowLinks={() => columns.show('links')} />}

      {/* the login page is one way in for the whole company: a band over the columns */}
      {desk?.door && <div className="shrink-0"><SignupDoorCard canChange={changesDoor} door={desk.door} onChanged={changed} onWaiting={() => waitingBy(desk.door?.id ?? null)} origin={origin} /></div>}

      {desk && <DeskColumns adding={adding} columns={columns} creating={creating} desk={desk} identity={identity} load={load} mine={mine}
        onAdding={setAdding} onChanged={changed} onCreating={setCreating} onPlaces={mine ? undefined : link => drill.open(placesStep(link.id))} onWaiting={link => waitingBy(link.id)} origin={origin} />}
      {desk && <DeskDrill drill={drill} links={desk.links} />}
    </Page>
  </PageContent>;
}
