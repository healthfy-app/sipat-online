import { NavLink } from 'react-router-dom';
import { SupportBadge } from './chat/help/SupportBadge';
import { EntriesBadge } from './entries/EntriesBadge';

const link = ({ isActive }: { isActive: boolean }) => `sidebar-link${isActive ? ' active' : ''}`;

/** The operation's menu, on its own address and outside any company. */
export function OperationNav() {
  return (
    <>
      <p className="sidebar-label sidebar-label-spaced">OPERAÇÃO</p>
      <NavLink className={link} to="/platform" end>Empresas</NavLink>
      <NavLink className={link} to="/platform/pendentes">Pendentes<EntriesBadge /></NavLink>
      <NavLink className={link} to="/platform/courses">Conteúdos</NavLink>
      <NavLink className={link} to="/platform/videos">Biblioteca de vídeos</NavLink>
      <NavLink className={link} to="/platform/qualidade">Monitor de Desempenho</NavLink>
      <NavLink className={link} to="/platform/curtidas">Curtidas e comentários</NavLink>
      <NavLink className={link} to="/platform/mapa">Mapa</NavLink>
      <NavLink className={link} to="/platform/financeiro">Gestor financeiro</NavLink>
      <NavLink className={link} to="/platform/chat">Chat<SupportBadge /></NavLink>
      <NavLink className={link} to="/platform/settings">Configurações</NavLink>
    </>
  );
}
