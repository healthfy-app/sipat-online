import { cn } from '@/lib/utils';

/** A line of the side menu. `under` is one that hangs from another, lower and smaller. */
export function sideLinkLook(place: 'bar' | 'sheet', lit: boolean, under = false) {
  return cn(
    'flex items-center px-3 font-medium',
    place === 'bar'
      ? 'min-h-[36px] rounded-[8px] text-[14px] [transition:background-color_150ms_ease,color_150ms_ease]'
      : 'min-h-11 rounded-lg text-[15px] max-[681px]:flex-none motion-safe:[transition:background-color_140ms_ease,border-color_140ms_ease,color_140ms_ease,box-shadow_140ms_ease,transform_140ms_cubic-bezier(0.16,1,0.3,1)]',
    under && 'min-h-8 text-[0.8125rem]',
    lit ? 'bg-accent font-semibold text-primary'
      : place === 'bar' ? 'text-(--admin-muted) hover:bg-(--admin-bg) hover:text-(--admin-ink)' : 'text-muted-foreground',
  );
}
