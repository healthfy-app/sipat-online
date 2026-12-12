import { Page, PageHeader } from '@/components/ui/page';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { QuoteRequestsTab } from './QuoteRequestsTab';
import { SiteOrdersTab } from './SiteOrdersTab';

/** What the public site brings to the operation: who bought and who only asked for a quote. */
export default function SiteSalesPage() {
  return (
    <Page>
      <PageHeader title="Vendas do site" description="Quem comprou pelo site e quem gerou um orçamento em PDF, com o contato para o retorno." />
      <Tabs defaultValue="compras">
        <TabsList aria-label="Vendas do site">
          <TabsTrigger value="compras">Compras</TabsTrigger>
          <TabsTrigger value="orcamentos">Orçamentos</TabsTrigger>
        </TabsList>
        <TabsContent value="compras"><SiteOrdersTab /></TabsContent>
        <TabsContent value="orcamentos"><QuoteRequestsTab /></TabsContent>
      </Tabs>
    </Page>
  );
}
