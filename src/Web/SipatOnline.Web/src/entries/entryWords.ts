import type { EntryPayment, EntryRow, EntryState } from '@/api';
import { money } from '@/finance/format';

/** A status about to be changed: the door of a company or where its money is, one apart from the other. */
export type EntryChange = { row: EntryRow; what: 'entry'; to: EntryState } | { row: EntryRow; what: 'payment'; to: EntryPayment };

/** What a change does, said before it is made. */
export interface Asking { title: string; description: string; points: string[]; confirm: string; danger: boolean }

/** Null for a change that needs no second look: letting in, and taking back what was said by hand. */
export function askingOf(change: EntryChange): Asking | null {
  const { row } = change;
  const order = `Pedido ${row.number}, de ${money(row.value)}.`;
  const isOpen = row.entry === 'Allowed' && row.companyId !== null;
  const boleto = row.payment === 'Pending' && row.boleto !== null && !row.boleto.over;
  if (change.what === 'entry') {
    if (change.to === 'Allowed' || (change.to === 'Waiting' && !isOpen)) return null;
    if (change.to === 'Waiting') return {
      title: `Voltar a ${row.company} para a espera?`, description: 'Nada é apagado, e você libera de novo quando quiser.', danger: false, confirm: 'Voltar para a espera',
      points: [
        'O portal para de abrir na hora, para participantes e administradores.',
        row.payment === 'Pending' ? 'O pagamento continua pendente. Se for confirmado, a entrada é liberada sozinha.' : 'O pagamento continua como está.',
      ],
    };
    return {
      title: `Bloquear a entrada da ${row.company}?`, description: 'Os dados ficam guardados, e você libera quando quiser.', danger: true, confirm: 'Bloquear a entrada',
      points: [
        isOpen ? 'O portal para de abrir na hora, para participantes e administradores.' : 'O portal não abre para ninguém da empresa.',
        ...(boleto ? ['O boleto continua valendo no banco. Se for pago, a empresa volta para esta lista para você decidir.'] : []),
        'Nenhum e-mail é enviado. A página do pedido diz que a entrada ainda não foi liberada e pede para falar com a gente.',
      ],
    };
  }
  if (change.to === 'Pending') return null;
  if (change.to === 'Paid') return {
    title: `Marcar a ${row.company} como paga?`, description: order, danger: false, confirm: 'Marcar como pago',
    points: [
      'Use quando o dinheiro entrou por fora ou o comprovante chegou antes do aviso do PicPay.',
      ...(row.entry === 'Waiting' ? ['A entrada é liberada junto.'] : []),
      ...(row.paidAt === null ? [`${row.name} recebe o e-mail de pagamento confirmado, e a venda entra no financeiro como recebida.`] : ['A venda volta a contar no financeiro como recebida.']),
      ...(boleto ? ['O boleto não é cancelado no PicPay: avise para não pagarem de novo.'] : []),
    ],
  };
  return {
    title: `Marcar o pagamento da ${row.company} como devolvido?`, description: order, danger: true, confirm: 'Marcar como devolvido',
    points: [
      'Aqui só fica anotado: quem devolve o dinheiro é você, no PicPay ou no banco.',
      'A venda deixa de contar no financeiro.',
      ...(row.entry === 'Allowed' ? ['A entrada continua liberada. Para fechar o portal, bloqueie a entrada.'] : []),
    ],
  };
}

/** What letting a company in brings about: its address opens, or there is a password to create first. Nobody writes to who got the money back. */
function openingOf(row: EntryRow): string {
  const isBack = row.payment === 'Refunded';
  if (row.companyId) return ` O endereço abre em até 10 minutos${isBack ? '' : `, e ${row.name} recebe o aviso por e-mail`}.`;
  return isBack ? '' : ` O portal abre assim que a senha for criada${row.payment === 'Paid' ? `, e ${row.name} recebe o link por e-mail` : ''}.`;
}

/** What is told once the change was made. */
export function doneOf({ row, what, to }: EntryChange): string {
  if (what === 'payment') {
    if (to === 'Pending') return `O pagamento da ${row.company} voltou a pendente.`;
    if (to === 'Refunded') return `O pagamento da ${row.company} foi marcado como devolvido.`;
    return `A ${row.company} foi marcada como paga.${row.entry === 'Waiting' ? ' A entrada foi liberada junto.' : ''}`;
  }
  if (to === 'Waiting') return `A ${row.company} voltou para a espera.${row.payment === 'Pending' ? ' Se o pagamento for confirmado, a entrada é liberada sozinha.' : ''}`;
  if (to === 'Blocked') return `A entrada da ${row.company} foi bloqueada.`;
  return `A ${row.company} foi liberada.${openingOf(row)}${row.payment === 'Pending' ? ' O pagamento continua pendente.' : ''}`;
}
