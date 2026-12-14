import type { LucideIcon } from 'lucide-react';

/**
 * What the buyer does instead of typing a card: a Pix, or the boleto they came from. It leaves the page when it works, and
 * throws what the buyer should read when it does not.
 */
export interface Instead { icon: LucideIcon; go: string; going: string; act: () => Promise<void> }
