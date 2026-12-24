import { useState, type FormEvent } from 'react';
import { changeDirectSale, registerDirectSale, type FinanceReport } from '@/api';
import { whole } from '@/lib/format';
import { limits } from '@/lib/limits';
import { useSending } from '@/lib/useSending';
import { money, moneyField, parseMoney, perPerson, sitePriceOf } from './format';
import type { SaleTarget } from './SaleDialog';

const firstDay = '2020-01-01';
const yearsAhead = 5;
/** A sale whose company is gone keeps no company to send; the server does not move a sale between companies anyway. */
const noCompany = '00000000-0000-0000-0000-000000000000';

/** What is wrong with what was written, field by field; empty when the field is fine. */
function problemsOf({ missingCompany, value, people, day, lastDay }: {
  missingCompany: boolean; value: number | null; people: number | null; day: string; lastDay: string;
}) {
  return {
    company: missingCompany ? 'Escolha a empresa.' : '',
    value: value === null || value > limits.saleValue ? 'Escreva o valor em reais, como 2.400,00.' : '',
    people: people === null || people < 1 || people > limits.salePeople ? `Escreva quantas pessoas, de 1 a ${whole(limits.salePeople)}.` : '',
    day: !/^\d{4}-\d{2}-\d{2}$/.test(day) || day < firstDay || day > lastDay ? 'Escolha uma data de 2020 em diante, até cinco anos à frente.' : '',
  };
}

/** What the typed fields mean: the company, the numbers, what is wrong and how the value compares with the site. */
function readSale(report: FinanceReport, { sale, company: chosenBefore }: SaleTarget, choices: FinanceReport['companies'], { companyId, valueText, peopleText, day }: {
  companyId: string; valueText: string; peopleText: string; day: string;
}) {
  const company = chosenBefore ?? choices.find(item => item.id === companyId) ?? null;
  const value = parseMoney(valueText);
  const people = /^\d+$/.test(peopleText.trim()) ? Number(peopleText) : null;
  const lastDay = `${Number(report.today.slice(0, 4)) + yearsAhead}${report.today.slice(4)}`;
  const ahead = day > report.today;
  const wrong = problemsOf({ missingCompany: !sale && !company, value, people, day, lastDay });
  const each = value !== null && people ? perPerson(value, people) : null;
  const table = people ? sitePriceOf(report.prices, company?.plan ?? null, people) : null;
  const beyond = Boolean(company?.plan && people && people > (report.prices.at(-1)?.top ?? 0));
  return { company, value, people, lastDay, ahead, wrong, each, table, beyond };
}

/** The sale being written: what was typed, what it means and sending it. */
export function useSaleForm(report: FinanceReport, target: SaleTarget, onSaved: (message: string) => void) {
  const { sale } = target;
  const choices = report.companies.filter(company => company.id).sort((a, b) => Number(b.isActive) - Number(a.isActive) || a.name.localeCompare(b.name, 'pt-BR'));
  const [companyId, setCompanyId] = useState(target.company?.id ?? '');
  const [valueText, setValueText] = useState(sale ? moneyField(sale.value) : '');
  const [peopleText, setPeopleText] = useState(sale ? String(sale.people) : '');
  const [day, setDay] = useState(sale?.day ?? report.today);
  const [received, setReceived] = useState(sale?.received ?? true);
  const [note, setNote] = useState(sale?.note ?? '');
  const { busy, error, send } = useSending();
  const [checked, setChecked] = useState(false);

  const { company, value, people, lastDay, ahead, wrong, each, table, beyond } = readSale(report, target, choices, { companyId, valueText, peopleText, day });

  async function save(event: FormEvent) {
    event.preventDefault();
    setChecked(true);
    if (wrong.company || wrong.value || wrong.people || wrong.day || value === null || people === null) return;
    const data = { companyId: company?.id ?? noCompany, value, people, day, received: received && !ahead, note: note.trim() || null };
    await send(async () => {
      if (sale) await changeDirectSale(sale.id, data); else await registerDirectSale(data);
      onSaved(sale ? 'Venda alterada.' : `Venda de ${money(value)} registrada para a ${company?.name ?? 'empresa'}.`);
    });
  }

  return {
    choices, companyId, setCompanyId, valueText, setValueText, peopleText, setPeopleText, day, setDay, received, setReceived, note, setNote,
    busy, error, checked, company, value, each, table, beyond, firstDay, lastDay, ahead, wrong, save,
  };
}
