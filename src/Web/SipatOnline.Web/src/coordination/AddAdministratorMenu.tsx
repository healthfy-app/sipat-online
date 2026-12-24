import { ShieldCheck, UserPlus } from 'lucide-react';
import { partnerActing } from '@/api';
import { Button } from '@/components/ui/button';
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';

export function AddAdministratorMenu({ onPick }: { onPick: (kind: 'choose' | 'create') => void }) {
  return <DropdownMenu modal={false}>
    <DropdownMenuTrigger asChild><Button variant="outline"><UserPlus /> Adicionar administrador</Button></DropdownMenuTrigger>
    <DropdownMenuContent>
      <DropdownMenuItem onSelect={() => onPick('choose')}><ShieldCheck /> Escolher um colaborador</DropdownMenuItem>
      {/* a new account is made by the operation's own route; the partner's manager chooses among the company's people */}
      {!partnerActing() && <DropdownMenuItem onSelect={() => onPick('create')}><UserPlus /> Criar uma conta nova</DropdownMenuItem>}
    </DropdownMenuContent>
  </DropdownMenu>;
}
