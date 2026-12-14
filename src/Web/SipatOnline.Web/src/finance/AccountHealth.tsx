import { CircleAlert, CircleCheck, CircleDashed, LoaderCircle, type LucideIcon } from 'lucide-react';
import type { PaymentAccount, PaymentStanding } from '@/api';
import { cn } from '@/lib/utils';

/** done: nothing to do; todo: something to do at Asaas; broken: the site cannot charge; unknown: Asaas did not say. */
type Mood = 'done' | 'todo' | 'broken' | 'unknown';
interface Item { mood: Mood; title: string; what?: string }

const looks: Record<Mood, { icon: LucideIcon; color: string }> = {
  done: { icon: CircleCheck, color: 'text-success' },
  todo: { icon: CircleAlert, color: 'text-warning' },
  broken: { icon: CircleAlert, color: 'text-destructive' },
  unknown: { icon: CircleDashed, color: 'text-muted-foreground' },
};

const approvals: Record<NonNullable<PaymentStanding['approval']>, Item> = {
  Approved: { mood: 'done', title: 'Conta aprovada' },
  Waiting: { mood: 'todo', title: 'Conta em análise', what: 'O Asaas está conferindo os dados. Não precisa fazer nada aqui.' },
  Pending: { mood: 'todo', title: 'Falta completar o cadastro no Asaas', what: 'Entre no Asaas e envie os dados ou documentos que ele pede.' },
  Rejected: { mood: 'broken', title: 'O Asaas recusou a conta', what: 'Fale com o suporte do Asaas para saber o motivo.' },
};

/** What the account needs to charge, each thing with what to do when it is missing. */
function itemsOf(account: PaymentAccount, standing: PaymentStanding | null): Item[] {
  const items: Item[] = [
    account.failing && account.failure === 'Refused' ? { mood: 'broken', title: 'O Asaas não aceita mais a chave', what: 'Crie outra chave no Asaas e use "Trocar a chave".' }
      : account.failing && account.failure === 'Silent' ? { mood: 'broken', title: 'O Asaas não respondeu', what: 'Costuma voltar sozinho. Teste de novo em alguns minutos.' }
        : { mood: 'done', title: 'Chave aceita pelo Asaas' },
  ];
  if (account.failing && account.failure === 'Charge')
    items.push({ mood: 'broken', title: 'Uma cobrança não pôde ser feita', what: 'Confira no Asaas se a conta está aprovada e se a forma de pagamento está liberada.' });
  if (!standing) return items;
  items.push(standing.approval ? approvals[standing.approval] : { mood: 'unknown', title: 'Não deu para ver se a conta está aprovada', what: 'Confira no Asaas.' });
  if (account.ways?.pix)
    items.push(standing.hasPixKey === null ? { mood: 'unknown', title: 'Não deu para ver a chave Pix', what: 'Confira no Asaas se há uma cadastrada.' }
      : standing.hasPixKey ? { mood: 'done', title: 'Chave Pix cadastrada' }
        : { mood: 'todo', title: 'Falta cadastrar uma chave Pix', what: 'Cadastre na área Pix do Asaas. Sem ela, cada código Pix só vale até o fim do dia.' });
  items.push(standing.isNotified ? { mood: 'done', title: 'Avisos de pagamento ligados' }
    : { mood: 'todo', title: 'Avisos de pagamento desligados', what: 'Nenhuma venda se perde: o sistema pergunta ao Asaas de tempos em tempos, só que demora mais. Teste de novo para ligar.' });
  return items;
}

/** How the account is doing, as a list to read in a glance. `asking` is while Asaas is being asked. */
export function AccountHealth({ account, standing, asking }: { account: PaymentAccount; standing: PaymentStanding | null; asking: boolean }) {
  return (
    <ul aria-label="Situação da conta" className="m-0 grid list-none gap-3 p-0">
      {itemsOf(account, standing).map(({ mood, title, what }) => {
        const { icon: Icon, color } = looks[mood];
        return (
          <li className="flex items-start gap-2.5 text-sm" key={title} role={mood === 'broken' ? 'alert' : undefined}>
            <Icon aria-hidden="true" className={cn('mt-px size-[18px] shrink-0', color)} />
            <span className="grid gap-0.5"><strong className="font-semibold">{title}</strong>{what && <span className="text-muted-foreground">{what}</span>}</span>
          </li>
        );
      })}
      {asking && !standing && <li className="flex items-center gap-2.5 text-sm text-muted-foreground"><LoaderCircle aria-hidden="true" className="size-[18px] shrink-0 animate-spin" />Perguntando ao Asaas...</li>}
    </ul>
  );
}
