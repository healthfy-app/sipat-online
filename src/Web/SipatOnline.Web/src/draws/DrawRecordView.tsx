import { ArrowLeft, Printer, ShieldAlert, ShieldCheck } from 'lucide-react';
import { useCallback } from 'react';
import { getDrawRecord, type DrawPickKind, type DrawRecord, type DrawRound } from '@/api';
import { Button } from '@/components/ui/button';
import { Page, PageHeader } from '@/components/ui/page';
import { ErrorNote } from '@/components/ui/note';
import { useLoaded } from '@/lib/useLoaded';
import LoadingState from '@/components/LoadingState';
import { personStep } from '@/collaborators/person/personStep';
import { DrillNumber, DrillText } from '@/drill/DrillNumber';
import type { Drill } from '@/drill/useDrill';
import { cn } from '@/lib/utils';
import PrizePhoto from './PrizePhoto';
import { urnStep } from './urn/urnSteps';
import { chancesLabel, prizeLabel, ruleLabel } from './drawWords';
import { plural, whole, brasiliaExact } from '@/lib/format';
import { getErrorMessage } from '@/lib/errorMessage';

const what: Record<DrawPickKind, string> = { Winner: 'Sorteado', Absent: 'Ausente', Skipped: 'Rodada pulada' };

const sayUnread = (failure: unknown) => getErrorMessage(failure, 'Não foi possível abrir a ata.');

function Fact({ label, children }: { label: string; children: React.ReactNode }) {
  return <div className="grid gap-0.5">
    <span className="text-xs font-semibold tracking-wide text-muted-foreground uppercase">{label}</span>
    <span className="text-sm">{children}</span>
  </div>;
}

function Winner({ round: { winner, skipped }, onPerson }: { round: DrawRound; onPerson: (personId: string) => void }) {
  if (!winner) return <span className="text-sm text-muted-foreground">{skipped ? 'Sem ganhador: ninguém mais na urna' : 'Ainda não sorteado'}</span>;
  return <span className="text-sm">
    <strong><DrillText className="text-foreground" onOpen={() => onPerson(winner.personId)} says="Ver andamento"><span data-no-translate>{winner.name}</span></DrillText></strong>
    {winner.sectorName && <span className="text-muted-foreground"> · <span data-no-translate>{winner.sectorName}</span></span>}
  </span>;
}

/**
 * The record of a draw, to keep and to print: the rules, who started it and when, the urn's code, every step in the
 * order it happened (with the ticket each winner was drawn by), and the whole urn as it was fixed, so anyone can check it.
 */
export default function DrawRecordView({ id, drill, onBack }: { id: string; drill: Drill; onBack: () => void }) {
  const read = useCallback(() => getDrawRecord(id), [id]);
  const { answer: record, down, load } = useLoaded<DrawRecord>(read, sayUnread);
  const back = <Button onClick={onBack} size="sm" variant="ghost"><ArrowLeft aria-hidden="true" />Voltar ao sorteio</Button>;
  if (!record && down) return <Page><div className="justify-self-start">{back}</div><ErrorNote retry={load}>{down}</ErrorNote></Page>;
  if (!record) return <LoadingState>Abrindo a ata...</LoadingState>;

  const { draw } = record;
  const byUnit = draw.mode === 'Unit';
  const photoOf = (prize: number) => draw.prizeList.find(item => item.prize === prize)?.photo ?? null;
  const status = draw.status === 'Published' ? 'Publicado' : draw.status === 'Cancelled' ? 'Cancelado' : 'Em andamento';
  return <Page>
    <div className="flex flex-wrap items-center justify-between gap-2 print:hidden">
      {back}
      <Button onClick={() => window.print()} size="sm" variant="outline"><Printer aria-hidden="true" />Imprimir ou salvar em PDF</Button>
    </div>
    <PageHeader description={`${byUnit ? 'Por unidade' : 'Empresa inteira'} · ${ruleLabel(draw.rule)} · ${chancesLabel(draw.chances)}`} eyebrow="Ata do sorteio" title={<span data-no-translate>{draw.trainingTitle}</span>} />

    <section className="grid gap-4 rounded-lg bg-card p-5 shadow-card sm:grid-cols-2 lg:grid-cols-4">
      <Fact label="Começou">{brasiliaExact(draw.createdAt)}<br /><span className="text-muted-foreground">por <span data-no-translate="name">{record.createdBy}</span></span></Fact>
      <Fact label="Situação">{status}{draw.publishedAt && <><br /><span className="text-muted-foreground">publicado em {brasiliaExact(draw.publishedAt)}</span></>}</Fact>
      <Fact label="Urna"><DrillNumber className="print:text-foreground" onOpen={() => drill.open(urnStep(id))} value={draw.people}>{plural(draw.people, 'pessoa', 'pessoas')}</DrillNumber> · {plural(draw.chancesTotal, 'bilhete', 'bilhetes')}{byUnit && <><br /><span className="text-muted-foreground" data-no-translate>{draw.unitNames.join(', ')}</span></>}</Fact>
      <Fact label="Código da urna">
        <span className="inline-flex items-center gap-1.5">
          {draw.urnIntact ? <ShieldCheck aria-hidden="true" className="size-4 text-success" /> : <ShieldAlert aria-hidden="true" className="size-4 text-destructive" />}
          <strong className="font-mono tracking-wide">{draw.urnCode || '—'}</strong>
        </span>
        <br /><span className={draw.urnIntact ? 'text-muted-foreground' : 'font-medium text-destructive'}>{draw.urnIntact ? 'Confere com a urna abaixo.' : 'Não confere com a urna abaixo.'}</span>
      </Fact>
    </section>

    <section className="grid gap-3">
      <h2 className="m-0 text-base font-semibold">Ganhadores</h2>
      <ol className="m-0 grid list-none gap-2 p-0">
        {draw.rounds.map(round => <li className="flex flex-wrap items-center gap-x-3 gap-y-1 rounded-lg bg-card px-4 py-3 shadow-card" key={round.index}>
          {photoOf(round.prize) && <PrizePhoto alt={round.prizeName ?? `${round.prize}º prêmio`} className="size-12 rounded-lg" url={photoOf(round.prize)} />}
          <strong className="min-w-0 flex-1 text-sm">{prizeLabel(round.prize, round.prizeName)}{byUnit && <span className="font-normal text-muted-foreground"> · <span data-no-translate>{round.unitName}</span></span>}</strong>
          <Winner onPerson={personId => drill.open(personStep(personId))} round={round} />
        </li>)}
      </ol>
    </section>

    <section className="grid gap-3">
      <h2 className="m-0 text-base font-semibold">O que aconteceu, em ordem</h2>
      {record.events.length === 0 ? <p className="m-0 text-sm text-muted-foreground">Nada foi sorteado ainda.</p>
        : <div className="overflow-x-auto rounded-lg bg-card shadow-card">
          <table className="w-full border-collapse text-sm">
            <thead><tr className="border-b border-border text-left text-xs text-muted-foreground uppercase">
              <th className="px-3 py-2 font-semibold">Nº</th><th className="px-3 py-2 font-semibold">Hora</th><th className="px-3 py-2 font-semibold">Prêmio</th>
              <th className="px-3 py-2 font-semibold">O quê</th><th className="px-3 py-2 font-semibold">Pessoa</th><th className="px-3 py-2 font-semibold">Bilhete</th><th className="px-3 py-2 font-semibold">Feito por</th>
            </tr></thead>
            <tbody>{record.events.map(event => <tr className="border-b border-border last:border-0" key={event.order}>
              <td className="px-3 py-2 tabular-nums">{event.order}</td>
              <td className="px-3 py-2 whitespace-nowrap tabular-nums">{brasiliaExact(event.at)}</td>
              <td className="px-3 py-2">{prizeLabel(event.prize, event.prizeName)}{byUnit && event.unitName && <span className="text-muted-foreground"> · <span data-no-translate>{event.unitName}</span></span>}</td>
              <td className={cn('px-3 py-2', event.kind === 'Absent' && 'text-muted-foreground')}>{what[event.kind]}</td>
              <td className="px-3 py-2" data-no-translate="name">{event.personName ?? '—'}</td>
              <td className="px-3 py-2 whitespace-nowrap tabular-nums">{event.ticket && event.tickets ? `${whole(event.ticket)} de ${whole(event.tickets)}` : '—'}</td>
              <td className="px-3 py-2" data-no-translate="name">{event.by}</td>
            </tr>)}</tbody>
          </table>
        </div>}
    </section>

    <section className="grid gap-3">
      <div className="grid gap-1">
        <h2 className="m-0 text-base font-semibold">A urna, como ficou guardada no começo</h2>
        <p className="m-0 max-w-3xl text-sm text-muted-foreground">
          Como conferir: em cada rodada contam-se, na ordem desta lista, as pessoas que ainda estão na urna ({byUnit ? 'da unidade da rodada, ' : ''}sem quem já foi
          sorteado, ganhador ou ausente). Cada pessoa ocupa tantos bilhetes quanto as suas chances, um depois do outro. O bilhete sorteado, mostrado acima, cai no
          ganhador. O código da urna é calculado destas pessoas e chances: se alguém fosse posto ou tirado depois do começo, o código mudaria.
        </p>
      </div>
      <div className="overflow-x-auto rounded-lg bg-card shadow-card">
        <table className="w-full border-collapse text-sm">
          <thead><tr className="border-b border-border text-left text-xs text-muted-foreground uppercase">
            <th className="px-3 py-2 font-semibold">#</th><th className="px-3 py-2 font-semibold">Nome</th><th className="px-3 py-2 font-semibold">Unidade</th>
            <th className="px-3 py-2 font-semibold">Setor</th><th className="px-3 py-2 text-right font-semibold">Dias</th><th className="px-3 py-2 text-right font-semibold">Chances</th>
          </tr></thead>
          <tbody>{record.urn.map((entry, index) => <tr className="border-b border-border last:border-0" key={index}>
            <td className="px-3 py-1.5 text-muted-foreground tabular-nums">{index + 1}</td>
            <td className="px-3 py-1.5" data-no-translate="name">{entry.name}</td>
            <td className="px-3 py-1.5 text-muted-foreground" data-no-translate={entry.unitName ? true : undefined}>{entry.unitName ?? 'Sem unidade'}</td>
            <td className="px-3 py-1.5 text-muted-foreground" data-no-translate>{entry.sectorName ?? '—'}</td>
            <td className="px-3 py-1.5 text-right tabular-nums">{entry.daysDone}</td>
            <td className="px-3 py-1.5 text-right tabular-nums">{entry.chances}</td>
          </tr>)}</tbody>
        </table>
      </div>
    </section>
  </Page>;
}
