import { clearCompanyAdministration } from './companyAccess';

/** The address opened no portal: which address it was, and the way back to the start. */
export function UnavailablePortal({ message }: { message: string }) {
  return (
    <main className="grid min-h-screen place-items-center bg-background p-4 text-foreground">
      <div className="grid w-full max-w-md gap-3 rounded-xl bg-card p-8 shadow-card" role="alert">
        <p className="m-0 text-[0.6875rem] font-bold uppercase tracking-[0.08em] text-primary">SIPAT ONLINE</p>
        <h1 className="m-0 text-2xl font-semibold leading-tight tracking-tight">Este portal não está disponível</h1>
        <p className="m-0 text-muted-foreground">{message}</p>
        <p className="m-0 text-sm text-muted-foreground">
          Endereço acessado: <strong className="text-foreground">{window.location.host}</strong>. O endereço de cada empresa
          começa pelo identificador dela. Confira se ele está escrito exatamente como foi cadastrado.
        </p>
        <a className="mt-2 inline-flex min-h-9 w-fit items-center rounded-md border border-border bg-card px-4 text-sm font-semibold text-foreground no-underline hover:bg-accent" href="/platform" onClick={clearCompanyAdministration}>
          Voltar ao início
        </a>
      </div>
    </main>
  );
}
