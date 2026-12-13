import { BookOpenText } from 'lucide-react';
import { useState } from 'react';
import { Button } from '@/components/ui/button';
import { Dialog } from '@/components/ui/dialog';
import sources from './sources.json';

const shown = (url: string) => url.replace(/^https?:\/\/(www\.)?/, '').split(/[/?]/).slice(0, 3).join('/');
const link = 'text-primary underline-offset-2 hover:underline';
const heading = 'm-0 text-sm font-semibold';
/** How the count of obliged establishments is made, step by step, and what it leaves out. */
const method = [
  'Para cada estado, o IBGE dá quantos estabelecimentos de empresas existem em cada atividade e em cada faixa de tamanho.',
  'Cada atividade recebe o grau de risco que a NR-4 dá a ela. Onde um grupo de atividades tem graus diferentes, vale o da maioria.',
  'Entram na conta os graus 3 e 4 a partir de 20 pessoas, o grau 2 a partir de 50 e o grau 1 a partir de 100, até 499 pessoas.',
  'Por cidade o IBGE só publica a atividade por seção, então cada seção leva a proporção de obrigadas do seu estado.',
];
const limits = [
  'O IBGE conta pessoas ocupadas, não empregados registrados, e em faixas: o grau 1 de 81 a 99 pessoas fica de fora.',
  'Por cidade é estimativa, e a soma das cidades é menor que a dos estados: lá a empresa conta uma vez, pela sede.',
  'Setor, capital social e ano de abertura das empresas para prospectar vêm da Receita Federal. Nenhuma lista pública diz quantos funcionários cada uma tem: esse número é o que a operação anota.',
  'O número diz onde procurar, não quem é obrigado: o grau de risco de uma empresa se confirma pelo CNPJ dela.',
];

/**
 * Where each thing on the map comes from: a line under the map and, on request, the whole of it, with the references
 * written to be quoted, what each one was used for and how the count was made. The references are data
 * (sources.json): a new year of the IBGE's numbers changes the file, not the screen.
 */
export function Sources({ market }: { market: boolean }) {
  const [open, setOpen] = useState(false);
  const listed = market ? [sources.market, sources.norm, sources.risk, sources.cityMarket, sources.population, sources.registry, sources.registryCopy, sources.maps, sources.outline, sources.cities] : [sources.outline, sources.cities];
  return <section aria-labelledby="map-sources" className="flex flex-wrap items-center justify-between gap-3 rounded-lg bg-card p-5 shadow-card">
    <div className="grid min-w-0 gap-0.5">
      <h2 className="m-0 text-base font-semibold" id="map-sources">Fontes e método</h2>
      <p className="m-0 text-xs text-muted-foreground">{market ? 'IBGE, NR-5, NR-4 e Receita Federal: de onde vem cada número e como a conta foi feita.' : 'De onde vêm o mapa e as cidades.'}</p>
    </div>
    <Button onClick={() => setOpen(true)} size="sm" type="button" variant="outline"><BookOpenText aria-hidden="true" className="size-4" />Ver referências</Button>
    {open && <Dialog description="Tudo o que o mapa mostra, com a referência para conferir e citar." onClose={() => setOpen(false)} size="lg" title="Fontes e método">
      <div className="grid gap-5 text-sm leading-relaxed">
        <section className="grid gap-2">
          <h3 className={heading}>Referências</h3>
          <ol className="m-0 grid list-decimal gap-3 pl-5">
            {listed.map(source => <li key={source.title}>
              <strong className="font-semibold">{source.title}.</strong>{' '}{source.use}
              <span className="mt-1 block text-xs text-muted-foreground">
                {source.reference} Disponível em:{' '}<a className={link} href={source.url} rel="noreferrer" target="_blank">{shown(source.url)}</a>. Acesso em: {source.read}.
              </span>
            </li>)}
          </ol>
        </section>
        {market && <section className="grid gap-2">
          <h3 className={heading}>Como a conta é feita</h3>
          <ol className="m-0 grid list-decimal gap-1.5 pl-5">{method.map(step => <li key={step}>{step}</li>)}</ol>
        </section>}
        {market && <section className="grid gap-2">
          <h3 className={heading}>O que a conta não diz</h3>
          <ul className="m-0 grid list-disc gap-1.5 pl-5">{limits.map(limit => <li key={limit}>{limit}</li>)}</ul>
        </section>}
        <section className="grid gap-2">
          <h3 className={heading}>Por que o mapa é desenhado assim</h3>
          <ul className="m-0 grid list-disc gap-2 pl-5">{sources.drawing.map(item => <li key={item.url}>
            {item.why}
            <span className="mt-0.5 block text-xs text-muted-foreground">{item.reference} Disponível em:{' '}<a className={link} href={item.url} rel="noreferrer" target="_blank">{shown(item.url)}</a>. Acesso em: 13 dez. 2026.</span>
          </li>)}</ul>
        </section>
        {market && <section className="grid gap-1">
          <h3 className={heading}>Empresas para prospectar</h3>
          <p className="m-0">Cada uma traz a própria referência no cartão dela, na lista ao lado do mapa. As do estudo e do Google Maps citam também o site da própria empresa. A Receita não publica o número de empregados, por isso o porte quase sempre está “a confirmar”; e o e-mail ou o telefone do cadastro pode ser de quem cuida da contabilidade.</p>
        </section>}
        <section className="grid gap-1">
          <h3 className={heading}>Empresas clientes</h3>
          <p className="m-0">Cadastro da própria SIPAT Online, com a cidade informada pela operação. O contato e o endereço vêm do CNPJ, na Receita Federal, e do site de cada uma.</p>
        </section>
      </div>
    </Dialog>}
  </section>;
}
