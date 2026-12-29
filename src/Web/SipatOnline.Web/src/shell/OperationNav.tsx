import { BookOpen, Building2, CalendarDays, Gauge, Handshake, Heart, Inbox, Library, Map, MessagesSquare, Settings, Wallet } from 'lucide-react';
import { SupportBadge } from '@/chat/help/SupportBadge';
import { EntriesBadge } from '@/entries/EntriesBadge';
import { SideGroup, SideLink } from './SideLink';

/** The operation's menu, on its own address and outside any company: the companies, what they watch, and the business. */
export function OperationNav() {
  return (
    <>
      <SideGroup>EMPRESAS</SideGroup>
      <SideLink end icon={Building2} to="/platform">Empresas</SideLink>
      <SideLink icon={CalendarDays} to="/platform/calendario">Calendário</SideLink>
      <SideLink icon={Handshake} to="/platform/parceiros">Parceiros</SideLink>
      <SideLink icon={Inbox} to="/platform/pendentes" trail={<EntriesBadge />}>Pendentes</SideLink>
      <SideLink icon={MessagesSquare} to="/platform/chat" trail={<SupportBadge />}>Chat</SideLink>

      <SideGroup>CONTEÚDO</SideGroup>
      <SideLink icon={BookOpen} to="/platform/courses">Conteúdos</SideLink>
      <SideLink icon={Library} to="/platform/videos">Biblioteca de vídeos</SideLink>
      <SideLink icon={Heart} to="/platform/curtidas">Curtidas e comentários</SideLink>

      <SideGroup>NEGÓCIO</SideGroup>
      <SideLink icon={Gauge} to="/platform/qualidade">Monitor de Desempenho</SideLink>
      <SideLink icon={Map} to="/platform/mapa">Mapa</SideLink>
      <SideLink icon={Wallet} to="/platform/financeiro">Gestor financeiro</SideLink>
      <SideLink icon={Settings} to="/platform/settings">Configurações</SideLink>
    </>
  );
}
