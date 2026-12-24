/** "R$ 981,00", with the cents: what an order costs. */
export const money = (value: number) => value.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' });
