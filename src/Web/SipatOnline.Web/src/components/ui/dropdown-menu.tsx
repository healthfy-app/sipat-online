import { usePlan } from '@/plans/PlanContext';
import * as DropdownPrimitive from '@radix-ui/react-dropdown-menu';
import { Check } from 'lucide-react';
import type { ComponentProps } from 'react';
import { cn } from '@/lib/utils';

export const DropdownMenu = DropdownPrimitive.Root;
export const DropdownMenuTrigger = DropdownPrimitive.Trigger;

export function DropdownMenuContent({ className, sideOffset = 6, align = 'end', ...props }: ComponentProps<typeof DropdownPrimitive.Content>) {
  return (
    <DropdownPrimitive.Portal>
      <DropdownPrimitive.Content
        align={align}
        className={cn(
          'z-50 min-w-44 overflow-hidden rounded-lg border border-border bg-popover p-1 font-sans text-popover-foreground shadow-overlay',
          'origin-(--radix-dropdown-menu-content-transform-origin) animate-overlay-in',
          className,
        )}
        data-slot="dropdown-menu"
        sideOffset={sideOffset}
        {...props}
      />
    </DropdownPrimitive.Portal>
  );
}

const item = [
  'relative flex cursor-pointer select-none items-center gap-2 rounded-md px-2.5 py-2 text-sm outline-none',
  'data-[highlighted]:bg-accent data-[highlighted]:text-accent-foreground data-[disabled]:pointer-events-none data-[disabled]:opacity-50',
  '[&_svg]:size-4 [&_svg]:shrink-0 [&_svg]:text-muted-foreground',
];

export function DropdownMenuItem({ className, variant = 'default', onSelect, ...props }: ComponentProps<typeof DropdownPrimitive.Item> & { variant?: 'default' | 'destructive' }) {
  const { readOnly, explain } = usePlan();
  // a line marked data-write changes something: once the SIPAT is over it only says why (the menu is out of the page, where the fence cannot see it)
  const shut = readOnly && (props as Record<string, unknown>)['data-write'] !== undefined;
  return (
    <DropdownPrimitive.Item
      onSelect={shut ? () => explain('closed') : onSelect}
      className={cn(
        item,
        shut && 'opacity-50',
        variant === 'destructive' && 'text-destructive data-[highlighted]:bg-destructive-soft data-[highlighted]:text-destructive [&_svg]:text-destructive',
        className,
      )}
      data-slot="dropdown-menu-item"
      {...props}
    />
  );
}

/** A menu where one choice holds at a time. */
export const DropdownMenuRadioGroup = DropdownPrimitive.RadioGroup;

/** One of those choices; the one that holds has the check. */
export function DropdownMenuRadioItem({ className, children, ...props }: ComponentProps<typeof DropdownPrimitive.RadioItem>) {
  return (
    <DropdownPrimitive.RadioItem className={cn(item, 'pr-9', className)} data-slot="dropdown-menu-radio-item" {...props}>
      {children}
      <DropdownPrimitive.ItemIndicator className="absolute top-1/2 right-2.5 -translate-y-1/2"><Check aria-hidden="true" className="text-primary!" /></DropdownPrimitive.ItemIndicator>
    </DropdownPrimitive.RadioItem>
  );
}

/** Something the menu turns on and off; while it is on it has the check. The menu stays open, so several can be changed. */
export function DropdownMenuCheckboxItem({ className, children, onSelect, ...props }: ComponentProps<typeof DropdownPrimitive.CheckboxItem>) {
  return (
    <DropdownPrimitive.CheckboxItem className={cn(item, 'pr-9', className)} data-slot="dropdown-menu-checkbox-item"
      onSelect={onSelect ?? (event => event.preventDefault())} {...props}>
      {children}
      <DropdownPrimitive.ItemIndicator className="absolute top-1/2 right-2.5 -translate-y-1/2"><Check aria-hidden="true" className="text-primary!" /></DropdownPrimitive.ItemIndicator>
    </DropdownPrimitive.CheckboxItem>
  );
}

export function DropdownMenuSeparator({ className, ...props }: ComponentProps<typeof DropdownPrimitive.Separator>) {
  return <DropdownPrimitive.Separator className={cn('-mx-1 my-1 h-px bg-border', className)} {...props} />;
}

export function DropdownMenuLabel({ className, ...props }: ComponentProps<typeof DropdownPrimitive.Label>) {
  return <DropdownPrimitive.Label className={cn('px-2.5 py-1.5 text-xs font-semibold text-muted-foreground', className)} {...props} />;
}
