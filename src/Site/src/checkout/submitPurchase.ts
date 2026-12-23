import { useRef } from 'react';
import { newRequest, placeOrder, type NewOrder, type Order } from './payment';
import type { Way } from './ways';

/**
 * Sends the order. Trying the same purchase again carries the same request id, so it cannot make a second order; anything
 * changed in it gets a new one.
 */
export function useSubmitPurchase() {
  const sent = useRef({ content: '', request: '' });
  return (purchase: Omit<NewOrder, 'request'>, way: Way): Promise<Order> => {
    const content = JSON.stringify(purchase);
    if (sent.current.content !== content) sent.current = { content, request: newRequest() };
    return placeOrder({ ...purchase, request: sent.current.request }, way);
  };
}
