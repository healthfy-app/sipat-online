import { MoreHorizontal, Pencil, ShieldOff, Trash2 } from 'lucide-react';
import type { ReactNode } from 'react';
import { partnerActing, type TeamMember } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import { EmptyState } from '@/components/ui/page';
import { Avatar } from '@/profile/Avatar';
import { TeamSection, teamList } from './TeamSection';

/** Who administrates the company, and what can be done about each account. */
export function Administrators({ members, appoints, add, onEdit, onDelete, onDemote, onReactivate }: {
  members: TeamMember[]; appoints: boolean;
  /** The way to add one, offered while there is none. */
  add: ReactNode;
  onEdit: (member: TeamMember) => void; onDelete: (member: TeamMember) => void; onDemote: (member: TeamMember) => void; onReactivate: (member: TeamMember) => void;
}) {
  return <TeamSection hint="· alcançam a empresa inteira" title="Administradores">
    {members.length === 0
      ? <EmptyState action={appoints ? add : undefined} description="Sem um administrador, ninguém da empresa consegue cuidar dos treinamentos dela." title="Esta empresa ainda não tem administrador." />
      : <ul className={teamList}>
        {members.map(member => <li aria-label={member.name} className="flex flex-wrap items-center gap-x-4 gap-y-2 px-4 py-3" data-no-translate="hints" key={member.id}>
          <Avatar name={member.name} picture={member.picture} />
          <div className="grid min-w-0 flex-[1_1_12rem]">
            <span className="flex flex-wrap items-center gap-2"><strong className="truncate text-sm" data-no-translate>{member.name}</strong>{!member.isActive && <Badge variant="warning">Inativo</Badge>}</span>
            <span className="truncate text-xs text-muted-foreground">{member.login}{member.unitName && <> · <span data-no-translate>{member.unitName}</span></>}</span>
          </div>
          {appoints && !partnerActing()
            ? <div className="flex flex-wrap gap-1.5">
              <Button aria-label={`Editar ${member.name}`} onClick={() => onEdit(member)} size="sm" variant="outline"><Pencil /> Login e senha</Button>
              {member.isActive
                ? <>
                  <Button aria-label={`Excluir ${member.name}`} onClick={() => onDelete(member)} size="sm" variant="danger"><Trash2 /> <span className="max-sm:sr-only">Excluir</span></Button>
                  <DropdownMenu modal={false}>
                    <DropdownMenuTrigger asChild><Button aria-label={`Ações de ${member.name}`} size="icon-sm" variant="ghost"><MoreHorizontal /></Button></DropdownMenuTrigger>
                    <DropdownMenuContent>
                      <DropdownMenuItem onSelect={() => onDemote(member)}><ShieldOff /> Remover da administração</DropdownMenuItem>
                    </DropdownMenuContent>
                  </DropdownMenu>
                </>
                : <Button onClick={() => onReactivate(member)} size="sm" variant="outline">Reativar</Button>}
            </div>
            : <span className="text-xs text-muted-foreground">quem muda é a SIPAT Online</span>}
        </li>)}
      </ul>}
  </TeamSection>;
}
