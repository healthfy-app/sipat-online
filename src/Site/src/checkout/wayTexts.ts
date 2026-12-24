import { CreditCard, QrCode, ReceiptText, type LucideIcon } from 'lucide-react';
import type { Way } from './ways';

export interface WayText { icon: LucideIcon; title: string; detail: string; alone: string; lead: string; next: string; go: string; going: string }

const atOnce = 'Assim que o pagamento for aprovado, você cria a senha e o portal entra no ar.';
const renewedAtOnce = 'Assim que o pagamento for aprovado, a sua SIPAT abre de novo por 30 dias.';
const renewedBoleto = { lead: 'Com o boleto gerado, a nossa equipe pode liberar a renovação antes da compensação. Se não liberar, ela abre quando o banco confirmar.', next: 'O boleto sai no nome e no CNPJ da empresa, com PDF e linha digitável. A renovação abre quando o banco confirmar o pagamento, ou antes, se a nossa equipe liberar.' };

/** What each way is, what happens next and what the button does. */
export const texts: Record<Way, WayText> = {
  pix: {
    icon: QrCode, title: 'Pix', detail: 'Aprovado em segundos', alone: 'Pague com Pix', lead: atOnce,
    next: 'No próximo passo aparece o QR Code, para ler com o app do banco, e o código para copiar e colar. A confirmação costuma sair em segundos.',
    go: 'Gerar o Pix', going: 'Gerando o Pix…',
  },
  card: {
    icon: CreditCard, title: 'Cartão de crédito', detail: 'À vista, no crédito', alone: 'Pague com cartão', lead: atOnce,
    next: 'No próximo passo você abre a página do Asaas, que processa o pagamento, e digita o cartão lá. A SIPAT Online não recebe nem guarda o número.',
    go: 'Continuar para o cartão', going: 'Preparando…',
  },
  boleto: {
    icon: ReceiptText, title: 'Boleto', detail: 'No CNPJ da empresa', alone: 'Pague por boleto', lead: 'Com o boleto gerado, você já cria a senha. Não precisa esperar o banco.',
    next: 'O boleto sai no nome e no CNPJ da empresa, com PDF e linha digitável. Depois que você cria a senha, a nossa equipe libera o portal e avisa por e-mail.',
    go: 'Gerar o boleto', going: 'Gerando o boleto…',
  },
};

/** What a way promises and what comes after the button, which for another SIPAT of a company is said differently. */
export function promiseOf(way: Way, renewal: boolean): { lead: string; next: string } {
  if (!renewal) return texts[way];
  return way === 'boleto' ? renewedBoleto : { lead: renewedAtOnce, next: texts[way].next };
}

/** What the step is called: with a choice to make it asks, and with one way it names it. */
export const titleOf = (off: boolean, choice: boolean, alone: string) => off ? 'Feche a compra com a gente' : choice ? 'Como você quer pagar?' : alone;
