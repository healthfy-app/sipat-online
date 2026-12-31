import * as DialogPrimitive from '@radix-ui/react-dialog';
import { ChevronLeft, X } from 'lucide-react';
import { useContext, useEffect, useState, type ReactNode } from 'react';
import { BrandThemeContext } from '@/branding';
import { cn } from '@/lib/utils';

interface SheetFrameProps {
  title: string;
  /** The title is somebody's name, and not words of ours. */
  named?: boolean;
  description?: ReactNode;
  /** What was on the panel before, to go back to. */
  back?: { label: string; named?: boolean; onBack: () => void };
  onClose: () => void;
  busy?: boolean;
  className?: string;
  children: ReactNode;
}

/** Painel lateral (drawer) do design system, para formulários mais longos: o conteúdo rola sob o título. */
export function Sheet({ children, ...frame }: SheetFrameProps) {
  return <SheetFrame {...frame}><div className="min-h-0 flex-1 overflow-y-auto px-5 py-5">{children}</div></SheetFrame>;
}

/**
 * The panel itself, for who scrolls what is in it in a way of their own.
 * Mesmo comportamento do Dialog: monta aberto, devolve o foco e bloqueia o fechamento enquanto `busy`.
 */
export function SheetFrame({ title, named = false, description, back, onClose, busy = false, className, children }: SheetFrameProps) {
  const theme = useContext(BrandThemeContext);
  const [returnFocus] = useState(() => document.activeElement as HTMLElement | null);
  useEffect(() => () => { if (returnFocus?.isConnected) returnFocus.focus(); }, [returnFocus]);

  return (
    <DialogPrimitive.Root open onOpenChange={(open) => { if (!open && !busy) onClose(); }}>
      <DialogPrimitive.Portal>
        <DialogPrimitive.Overlay className="fixed inset-0 z-50 bg-scrim/40 animate-overlay-in" style={theme} />
        <DialogPrimitive.Content
          className={cn(
            'fixed inset-y-0 right-0 z-50 flex w-[min(30rem,100vw)] flex-col bg-card font-sans text-card-foreground shadow-overlay outline-none animate-sheet-in',
            className,
          )}
          data-slot="sheet"
          onCloseAutoFocus={(event) => event.preventDefault()}
          onEscapeKeyDown={(event) => { if (busy) event.preventDefault(); }}
          onInteractOutside={(event) => { if (busy) event.preventDefault(); }}
          onOpenAutoFocus={(event) => {
            const target = (event.currentTarget as HTMLElement | null)?.querySelector<HTMLElement>('[data-autofocus]');
            if (target) { event.preventDefault(); target.focus(); }
          }}
          style={theme}
        >
          <header className="flex items-start justify-between gap-4 border-b border-border px-5 py-4">
            <div className="grid min-w-0 justify-items-start gap-1">
              {back && (
                <button
                  className="relative m-0 -ml-1 inline-flex max-w-full cursor-pointer items-center gap-0.5 rounded-sm border-0 bg-transparent p-0 text-xs font-semibold text-primary after:absolute after:-inset-x-2 after:-inset-y-2.5 hover:underline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring disabled:opacity-40"
                  disabled={busy}
                  onClick={back.onBack}
                  type="button"
                >
                  <ChevronLeft aria-hidden="true" className="size-3.5 shrink-0" />
                  <span className="sr-only">Voltar para</span>{' '}
                  <span className="truncate" data-no-translate={back.named || undefined}>{back.label}</span>
                </button>
              )}
              <DialogPrimitive.Title className="m-0 text-lg font-semibold leading-snug tracking-tight [overflow-wrap:anywhere]" data-no-translate={named || undefined}>{title}</DialogPrimitive.Title>
              {description
                ? <DialogPrimitive.Description className="m-0 text-sm text-muted-foreground" asChild><div>{description}</div></DialogPrimitive.Description>
                : <DialogPrimitive.Description className="sr-only" data-no-translate={named || undefined}>{title}</DialogPrimitive.Description>}
            </div>
            <DialogPrimitive.Close
              aria-label={named ? 'Fechar' : `Fechar ${title.toLowerCase()}`}
              className="m-0 inline-grid size-8 min-h-8 shrink-0 cursor-pointer place-items-center rounded-md border-0 bg-transparent p-0 text-muted-foreground transition-colors hover:bg-muted hover:text-foreground disabled:opacity-40"
              disabled={busy}
            >
              <X className="size-4" />
            </DialogPrimitive.Close>
          </header>
          {children}
        </DialogPrimitive.Content>
      </DialogPrimitive.Portal>
    </DialogPrimitive.Root>
  );
}
