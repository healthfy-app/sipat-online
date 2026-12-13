import sources from './sources.json';

const shown = (url: string) => url.replace(/^https?:\/\/(www\.)?/, '').split(/[/?]/).slice(0, 3).join('/');

/**
 * Where each thing on the map comes from, written as a reference, so a number can be checked and quoted. The
 * references are data (sources.json): a new year of the IBGE's numbers changes the file, not the screen.
 */
export function Sources({ market }: { market: boolean }) {
  const listed = market ? [sources.market, sources.norm, sources.risk, sources.cityMarket, sources.outline, sources.cities] : [sources.outline, sources.cities];
  return <section aria-labelledby="map-sources" className="grid gap-2 rounded-lg bg-card p-5 shadow-card">
    <h2 className="m-0 text-base font-semibold" id="map-sources">Fontes</h2>
    <ol className="m-0 grid list-none gap-2 p-0 text-xs leading-relaxed text-muted-foreground">
      {listed.map(source => <li key={source.title}>
        <strong className="font-semibold text-foreground">{source.title}.</strong>{' '}{source.reference} Disponível em:{' '}
        <a className="text-primary underline-offset-2 hover:underline" href={source.url} rel="noreferrer" target="_blank">{shown(source.url)}</a>. Acesso em: {source.read}.
      </li>)}
      {market && <li><strong className="font-semibold text-foreground">Empresas do mercado.</strong>{' '}Cada uma traz a própria referência, no cartão dela, ao lado do contato.</li>}
      <li><strong className="font-semibold text-foreground">Empresas clientes.</strong>{' '}Cadastro da própria SIPAT Online, com a cidade informada pela operação.</li>
    </ol>
  </section>;
}
