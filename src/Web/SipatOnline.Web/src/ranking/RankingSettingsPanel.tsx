import { useCallback, useEffect, useState } from 'react';
import { getRankingSettings, saveRankingSettings, type RankingSettings } from '@/api';
import { Button } from '@/components/ui/button';
import { Field, Switch } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { ErrorNote } from '@/components/ui/note';
import { cn } from '@/lib/utils';
import { getErrorMessage } from '@/lib/errorMessage';
import { limits } from '@/lib/limits';

export default function SettingsPanel({ readOnly }: { readOnly: boolean }) {
  const [saved, setSaved] = useState<RankingSettings | null>(null);
  const [draft, setDraft] = useState<RankingSettings | null>(null);
  const [state, setState] = useState<{ busy: boolean; note: string; failed: boolean }>({ busy: false, note: '', failed: false });
  const [down, setDown] = useState('');
  const load = useCallback(() => getRankingSettings().then(
    loaded => { setSaved(loaded); setDraft(loaded); setDown(''); },
    failure => setDown(getErrorMessage(failure, 'Não foi possível ler o que o participante vê.'))), []);
  useEffect(() => { void load(); }, [load]);
  if (!draft || !saved) return <ErrorNote retry={load}>{down}</ErrorNote>;
  const change = (patch: Partial<RankingSettings>) => { setDraft({ ...draft, ...patch }); setState({ busy: false, note: '', failed: false }); };
  const dirty = JSON.stringify({ ...draft, prize: draft.prize?.trim() || null }) !== JSON.stringify({ ...saved, prize: saved.prize?.trim() || null });
  const save = async () => {
    setState({ busy: true, note: '', failed: false });
    try {
      const next = await saveRankingSettings({ ...draft, prize: draft.prize?.trim() || null });
      setSaved(next); setDraft(next); setState({ busy: false, note: 'Salvo. Os participantes já veem assim.', failed: false });
    } catch (failure) { setState({ busy: false, note: getErrorMessage(failure, 'Não foi possível salvar.'), failed: true }); }
  };
  return <section aria-labelledby="ranking-settings-title" className="grid gap-4 rounded-lg bg-card p-5 shadow-card">
    <div className="grid gap-1">
      <h2 className="m-0 text-base font-semibold" id="ranking-settings-title">O que o participante vê</h2>
      <p className="m-0 text-sm text-muted-foreground">O ranking aparece no cartão de boas-vindas dos treinamentos e abre numa tela própria.</p>
    </div>
    <div className="grid gap-3 lg:grid-cols-3">
      <Switch checked={draft.visible} description="Fechado, os pontos continuam sendo contados." disabled={readOnly} id="ranking-visible" label="Mostrar o ranking aos participantes" onChange={event => change({ visible: event.target.checked })} />
      <Switch checked={draft.showGroups} description="A disputa pela média de pontos por pessoa." disabled={readOnly || !draft.visible} id="ranking-groups" label="Mostrar setores e unidades" onChange={event => change({ showGroups: event.target.checked })} />
      <Switch checked={draft.firstNameOnly} description="Cada um vê o próprio nome completo." disabled={readOnly || !draft.visible} id="ranking-first-name" label="Mostrar só o primeiro nome dos colegas" onChange={event => change({ firstNameOnly: event.target.checked })} />
    </div>
    <Field hint="Opcional. Aparece na tela do ranking, até 200 letras." htmlFor="ranking-prize" label="Recado sobre o prêmio">
      <Input disabled={readOnly} id="ranking-prize" maxLength={limits.rankingPrize} onChange={event => change({ prize: event.target.value })} placeholder="Ex.: Os 3 primeiros ganham um kit na sexta-feira." value={draft.prize ?? ''} />
    </Field>
    {!readOnly && <div className="flex flex-wrap items-center gap-3">
      <Button disabled={!dirty || state.busy} onClick={() => void save()}>{state.busy ? 'Salvando...' : 'Salvar'}</Button>
      {state.note && <p className={cn('m-0 text-sm', state.failed ? 'font-medium text-destructive' : 'text-muted-foreground')} role={state.failed ? 'alert' : 'status'}>{state.note}</p>}
    </div>}
  </section>;
}
