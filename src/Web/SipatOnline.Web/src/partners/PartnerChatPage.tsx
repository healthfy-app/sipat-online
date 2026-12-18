import { listChatCompanies } from '@/api';
import ChatReader from '@/chat/ChatReader';
import { EmptyState, Page, PageHeader } from '@/components/ui/page';
import LoadingState from '@/LoadingState';
import { useLoaded } from './partnerLists';

/**
 * The group chats of the partner's companies, with the operation's own reader: the companies with the chat on, their
 * groups and the conversation. Only to read: what is said in each company is the company's to moderate.
 */
export default function PartnerChatPage() {
  const loaded = useLoaded(listChatCompanies, 'chat');
  return (
    <Page>
      <PageHeader description="As conversas das suas empresas, para acompanhar o que as pessoas falam. Aqui você só lê." eyebrow="Acompanhamento" title="Chat" />
      {loaded.state === 'loading' && <LoadingState>Carregando as conversas...</LoadingState>}
      {loaded.state === 'failed' && <EmptyState description={loaded.error} title="Não foi possível carregar o chat" />}
      {loaded.state === 'done' && <ChatReader companies={loaded.value} readOnly />}
    </Page>
  );
}
