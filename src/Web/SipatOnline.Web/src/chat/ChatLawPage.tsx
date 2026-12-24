import { useEffect, useState, type FormEvent, type ReactNode } from 'react';
import { exportChat, listChatExports, releaseChatPreservation, type ChatCompanySwitch, type ChatExportLine } from '@/api';
import { Button } from '@/components/ui/button';
import { saveFile } from '@/lib/saveFile';
import { sayError } from '@/lib/errorMessage';
import { brasiliaExact } from '@/lib/format';
import { dayLabel } from '@/access/dates';
import { limits } from '@/lib/limits';

const field = 'h-10 w-full rounded-lg border border-border bg-card px-3 font-sans text-sm text-foreground outline-none focus:border-primary';

function Field({ label, children }: { label: string; children: ReactNode }) {
  return <label className="grid gap-1 text-[0.8125rem] font-semibold">{label}{children}</label>;
}

/** The operation takes a company's chat out as Excel, between two dates, for a reason it has to state. */
export function ChatExports({ companies }: { companies: ChatCompanySwitch[] }) {
  const [companyId, setCompanyId] = useState(companies.find(company => company.enabled)?.id ?? companies[0]?.id ?? '');
  const [group, setGroup] = useState('todos');
  const [from, setFrom] = useState('');
  const [to, setTo] = useState('');
  const [requestedBy, setRequestedBy] = useState('');
  const [reason, setReason] = useState('');
  const [preserve, setPreserve] = useState(true);
  const [busy, setBusy] = useState(false);
  const [note, setNote] = useState('');
  const [history, setHistory] = useState<ChatExportLine[]>([]);
  const company = companies.find(item => item.id === companyId);

  useEffect(() => {
    let alive = true;
    setHistory([]);
    if (companyId) listChatExports(companyId).then(lines => { if (alive) setHistory(lines); }, failure => { if (alive) setNote(sayError(failure)); });
    return () => { alive = false; };
  }, [companyId]);

  const run = async (action: () => Promise<string>) => {
    setBusy(true);
    setNote('');
    try { setNote(await action()); setHistory(await listChatExports(companyId)); } catch (failure) { setNote(sayError(failure)); } finally { setBusy(false); }
  };
  const submit = (event: FormEvent) => {
    event.preventDefault();
    void run(async () => {
      const file = await exportChat(companyId, { from, to, group, requestedBy, reason, preserve });
      saveFile(file.blob, file.name);
      return `Arquivo gerado. SHA-256: ${file.sha256}`;
    });
  };

  return (
    <section aria-labelledby="chat-export" className="grid gap-4 rounded-xl bg-card p-5 shadow-card">
      <div className="grid gap-1">
        <h2 className="m-0 text-lg font-semibold tracking-tight" id="chat-export">Exportar conversas</h2>
        <p className="m-0 text-sm text-muted-foreground">Excel com as mensagens do período, inclusive as removidas. Use para apurar um caso, a pedido da empresa ou de autoridade. O arquivo nunca mostra quem denunciou.</p>
      </div>
      <form className="grid grid-cols-2 gap-3 max-sm:grid-cols-1" onSubmit={submit}>
        <Field label="Empresa"><select className={field} onChange={event => { setCompanyId(event.target.value); setGroup('todos'); }} value={companyId}>
          {companies.map(item => <option data-no-translate key={item.id} value={item.id}>{item.name}</option>)}</select></Field>
        <Field label="Grupo"><select className={field} onChange={event => setGroup(event.target.value)} value={group}>
          <option value="todos">Todos</option><option value="geral">Geral</option>
          {company?.units.map(unit => <option data-no-translate key={unit.id} value={unit.id}>{unit.name}</option>)}</select></Field>
        <Field label="Do dia"><input className={field} onChange={event => setFrom(event.target.value)} required type="date" value={from} /></Field>
        <Field label="Até o dia"><input className={field} onChange={event => setTo(event.target.value)} required type="date" value={to} /></Field>
        <Field label="Quem pediu (pessoa da empresa ou autoridade)"><input className={field} maxLength={limits.exportRequester} minLength={3} onChange={event => setRequestedBy(event.target.value)} required value={requestedBy} /></Field>
        <Field label="Motivo"><input className={field} maxLength={limits.exportReason} minLength={5} onChange={event => setReason(event.target.value)} placeholder="Ex.: apuração de denúncia de racismo" required value={reason} /></Field>
        <label className="col-span-full flex items-center gap-2 text-sm"><input checked={preserve} onChange={event => setPreserve(event.target.checked)} type="checkbox" />Preservar estas mensagens: não apagar aos 180 dias enquanto o caso estiver aberto</label>
        <div className="col-span-full flex flex-wrap gap-2">
          <Button disabled={busy || !companyId} type="submit">{busy ? 'Aguarde…' : 'Exportar Excel'}</Button>
          <Button disabled={busy || !from || !to || !companyId} onClick={() => {
            if (window.confirm(`Encerrar a preservação de ${dayLabel(from)} a ${dayLabel(to)}, em todos os grupos? As mensagens com mais de 180 dias serão apagadas de vez.`))
              void run(async () => { await releaseChatPreservation(companyId, from, to); return 'Preservação encerrada nesse período.'; });
          }} variant="outline">Encerrar preservação do período</Button>
        </div>
      </form>
      {note && <p className="m-0 wrap-anywhere rounded-lg bg-secondary px-4 py-3 text-sm" role="status">{note}</p>}
      {history.length > 0 && <ul className="m-0 grid list-none gap-2 p-0">{history.map(line => (
        <li className="grid gap-0.5 rounded-lg border border-border p-3 text-sm" key={line.sha256}>
          <strong>{`${dayLabel(line.from)} a ${dayLabel(line.to)} · ${line.messages} mensagens`}</strong>
          <span className="text-muted-foreground">{brasiliaExact(line.exportedAt)} por <span data-no-translate="name">{line.exportedBy}</span>. Pedido por <span data-no-translate>{line.requestedBy}</span>: <span data-no-translate>{line.reason}</span></span>
          <code className="wrap-anywhere text-xs text-muted-foreground">SHA-256 {line.sha256}</code>
        </li>))}</ul>}
    </section>
  );
}

const rules: { what: string; why: string; law: string }[] = [
  { what: 'Aviso antes de usar, dizendo quem lê e por quanto tempo', why: 'A pessoa tem de saber que o chat é moderado. O aviso informa; não é um “consentimento”, porque empregado dificilmente consente livremente com o empregador.', law: 'LGPD, art. 6º, I e VI (finalidade e transparência) e art. 10, § 2º' },
  { what: 'Moderar com base em obrigação legal, legítimo interesse e exercício de direitos', why: 'São as bases que sustentam o chat e a apuração. Qual delas vale em cada empresa quem define é a empresa, que é a controladora.', law: 'LGPD, art. 7º, II, VI e IX. Se a mensagem revela raça, religião ou saúde: art. 5º, II e art. 11, II, “a” e “d”' },
  { what: 'A empresa manda, a SIPAT Online executa', why: 'A exportação pede quem solicitou, porque a operadora trata os dados segundo as instruções da controladora. Pedido de polícia ou Justiça: fale com o jurídico antes; conteúdo de conversa privada depende de ordem judicial.', law: 'LGPD, art. 39. Marco Civil, art. 10, §§ 1º e 2º' },
  { what: 'Cada pessoa só no Geral e na sua unidade', why: 'Só vê os dados quem precisa deles.', law: 'LGPD, art. 6º, III (necessidade) e art. 46' },
  { what: 'Pedido de ajuda fica entre quem pediu, a administração da empresa e a operação, por 12 meses', why: 'Só lê quem precisa para resolver; os colegas não veem. Os 12 meses são escolha nossa: cobrem de uma SIPAT à outra. Ao virar pergunta frequente, o texto sai sem nome nem dado de ninguém.', law: 'LGPD, art. 6º, I, III e VII, e arts. 15 e 16' },
  { what: 'Apagar mensagens em 180 dias', why: 'Dado pessoal não fica guardado para sempre. O prazo de 180 dias é escolha nossa: a LGPD não fixa número de dias.', law: 'LGPD, arts. 15 e 16' },
  { what: 'Preservar a prova de um caso além dos 180 dias', why: 'Apagar a prova prejudicaria a vítima e a defesa. Vale só enquanto o caso existir: terminou, encerre a preservação. A lei não lista essa guarda com todas as letras; o apoio é o exercício regular de direitos e, quando houver, a obrigação legal.', law: 'LGPD, art. 7º, VI, art. 11, II, “d” e art. 16, I' },
  { what: 'Denúncia de racismo, assédio ou ameaça oculta a mensagem na hora', why: 'Incitação à discriminação está na lista do STF de conteúdo a tornar indisponível imediatamente. Ocultar não é condenar: a moderação decide se remove ou devolve ao grupo.', law: 'Lei 7.716/1989, arts. 2º-A e 20. STF, Temas 987 e 533, itens 3 e 5, “d”. Para conversa interpessoal privada o STF manteve outra regra (item 6); como o chat é grupo moderado, adotamos a mais cautelosa' },
  { what: 'O nome de quem denuncia não aparece para ninguém', why: 'A empresa com CIPA tem de garantir o anonimato de quem denuncia assédio e violência.', law: 'Lei 14.457/2022, art. 23, II' },
  { what: 'Quem é denunciado não fecha a própria denúncia', why: 'A apuração tem de ser isenta. Se o denunciado for o administrador, outra pessoa da moderação ou a operação decide.', law: 'LGPD, art. 6º, X (prestação de contas)' },
  { what: 'Toda ação de moderação fica na auditoria, sem o texto da mensagem', why: 'É a prova de que agimos, sem copiar dado pessoal para outro lugar.', law: 'LGPD, arts. 6º, X e 37' },
  { what: 'Exportação com período, motivo e código SHA-256', why: 'Mostra quem extraiu, quando, por quê e que o arquivo não mudou. Print de tela é prova fraca. Ajuda, mas não garante que a Justiça aceite.', law: 'CPP, arts. 158-A a 158-F (cadeia de custódia)' },
  { what: 'Em “Meu perfil”, baixar os próprios dados e trocar ou apagar a foto', why: 'A pessoa tem direito de ver e corrigir o que guardamos. Pedido de exclusão não apaga prova preservada.', law: 'LGPD, arts. 18 e 19' },
];

const steps = [
  'Não apague nada e não discuta no grupo. Confira se a mensagem está oculta; se não estiver, remova.',
  'Exporte o período do caso com “Preservar” marcado e guarde o arquivo original.',
  'Silencie o autor enquanto se apura, se houver risco de repetição.',
  'Avise a empresa (RH, jurídico e CIPA) no mesmo dia. Quem investiga e aplica punição é ela.',
  'Acolha a vítima e não revele quem denunciou. Racismo e injúria racial são crime (reclusão de 2 a 5 anos e multa no art. 2º-A): ela pode registrar ocorrência, e a apuração interna não substitui isso.',
  'Ouça o acusado antes de punir. Ocultar a mensagem é cautela; punição exige apuração.',
  'Se dados vazarem (por exemplo, o arquivo exportado foi para a pessoa errada), avise a empresa na hora: ela pode ter de comunicar a ANPD e os titulares (LGPD, art. 48).',
  'Caso encerrado: encerre a preservação do período.',
];

const missing = [
  'Encarregado (DPO) e contato público no aviso de privacidade: falta informar nome e e-mail (LGPD, art. 41).',
  'Contrato com cada empresa dizendo quem é controladora e operadora e autorizando a moderação (art. 39).',
  'Registro das operações de tratamento e, pelo risco, um relatório de impacto do chat (arts. 37, 38 e 10, § 3º).',
  'Registro de acesso com data, hora e IP por 6 meses (Marco Civil, art. 15): o sistema ainda não guarda o IP de forma organizada.',
  'Excluir ou anonimizar uma pessoa por completo ainda é manual.',
  'Regras de conduta publicadas e relatório anual de denúncias (STF, itens 8 a 10).',
  'Revisão por advogado. Esta página explica as escolhas do sistema; não é parecer jurídico.',
];

/** Why each rule of the chat is the way it is, with the law behind it, for the operation. */
export function ChatLaw() {
  const card = 'grid gap-3 rounded-xl bg-card p-5 shadow-card';
  return (
    <>
      <section aria-labelledby="law-steps" className={card}>
        <h2 className="m-0 text-lg font-semibold tracking-tight" id="law-steps">Alguém foi racista, assediou ou ameaçou. O que fazer</h2>
        <ol className="m-0 grid gap-2 pl-5 text-sm leading-relaxed">{steps.map(step => <li key={step}>{step}</li>)}</ol>
      </section>
      <section aria-labelledby="law-why" className={card}>
        <h2 className="m-0 text-lg font-semibold tracking-tight" id="law-why">Por que o chat funciona assim</h2>
        <ul className="m-0 grid list-none gap-3 p-0">{rules.map(rule => (
          <li className="grid gap-0.5 border-b border-border pb-3 text-sm leading-relaxed last:border-b-0 last:pb-0" key={rule.what}>
            <strong>{rule.what}</strong><span>{rule.why}</span><span className="text-xs font-semibold text-primary">{rule.law}</span>
          </li>))}</ul>
      </section>
      <section aria-labelledby="law-missing" className={card}>
        <h2 className="m-0 text-lg font-semibold tracking-tight" id="law-missing">O que ainda falta</h2>
        <ul className="m-0 grid gap-2 pl-5 text-sm leading-relaxed">{missing.map(item => <li key={item}>{item}</li>)}</ul>
      </section>
      <p className="m-0 text-xs text-muted-foreground">Fontes: LGPD (Lei 13.709/2018), Lei 7.716/1989, Lei 14.457/2022 e Marco Civil (Lei 12.965/2014), em planalto.gov.br; tese do STF sobre o art. 19 do Marco Civil, em noticias.stf.jus.br. Consultadas em 29/11/2026.</p>
    </>
  );
}
