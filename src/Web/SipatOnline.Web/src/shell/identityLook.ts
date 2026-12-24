import { cn } from '@/lib/utils';

/**
 * The measures of the brand in each place it appears:
 * `menu` the side menu of who manages, `participant` the menu of who takes trainings, `login` the brand panel of the
 * sign-in, `form` over the sign-in form (the company has a cover), `plain` anywhere else.
 */
export type IdentityPlace = 'menu' | 'participant' | 'login' | 'form' | 'plain';

const box = 'inline-flex items-center gap-3';
const logo = 'h-[2.625rem] w-auto max-w-[10.25rem] object-contain max-[681px]:h-9 max-[681px]:max-w-30';
const name = "truncate [font-family:'Schibsted_Grotesk',system-ui,sans-serif] text-[1rem] font-bold tracking-[-0.03em] text-foreground max-[681px]:max-w-[9.375rem] max-[681px]:text-[0.88rem]";
// a wide logo has the name written in it: the name stays for who reads the screen
const unseen = 'absolute size-px whitespace-nowrap [clip-path:inset(50%)]';
const twoLines = 'line-clamp-2 leading-[1.2] whitespace-normal';

export function identityLook(place: IdentityPlace, wide: boolean): { box: string; logo: string; gear: string; name: string } {
  switch (place) {
    case 'menu':
      // one header for every company: from the desktop up the logo on the left and the name beside it
      return {
        box: cn(box, 'min-w-0 min-[861px]:w-full min-[861px]:justify-start min-[861px]:gap-2.5', wide ? 'flex w-full justify-center' : 'min-[861px]:flex'),
        logo: cn('h-9 w-auto max-w-36 object-contain min-[861px]:max-w-full min-[861px]:shrink-0 min-[861px]:object-left', wide && 'min-[861px]:h-11'),
        gear: 'size-9 shrink-0 object-contain',
        // the phone's bar keeps only the logo
        name: cn(name, 'tracking-[-0.01em] max-[861px]:hidden min-[861px]:max-w-full min-[861px]:text-[0.875rem] min-[861px]:font-semibold', 'min-[861px]:wrap-break-word', wide ? unseen : twoLines),
      };
    case 'participant':
      return {
        box: cn(box, 'min-w-0', wide && 'flex w-full justify-center'),
        logo: cn(logo, wide && 'max-w-full max-[681px]:max-w-full'),
        gear: 'block size-[3rem] flex-none object-contain',
        name: cn(name, wide ? unseen : cn(twoLines, 'wrap-anywhere')),
      };
    case 'login': {
      // any logo stands in a white square: it works over any background or cover
      const square = 'size-11 flex-[0_0_2.75rem] rounded-[0.75rem] bg-white object-contain p-[0.45rem] shadow-[0_0.5rem_1.25rem_rgb(0_0_0/18%)]';
      return {
        box: cn(box, 'relative z-1 gap-[0.85rem] text-white'),
        logo: cn(square, 'max-w-[10.25rem] max-[681px]:max-w-30'),
        // the operation's way in: the gear opens with half a turn
        gear: cn(square, 'motion-safe:group-data-banner/panel:animate-brand-turn'),
        // and the name rises with the yellow line stretching under it; with less motion the line is simply there
        name: cn(name, 'relative z-1 tracking-[-0.02em] text-white max-[681px]:text-[1rem]',
          'group-data-banner/panel:after:absolute group-data-banner/panel:after:inset-x-0 group-data-banner/panel:after:-bottom-[0.4rem] group-data-banner/panel:after:h-0.5 group-data-banner/panel:after:origin-left group-data-banner/panel:after:rounded-full group-data-banner/panel:after:bg-signal group-data-banner/panel:after:content-[\'\']',
          'motion-safe:group-data-banner/panel:animate-login-name motion-safe:group-data-banner/panel:after:animate-brand-line motion-safe:group-data-banner/panel:after:[animation-delay:380ms]'),
      };
    }
    case 'form':
      return {
        box,
        logo: 'h-11 w-auto max-w-40 object-contain max-[760px]:h-9',
        gear: 'size-11',
        name: cn(name, 'text-base font-bold max-[681px]:text-base'),
      };
    default:
      return { box, logo, gear: 'block size-[3rem] flex-none object-contain', name };
  }
}
