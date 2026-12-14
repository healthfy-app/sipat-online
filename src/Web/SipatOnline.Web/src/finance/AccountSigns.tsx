import { TriangleAlert } from 'lucide-react';
import { useState } from 'react';
import { Button } from '@/components/ui/button';
import { getErrorMessage } from '@/courseEditor/courseFormat';
import { when } from './format';

type Failure = 'Silent' | 'Refused' | 'Charge';

/** What the server knows of how an account at PicPay is doing. */
interface Pulse { answeredAt: string | null; failedAt: string | null; failure: Failure | null; failing: boolean }

const moment = (at: string | null) => (at ? when.format(new Date(at)) : null);

/**
 * What tells whether an account works: the server asks PicPay from time to time, and here it is asked right away. `signs`
 * are the things it did last, each with what to say while it did none.
 */
export function AccountSigns({ account, signs, failures, onCheck }: {
  account: Pulse; signs: { name: string; at: string | null; none: string }[]; failures: Record<Failure, string>; onCheck: () => Promise<void>;
}) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [checked, setChecked] = useState(false);

  const check = async () => {
    setBusy(true); setError(''); setChecked(false);
    try { await onCheck(); setChecked(true); } catch (failure) { setError(getErrorMessage(failure)); } finally { setBusy(false); }
  };

  return (
    <div className="grid gap-3 rounded-md bg-muted/60 p-4">
      {account.failing && account.failure && <p className="m-0 flex items-start gap-2 text-sm font-medium text-destructive" role="alert"><TriangleAlert aria-hidden="true" className="mt-0.5 size-4 shrink-0" />{failures[account.failure]}</p>}
      <dl className="m-0 grid gap-x-6 gap-y-2 text-sm sm:grid-cols-[max-content_1fr]">
        {[{ name: 'Última resposta do PicPay', at: account.answeredAt, none: 'Nenhuma ainda' }, ...signs].map(sign => <div className="contents" key={sign.name}>
          <dt className="text-muted-foreground">{sign.name}</dt>
          <dd className="m-0 font-medium tabular-nums">{moment(sign.at) ?? sign.none}</dd>
        </div>)}
        <dt className="text-muted-foreground">Última falha</dt>
        <dd className="m-0 font-medium tabular-nums">{account.failedAt ? `${moment(account.failedAt)}${!account.failing && account.failure ? ` · ${failures[account.failure]}` : ''}` : 'Nenhuma'}</dd>
      </dl>
      <div className="flex flex-wrap items-center gap-3">
        <Button disabled={busy} onClick={() => void check()} size="sm" variant="outline">{busy ? 'Testando...' : 'Testar agora'}</Button>
        <span className="text-sm text-muted-foreground" role="status">{error || (checked && (!account.failing || account.failure === 'Charge') ? 'O PicPay aceitou as credenciais.' : 'Testa as credenciais. Nada é cobrado.')}</span>
      </div>
    </div>
  );
}
