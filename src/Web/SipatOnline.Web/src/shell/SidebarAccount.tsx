import { ChevronsUpDown, LogOut, UserRound } from 'lucide-react';
import { Link } from 'react-router-dom';
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuSeparator, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import { initials } from '@/profile/profilePicture';

/** Who is in, as one line at the foot of the side menu: their initials, name and role; a click opens the profile and the way out. */
export function SidebarAccount({ name, role, profile, signingOut, onSignOut }: {
  name: string;
  role: string;
  /** Has a profile page (the operation has none). */
  profile: boolean;
  signingOut: boolean;
  onSignOut: () => void;
}) {
  return <DropdownMenu>
    <DropdownMenuTrigger className="flex w-full min-w-0 cursor-pointer items-center gap-2.5 rounded-lg border-0 bg-transparent p-1.5 text-left transition-colors hover:bg-muted focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary data-[state=open]:bg-muted">
      <span aria-hidden="true" className="grid size-9 shrink-0 place-items-center rounded-full bg-primary text-[0.8125rem] font-bold text-primary-foreground">{initials(name)}</span>
      <span className="grid min-w-0 flex-1 leading-tight">
        <span className="truncate text-[0.8125rem] font-semibold text-foreground" data-no-translate="name">{name}</span>
        <span className="truncate text-xs text-muted-foreground">{role}</span>
      </span>
      <ChevronsUpDown aria-hidden="true" className="size-4 shrink-0 text-muted-foreground" />
    </DropdownMenuTrigger>
    <DropdownMenuContent align="start" className="w-[var(--radix-dropdown-menu-trigger-width)] min-w-56" side="top">
      {profile && <>
        <DropdownMenuItem asChild><Link to="/perfil"><UserRound aria-hidden="true" className="size-4" />Meu perfil</Link></DropdownMenuItem>
        <DropdownMenuSeparator />
      </>}
      <DropdownMenuItem disabled={signingOut} onSelect={onSignOut} variant="destructive">
        <LogOut aria-hidden="true" className="size-4" />{signingOut ? 'Saindo...' : 'Sair'}
      </DropdownMenuItem>
    </DropdownMenuContent>
  </DropdownMenu>;
}
