import { useEffect, useState } from 'react';
import { ApiError, getSignupWays, openSignup, type SignupOpening } from '@/api';
import type { Sent } from './draft';
import { breath, isPassing, say } from './signupTalk';

/**
 * What the signup page opens with: the link (or the door of the login page) as the company set it, asked again while the
 * server does not answer; whether it is closed; and whether there are keys to tell of. Nothing is asked once it was sent.
 */
export function useSignupOpening(linkKey: string | null, sent: Sent | null) {
  const [opening, setOpening] = useState<SignupOpening | null>(null);
  const [closed, setClosed] = useState('');
  // the company takes nobody from the login page: what is left is a key
  const [doorless, setDoorless] = useState(false);
  const [links, setLinks] = useState(false);
  const [unreachable, setUnreachable] = useState('');
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    if (sent) return;
    let current = true;
    setUnreachable('');
    const load = async () => {
      for (let tries = 0; current; tries++) {
        try {
          const found = await openSignup(linkKey);
          if (current) setOpening(found);
          return;
        } catch (error) {
          if (!current) return;
          if (error instanceof ApiError && /^signup\.(link|door)\./.test(error.code ?? '')) {
            if (linkKey === null) setDoorless(true); else setClosed(error.message);
            return;
          }
          if (tries >= 3 || !isPassing(error)) { setUnreachable(say(error)); return; }
          await breath(tries);
        }
      }
    };
    void load();
    return () => { current = false; };
  }, [linkKey, attempt, sent]);
  // who came without a key is told of the keys only where there is one to have
  useEffect(() => {
    if (linkKey !== null) return;
    let current = true;
    getSignupWays().then(ways => { if (current) setLinks(ways.links); }, () => undefined);
    return () => { current = false; };
  }, [linkKey]);

  return { opening, closed, setClosed, doorless, links, unreachable, openAgain: () => setAttempt(value => value + 1) };
}
