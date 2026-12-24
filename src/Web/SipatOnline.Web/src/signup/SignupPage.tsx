import { useEffect, useState } from 'react';
import { useLocation, useNavigate } from 'react-router-dom';
import type { IdentitySession, TenantBranding } from '@/api';
import AlreadyIn from './AlreadyIn';
import { cardTheme } from './badge/cardColors';
import { forget, markSharedDevice } from './draft';
import SignupForm from './SignupForm';
import { keyInAddress } from './signupKey';
import { doorSlot } from './signupSteps';
import TypeKey from './TypeKey';

/**
 * The signup of who is of the company and has no access yet: by its link, whose key comes in the address, or straight from
 * the login page, without one. The person puts their own badge together one thing at a time, and at the end the badge
 * waits for the company, on a screen that sees by itself when they are let in.
 */
export default function SignupPage({ tenant, session, onSignIn, onSignOut, landing }: {
  tenant: TenantBranding; session: IdentitySession | null;
  onSignIn: (login: string, password: string) => Promise<IdentitySession>; onSignOut: () => Promise<void>; landing: (session: IdentitySession) => string;
}) {
  const location = useLocation();
  const navigate = useNavigate();
  const key = keyInAddress(location.hash);
  const slot = key ?? doorSlot;
  const typing = !key && new URLSearchParams(location.search).has('chave');
  // signing in from the badge: the page goes on to the trainings, without passing by "you are already in"
  const [entering, setEntering] = useState(false);

  useEffect(() => {
    const title = document.title;
    document.title = `Cadastro · ${tenant.tenantName}`;
    // the page of a key is not for search engines, and tells no other site where the person came from
    const tags = [['robots', 'noindex, nofollow'], ['referrer', 'no-referrer']].map(([name, content]) => {
      const tag = document.createElement('meta');
      tag.name = name;
      tag.content = content;
      document.head.append(tag);
      return tag;
    });
    return () => { document.title = title; tags.forEach(tag => tag.remove()); };
  }, [tenant.tenantName]);

  const enter = async (login: string, password: string) => {
    setEntering(true);
    try {
      const signedIn = await onSignIn(login, password);
      // who comes next on this device does not find this person's badge
      forget(slot);
      navigate(landing(signedIn), { replace: true });
    } catch (error) { setEntering(false); throw error; }
  };
  const page = session && !entering
    ? <AlreadyIn landing={landing} session={session} tenant={tenant} onSignOut={async () => { await onSignOut(); forget(slot); markSharedDevice(); }} />
    : typing ? <TypeKey onKey={typed => navigate({ pathname: location.pathname, hash: `#${typed}` })} tenant={tenant} />
      : <SignupForm key={slot} linkKey={key} onEnter={enter} tenant={tenant} />;
  return <div className="contents" style={cardTheme(tenant.primaryColor)}>{page}</div>;
}
