import { Check, X } from 'lucide-react';
import type { ReactNode } from 'react';

/** What the coordination gives, and what it does not. */
export function WhatItGives() {
  const yes = ['acompanhar a unidade', 'cadastrar e liberar pessoas', 'montar e publicar treinamentos da unidade'];
  const no = ['as outras unidades', 'quem está sem unidade', 'identidade visual, plano e lista do RH'];
  const list = (title: string, items: string[], mark: ReactNode) => <div className="grid content-start gap-1">
    <strong className="text-[0.6875rem] font-semibold uppercase tracking-[0.06em] text-muted-foreground">{title}</strong>
    <ul className="m-0 grid list-none gap-1 p-0">{items.map(item => <li className="flex items-start gap-1.5" key={item}>{mark}{item}</li>)}</ul>
  </div>;
  return <div className="grid gap-3 rounded-lg bg-muted/60 p-3 text-sm leading-snug">
    <div className="grid grid-cols-2 gap-3 max-sm:grid-cols-1">
      {list('Passa a', yes, <Check aria-hidden="true" className="mt-0.5 size-4 shrink-0 text-success" />)}
      {list('Não vê', no, <X aria-hidden="true" className="mt-0.5 size-4 shrink-0 text-muted-foreground" />)}
    </div>
    <p className="m-0 text-muted-foreground">O login, a senha e os treinamentos da pessoa continuam os mesmos.</p>
  </div>;
}
