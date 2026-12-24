import { useRef, useState } from 'react';
import { newRequest, OrderError, placeOrder, type NewOrder, type Order } from './payment';
import type { Way } from './ways';

/**
 * Sends the order. Trying the same purchase again carries the same request id, so it cannot make a second order; anything
 * changed in it gets a new one.
 */
function useSubmitPurchase() {
  const sent = useRef({ content: '', request: '' });
  return (purchase: Omit<NewOrder, 'request'>, way: Way): Promise<Order> => {
    const content = JSON.stringify(purchase);
    if (sent.current.content !== content) sent.current = { content, request: newRequest() };
    return placeOrder({ ...purchase, request: sent.current.request }, way);
  };
}

/**
 * The click that pays: the order is placed and the page of it takes over, or what the server refused is shown. An address
 * that is taken is said in the first step, at its field.
 */
export function usePlaceOrder({ onPlaced, onAddressRefused }: { onPlaced: (order: Order) => void; onAddressRefused: (message: string) => void }) {
  const [placing, setPlacing] = useState(false);
  const [refusal, setRefusal] = useState<string | null>(null);
  const submit = useSubmitPurchase();

  const place = async (purchase: Omit<NewOrder, 'request'>, way: Way) => {
    setPlacing(true);
    setRefusal(null);
    try {
      onPlaced(await submit(purchase, way));
    } catch (problem) {
      setPlacing(false);
      const message = problem instanceof Error ? problem.message : 'Não foi possível gerar a cobrança. Tente de novo.';
      if (problem instanceof OrderError && (problem.code === 'order.key.taken' || problem.code.startsWith('tenant.key'))) onAddressRefused(message);
      else setRefusal(message);
    }
  };

  return { placing, refusal, clearRefusal: () => setRefusal(null), place };
}
