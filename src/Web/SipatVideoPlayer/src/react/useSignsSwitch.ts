import { useState } from 'react';

const signsKey = 'sipat-player-libras';

/** Libras stays as the person left it on this device; nothing of the avatar is loaded until it is turned on. */
export function useSignsSwitch() {
  const [signing, setSigning] = useState(() => {
    try { return window.localStorage.getItem(signsKey) === 'on'; } catch { return false; }
  });
  function chooseSigning(on: boolean) {
    setSigning(on);
    try { window.localStorage.setItem(signsKey, on ? 'on' : 'off'); } catch { /* private mode */ }
  }

  return { signing, chooseSigning };
}
