const steps = [
  <>Entre no Asaas pelo computador e abra <strong>Integrações</strong>, <strong>Chaves de API</strong>.</>,
  <>Crie uma chave com o nome <strong>SIPAT Online</strong> e sem data para expirar.</>,
  <>Copie a chave inteira: o Asaas só mostra uma vez. Cole aqui embaixo.</>,
];

/** Where the key comes from, in the order it is done at Asaas. */
export function KeySteps() {
  return (
    <ol className="m-0 grid list-none gap-2.5 rounded-md bg-muted/60 p-4">
      {steps.map((step, index) => (
        <li className="flex items-start gap-2.5 text-sm leading-relaxed" key={index}>
          <span aria-hidden="true" className="grid size-[22px] shrink-0 place-items-center rounded-full bg-primary text-xs font-bold text-primary-foreground">{index + 1}</span>
          <span>{step}</span>
        </li>
      ))}
    </ol>
  );
}
