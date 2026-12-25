import { listChatCompanies } from '@/api';
import ChatReader from '@/chat/ChatReader';
import { EmptyState, Page, PageHeader } from '@/components/ui/page';
import { sayError } from '@/lib/errorMessage';
import { useLoaded } from '@/lib/useLoaded';
import LoadingState from '@/components/LoadingState';

/**
 * The group chats of the partner's companies, with the operation's own reader: the companies with the chat on, their
 * groups and the conversation. Only to read: what is said in each company is the company's to moderate.
 */
export default function PartnerChatPage() {
  const { answer: companies, down } = useLoaded(listChatCompanies, sayError);
  return (
    <Page>
      <PageHeader description="As conversas das suas empresas, para acompanhar o que as pessoas falam. Aqui você só lê." eyebrow="Acompanhamento" title="Chat" />
      {!companies && !down && <LoadingState>Carregando as conversas...</LoadingState>}
      {down && <EmptyState description={down} title="Não foi possível carregar o chat" />}
      {companies && <ChatReader companies={companies} readOnly />}
    </Page>
  );
}
