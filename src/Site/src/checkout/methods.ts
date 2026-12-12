import { CreditCard, FileText, QrCode, type LucideIcon } from 'lucide-react';
import type { Method } from './payment';

/** The ways to pay, as the checkout offers them and as an order offers the others. */
export const methods: { id: Method; label: string; note: string; action: string; icon: LucideIcon }[] = [
  { id: 'pix', label: 'Pix', note: 'Aprovado na hora', action: 'Pagar com Pix', icon: QrCode },
  { id: 'card', label: 'Cartão de crédito', note: 'Aprovado na hora, à vista', action: 'Pagar com cartão', icon: CreditCard },
  { id: 'boleto', label: 'Boleto', note: 'Libera quando o banco confirmar', action: 'Gerar boleto', icon: FileText },
];
