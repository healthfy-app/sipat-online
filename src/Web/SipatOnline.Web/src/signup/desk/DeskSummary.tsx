import type { SignupDesk } from '@/api';
import { Stat } from '@/components/ui/page';
import { whole } from '@/lib/format';

/** The signup in numbers. */
export function DeskSummary({ desk, mine }: { desk: SignupDesk; mine: boolean }) {
  return <section aria-label="Resumo do autocadastro" className="grid grid-cols-[repeat(auto-fit,minmax(min(100%,11rem),1fr))] gap-3 max-[720px]:grid-cols-2 xl:[@media(max-height:820px)]:*:flex! xl:[@media(max-height:820px)]:*:items-baseline! xl:[@media(max-height:820px)]:*:justify-between! xl:[@media(max-height:820px)]:*:py-2 xl:[@media(max-height:820px)]:[&_strong]:text-lg! xl:[@media(max-height:820px)]:[&_strong+span]:hidden!">
    <Stat className="content-start" label="Esperando você" value={whole(desk.waiting)} />
    {/* how many fit and the HR list are of the whole company */}
    {!mine && <Stat className="content-start" hint={desk.maxPeople === null ? 'Sem limite de acessos' : `de ${whole(desk.maxPeople)} acessos contratados`} label="Com acesso ativo" value={whole(desk.people)} />}
    {!mine && <Stat className="content-start" hint={desk.rosterTotal === 0 ? 'Ainda vazia' : `${whole(desk.rosterClaimed)} já ${desk.rosterClaimed === 1 ? 'entrou' : 'entraram'}`} label="Na lista do RH" value={whole(desk.rosterTotal)} />}
    <Stat className="content-start" label="Links abertos" value={whole(desk.links.filter(link => link.state === 'open').length)} />
  </section>;
}
