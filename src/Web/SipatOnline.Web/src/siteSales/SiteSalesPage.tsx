import { Page, PageHeader } from '@/components/ui/page';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { PaymentAccountTab } from './PaymentAccountTab';
import { QuoteRequestsTab } from './QuoteRequestsTab';
import { SiteOrdersTab } from './SiteOrdersTab';

/** What the public site brings to the operation: who bought, who only asked for a quote, and the account that receives the payments. */
export default function SiteSalesPage() {
  return (
    <Page>
      <PageHeader title="Vendas do site" description="Quem comprou pelo site e quem gerou um orçamento em PDF, com o contato para o retorno. Em Pagamento, a conta que recebe." />
      <Tabs defaultValue="compras">
        <TabsList aria-label="Vendas do site">
          <TabsTrigger value="compras">Compras</TabsTrigger>
          <TabsTrigger value="orcamentos">Orçamentos</TabsTrigger>
          <TabsTrigger value="pagamento">Pagamento</TabsTrigger>
        </TabsList>
        <TabsContent value="compras"><SiteOrdersTab /></TabsContent>
        <TabsContent value="orcamentos"><QuoteRequestsTab /></TabsContent>
        <TabsContent value="pagamento"><PaymentAccountTab /></TabsContent>
      </Tabs>
    </Page>
  );
}
