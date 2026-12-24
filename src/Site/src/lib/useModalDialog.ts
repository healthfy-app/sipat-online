import { useEffect, useRef } from 'react';

/**
 * Keeps a native `<dialog>` as `open` says, as a modal. `prepare` runs each time it is about to open, with what the page
 * has at that moment: a change of it while the dialog is up does nothing.
 */
export function useModalDialog(open: boolean, prepare: () => void) {
  const ref = useRef<HTMLDialogElement>(null);
  const opening = useRef(prepare);
  opening.current = prepare;
  useEffect(() => {
    const dialog = ref.current;
    if (!dialog) return;
    if (open && !dialog.open) {
      opening.current();
      dialog.showModal();
    }
    if (!open && dialog.open) dialog.close();
  }, [open]);
  return ref;
}
