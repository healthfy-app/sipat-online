import { Page, PageHeader } from '@/components/ui/page';
import { MapTab } from './MapTab';

/**
 * The operation's map, a page of its own in the menu: where the companies are and, on the other layer, the market of
 * each state and city. It was a tab of the finance page, where few would look for it.
 */
export default function MapPage() {
  return <Page>
    <PageHeader
      description="Onde estão as nossas empresas e quanto mercado há em cada estado e em cada cidade."
      eyebrow="OPERAÇÃO"
      title="Mapa"
    />
    <MapTab />
  </Page>;
}
