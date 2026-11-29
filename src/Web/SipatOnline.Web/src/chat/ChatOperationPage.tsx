import { X } from 'lucide-react';
import { useCallback, useEffect, useState, type FormEvent } from 'react';
import {
  addChatWords, listChatCompanies, listChatWords, removeChatWord, setChatCompany, setChatUnit,
  type ChatBlockedWord, type ChatCompanySwitch,
} from '@/api';
import { Button } from '@/components/ui/button';
import { Page, PageHeader } from '@/components/ui/page';
import { cn } from '@/lib/utils';

const message = (error: unknown): string => (error instanceof Error ? error.message : 'Não foi possível concluir. Tente de novo.');

function Switch({ checked, disabled, label, onChange }: { checked: boolean; disabled?: boolean; label: string; onChange: (next: boolean) => void }) {
  return (
    <button aria-checked={checked} aria-label={label} className="flex min-h-0 shrink-0 cursor-pointer items-center gap-2 rounded-full border-0 bg-transparent p-1 disabled:cursor-not-allowed disabled:opacity-40 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring"
      disabled={disabled} onClick={() => onChange(!checked)} role="switch" type="button">
      <span className={cn('w-16 text-right text-xs font-semibold', checked ? 'text-[#14694b]' : 'text-muted-foreground')}>{checked ? 'Ligado' : 'Desligado'}</span>
      {/* the track is a plain block with its own measures: the old screens' rules for buttons do not reach it */}
      <span className={cn('relative block h-5 w-9 rounded-full transition-colors duration-200', checked ? 'bg-[#14694b]' : 'bg-input')}>
        <span className={cn('absolute top-0.5 left-0.5 block size-4 rounded-full bg-white shadow-panel transition-transform duration-200 ease-out-soft', checked && 'translate-x-4')} />
      </span>
    </button>
  );
}

/** Where the operation decides the chat: which companies and units have it, and the words nobody gets through. */
export default function ChatOperationPage() {
  const [companies, setCompanies] = useState<ChatCompanySwitch[] | null>(null);
  const [words, setWords] = useState<ChatBlockedWord[] | null>(null);
  const [text, setText] = useState('');
  const [error, setError] = useState('');
  const [search, setSearch] = useState('');

  const load = useCallback(() => {
    listChatCompanies().then(setCompanies, failure => setError(message(failure)));
    listChatWords().then(setWords, failure => setError(message(failure)));
  }, []);
  useEffect(load, [load]);

  const act = async (action: () => Promise<unknown>) => {
    setError('');
    try { await action(); } catch (failure) { setError(message(failure)); }
    load();
  };
  const add = (event: FormEvent) => {
    event.preventDefault();
    const list = text.split(/[\n,;]+/).map(word => word.trim()).filter(Boolean);
    if (list.length === 0) return;
    void act(async () => { await addChatWords(list); setText(''); });
  };
  const shown = (companies ?? []).filter(company => company.name.toLocaleLowerCase('pt-BR').includes(search.trim().toLocaleLowerCase('pt-BR')));

  return (
    <Page>
      <PageHeader description="Ligue o chat por empresa e por unidade, e mantenha a lista de palavras que não passam." eyebrow="Operação" title="Chat" />
      {error && <p className="m-0 rounded-lg bg-destructive-soft px-4 py-3 text-sm text-destructive" role="alert">{error}</p>}

      <section aria-labelledby="chat-companies" className="grid gap-3 rounded-xl bg-card p-5 shadow-card">
        <div className="flex flex-wrap items-end justify-between gap-3">
          <div className="grid gap-1">
            <h2 className="m-0 text-lg font-semibold tracking-tight" id="chat-companies">Empresas</h2>
            <p className="m-0 text-sm text-muted-foreground">O chat faz parte do plano Diamante e começa desligado. Ligada a empresa, cada unidade ativa ganha o seu grupo; desligue as que ficam de fora.</p>
          </div>
          <input aria-label="Buscar empresa" className="h-9 w-56 rounded-lg border border-border bg-card px-3 text-sm outline-none focus:border-primary max-sm:w-full"
            onChange={event => setSearch(event.target.value)} placeholder="Buscar empresa" type="search" value={search} />
        </div>
        {companies === null ? <p className="m-0 text-sm text-muted-foreground">Carregando…</p> : shown.length === 0 ? <p className="m-0 text-sm text-muted-foreground">Nenhuma empresa encontrada.</p> : (
          <ul className="m-0 grid list-none gap-2 p-0">
            {shown.map(company => (
              <li className="grid gap-2 rounded-lg border border-border p-3.5" key={company.id}>
                <div className="flex items-center gap-3">
                  <span className="grid min-w-0 flex-1">
                    <strong className="truncate text-[0.9375rem]">{company.name}</strong>
                    <span className="text-xs text-muted-foreground">
                      Plano {company.plan}{company.inPlan ? (company.enabled ? ' · chat ligado' : ' · chat desligado') : ' · o chat não faz parte deste plano'}
                    </span>
                  </span>
                  <Switch checked={company.enabled} disabled={!company.inPlan && !company.enabled} label={`Chat da empresa ${company.name}`}
                    onChange={next => void act(() => setChatCompany(company.id, next))} />
                </div>
                {company.enabled && company.units.length > 0 && (
                  <ul className="m-0 grid list-none gap-1.5 border-t border-border p-0 pt-2.5 sm:grid-cols-2">
                    {company.units.map(unit => (
                      <li className="flex items-center gap-3 rounded-md bg-secondary px-3 py-2" key={unit.id}>
                        <span className="min-w-0 flex-1 truncate text-sm">{unit.name}</span>
                        <Switch checked={unit.enabled} label={`Grupo da unidade ${unit.name}`} onChange={next => void act(() => setChatUnit(company.id, unit.id, next))} />
                      </li>
                    ))}
                  </ul>
                )}
              </li>
            ))}
          </ul>
        )}
      </section>

      <section aria-labelledby="chat-words" className="grid gap-3 rounded-xl bg-card p-5 shadow-card">
        <div className="grid gap-1">
          <h2 className="m-0 text-lg font-semibold tracking-tight" id="chat-words">Palavras bloqueadas</h2>
          <p className="m-0 text-sm text-muted-foreground">
            Vale para todas as empresas. Uma mensagem com uma destas palavras não é enviada, mesmo escrita com acento, letra repetida,
            número no lugar de letra ou letras separadas. Palavras de até quatro letras bloqueiam só quando aparecem inteiras.
          </p>
        </div>
        <form className="flex items-start gap-2 max-sm:flex-col" onSubmit={add}>
          <textarea aria-label="Palavras para bloquear" className="min-h-18 flex-1 rounded-lg border border-border bg-card px-3 py-2 font-sans text-sm outline-none focus:border-primary max-sm:w-full"
            onChange={event => setText(event.target.value)} placeholder="Uma palavra por linha, ou separadas por vírgula" value={text} />
          <Button disabled={text.trim().length === 0} type="submit">Bloquear</Button>
        </form>
        {words === null ? <p className="m-0 text-sm text-muted-foreground">Carregando…</p> : words.length === 0
          ? <p className="m-0 text-sm text-muted-foreground">Nenhuma palavra bloqueada ainda.</p>
          : (
            <ul className="m-0 flex list-none flex-wrap gap-1.5 p-0">
              {words.map(word => (
                <li className="flex items-center gap-1 rounded-full bg-secondary py-1 pr-1 pl-3 text-sm" key={word.id}>
                  {word.word}
                  <button aria-label={`Liberar a palavra ${word.word}`} className="grid size-6 cursor-pointer place-items-center rounded-full border-0 bg-transparent p-0 text-muted-foreground hover:bg-border hover:text-foreground focus-visible:outline-2 focus-visible:outline-ring"
                    onClick={() => void act(() => removeChatWord(word.id))} type="button"><X aria-hidden="true" className="size-3.5" /></button>
                </li>
              ))}
            </ul>
          )}
      </section>
    </Page>
  );
}
