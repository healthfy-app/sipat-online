/** "R$ 981,00", with the cents: what an order costs, and each month of a card. */
export const money = (value: number) => value.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' });
