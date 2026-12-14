import { ChevronDown } from 'lucide-react';
import { badgeVariants } from '@/components/ui/badge';
import { DropdownMenu, DropdownMenuContent, DropdownMenuRadioGroup, DropdownMenuRadioItem, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import { cn } from '@/lib/utils';
import type { StatusChoice, StatusLook } from './entryStatus';

/**
 * A status that is also where it is changed: it looks as the badges of the system do, and opens the ones it may become,
 * each with what it means. One that cannot be chosen now stays in the list, where the keyboard reaches it too, and says why.
 */
export function StatusMenu<Value extends string>({ id, label, company, look, value, choices, hint, busy, onChoose }: {
  id: string; label: string; company: string; look: StatusLook; value: Value; choices: StatusChoice<Value>[]; hint: string; busy: boolean; onChoose: (value: Value) => void;
}) {
  const Icon = look.icon;
  return <div className="grid min-w-0 content-start justify-items-start gap-1.5">
    <span className="text-xs leading-none font-medium text-muted-foreground">{label}</span>
    <DropdownMenu modal={false}>
      <DropdownMenuTrigger asChild>
        <button aria-label={`${label} da ${company}: ${look.name}. Mudar`} className={cn(badgeVariants({ variant: look.variant }),
          'group/status m-0 h-8 min-h-8 cursor-pointer gap-1.5 border-0 pr-2 pl-2.5 text-[0.8125rem] leading-none max-[350px]:gap-1 max-[350px]:px-1.5 [&_svg]:size-3.5',
          'transition-[filter,transform] duration-150 ease-out hover:brightness-96 active:not-disabled:scale-[0.97] data-[state=open]:brightness-96',
          'focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring disabled:pointer-events-none disabled:opacity-60')} disabled={busy} id={id} type="button">
          <Icon aria-hidden="true" />{look.name}
          <ChevronDown aria-hidden="true" className="opacity-60 transition-transform duration-150 ease-out group-data-[state=open]/status:rotate-180" />
        </button>
      </DropdownMenuTrigger>
      <DropdownMenuContent align="start" aria-label={`${label} da ${company}`} className="w-72 max-w-[calc(100vw-2rem)]" collisionPadding={16}>
        <DropdownMenuRadioGroup onValueChange={next => { if (next !== value && !choices.some(choice => choice.value === next && choice.refused)) onChoose(next as Value); }} value={value}>
          {choices.map(choice => {
            const Sign = choice.look.icon;
            const isRefused = choice.refused !== undefined;
            return <DropdownMenuRadioItem aria-disabled={isRefused || undefined} className={cn('items-start', isRefused && 'cursor-default data-[highlighted]:bg-muted')} key={choice.value}
              onSelect={event => { if (isRefused) event.preventDefault(); }} value={choice.value}>
              <span aria-hidden="true" className={cn(badgeVariants({ variant: choice.look.variant }), 'grid size-7 place-items-center p-0', isRefused && 'opacity-50')}><Sign className="size-3.5! text-current!" /></span>
              <span className="grid min-w-0 gap-0.5">
                <strong className={cn('text-sm leading-tight font-semibold', isRefused && 'text-muted-foreground')}>{choice.look.name}</strong>
                <span className="text-xs leading-snug text-muted-foreground">{choice.refused ?? choice.says}</span>
              </span>
            </DropdownMenuRadioItem>;
          })}
        </DropdownMenuRadioGroup>
      </DropdownMenuContent>
    </DropdownMenu>
    {hint && <span className="text-xs leading-snug text-muted-foreground">{hint}</span>}
  </div>;
}
