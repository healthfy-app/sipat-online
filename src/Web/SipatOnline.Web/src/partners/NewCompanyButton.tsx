import { Plus } from 'lucide-react';
import { useState } from 'react';
import { Button } from '@/components/ui/button';
import { getErrorMessage } from '@/courseEditor/courseFormat';
import { useLeaving } from '@/lib/leaving';
import { partnerPurchasePage } from './api';

/**
 * "Nova empresa": the partner buys each company at the site's checkout, at its resale table. The button asks the server
 * for the checkout of this partner and goes there; the company bought appears on the panel.
 */
export default function NewCompanyButton({ className }: { className?: string }) {
  const [busy, setBusy] = useLeaving();
  const [error, setError] = useState('');
  const open = async () => {
    setBusy(true); setError('');
    try {
      window.location.assign((await partnerPurchasePage()).url);
    } catch (failure) {
      setError(getErrorMessage(failure));
      setBusy(false);
    }
  };
  return (
    <span className={className}>
      <Button className="w-full" disabled={busy} onClick={() => void open()}><Plus aria-hidden="true" />{busy ? 'Abrindo o pagamento...' : 'Nova empresa'}</Button>
      {error && <span className="mt-1 block text-xs font-medium text-destructive" role="alert">{error}</span>}
    </span>
  );
}
