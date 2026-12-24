import { useEffect, useRef, useState, type ChangeEvent } from 'react';
import {
  ExternalVideoLink, ExternalVideoPlayer, SipatVideoPlayer, liftServerHold, readServerHold, watchStorage,
  type Checkpoint, type PlayerEvent, type PlayerQualitySummary, type VideoSource,
} from '../src';
import { fileSampleId, fileSampleTitle, samples } from './samples';

interface LogItem { key: number; time: string; event: PlayerEvent }

const maxLog = 200;

// To try the change of way (core/delivery.ts): the file is asked first at a "storage" this network does not reach,
// and the real address of the video becomes the other way, the one "through our server".
type StorageChoice = 'open' | 'silent' | 'refused';
const blockedStorage: Record<Exclude<StorageChoice, 'open'>, string> = {
  // an address reserved for documentation: nothing ever answers, as on a network that drops the route to the storage
  silent: 'https://192.0.2.1',
  // a name that does not exist: the request fails at once, as behind a firewall that refuses the storage
  refused: 'https://storage.invalid',
};
const number = (value: string) => { const parsed = Number(value); return Number.isFinite(parsed) && parsed >= 0 ? parsed : 0; };

export default function PlaygroundApp() {
  const [sampleId, setSampleId] = useState(samples[0].id);
  const [fileUrl, setFileUrl] = useState<string | null>(null);
  const [watchInOrder, setWatchInOrder] = useState(false);
  const [fixedSpeed, setFixedSpeed] = useState(false);
  const [resumeAt, setResumeAt] = useState('0');
  const [furthest, setFurthest] = useState('0');
  const [checkpoints, setCheckpoints] = useState<Checkpoint[]>([]);
  const [newSeconds, setNewSeconds] = useState('10');
  const [newTitle, setNewTitle] = useState('Atividade');
  const [openId, setOpenId] = useState<string | null>(null);
  const [log, setLog] = useState<LogItem[]>([]);
  const [quality, setQuality] = useState<PlayerQualitySummary | null>(null);
  const [showExternal, setShowExternal] = useState(false);
  const [storage, setStorage] = useState<StorageChoice>('open');
  const [checkFirst, setCheckFirst] = useState(false);
  const [round, setRound] = useState(0);
  const counter = useRef(0);

  useEffect(() => () => { if (fileUrl) URL.revokeObjectURL(fileUrl); }, [fileUrl]);

  const src = sampleId === fileSampleId ? fileUrl : samples.find(item => item.id === sampleId)?.src ?? null;
  const title = sampleId === fileSampleId ? fileSampleTitle : samples.find(item => item.id === sampleId)?.title ?? 'Vídeo';
  const sources: VideoSource[] = !src ? [] : storage === 'open'
    ? [{ src, quality: '720p' }, { src, quality: '480p' }]
    : [
        { src: `${blockedStorage[storage]}/720p.mp4`, quality: '720p', fallback: src },
        { src: `${blockedStorage[storage]}/480p.mp4`, quality: '480p', fallback: src },
      ];
  const hold = readServerHold();

  /** What the tab knows is forgotten and the video is mounted again, with the storage checked first or not, as chosen. */
  function tryStorage(next: StorageChoice, check: boolean) {
    liftServerHold();
    setStorage(next);
    setCheckFirst(check);
    if (check && next !== 'open') watchStorage(blockedStorage[next]);
    setRound(current => current + 1);
  }

  function onEvent(event: PlayerEvent) {
    counter.current += 1;
    const item: LogItem = { key: counter.current, time: new Date().toLocaleTimeString('pt-BR'), event };
    setLog(current => [item, ...current].slice(0, maxLog));
    if (event.type === 'checkpoint') setOpenId(event.id);
    if (event.type === 'quality') setQuality(event.summary);
    if (event.type === 'save') return Promise.resolve(true);
  }

  function chooseFile(change: ChangeEvent<HTMLInputElement>) {
    const file = change.target.files?.[0];
    if (!file) return;
    setFileUrl(URL.createObjectURL(file));
    setSampleId(fileSampleId);
  }

  function addCheckpoint() {
    const id = `ponto-${Date.now()}-${checkpoints.length}`;
    setCheckpoints(current => [...current, { id, seconds: number(newSeconds), title: newTitle || 'Atividade', done: false }]);
  }

  function finishActivity() {
    setCheckpoints(current => current.map(item => item.id === openId ? { ...item, done: true } : item));
    setOpenId(null);
  }

  const activity = openId
    ? <div style={{ background: 'white', borderRadius: 8, color: 'black', padding: 16, textAlign: 'center' }}>
        <p>Atividade de exemplo</p>
        <button onClick={finishActivity} type="button">Concluir</button>
      </div>
    : null;

  return <main style={{ fontFamily: 'system-ui, sans-serif', margin: '0 auto', maxWidth: 960, padding: 16 }}>
    <h1>Player SIPAT - playground</h1>
    <p>Para provocar travamentos, use DevTools → Network → Slow 4G.</p>
    <p>O mesmo vídeo é oferecido como 720p e 480p, para experimentar o botão de qualidade (engrenagem). A escolha fica salva no navegador.</p>

    <fieldset>
      <legend>Vídeo</legend>
      <label>Vídeo de teste{' '}
        <select onChange={event => setSampleId(event.target.value)} value={sampleId}>
          {samples.map(item => <option key={item.id} value={item.id}>{item.title}</option>)}
          {fileUrl && <option value={fileSampleId}>{fileSampleTitle}</option>}
        </select>
      </label>{' '}
      <label>{fileSampleTitle}{' '}
        <input accept="video/*" onChange={chooseFile} type="file" />
      </label>
    </fieldset>

    <fieldset>
      <legend>Armazenamento</legend>
      <label>O armazenamento, desta rede{' '}
        <select onChange={event => tryStorage(event.target.value as StorageChoice, checkFirst)} value={storage}>
          <option value="open">responde (o caminho normal)</option>
          <option value="silent">não responde (a rota é descartada)</option>
          <option value="refused">é recusado na hora (firewall)</option>
        </select>
      </label>{' '}
      <label><input checked={checkFirst} onChange={event => tryStorage(storage, event.target.checked)} type="checkbox" /> Verificar antes de abrir o vídeo, como o app faz ao entrar</label>{' '}
      <button onClick={() => tryStorage(storage, checkFirst)} type="button">Começar de novo</button>{' '}
      <button onClick={() => setRound(current => current + 1)} type="button">Abrir outro vídeo nesta aba</button>
      <p><small>
        {storage === 'open'
          ? 'O vídeo vem direto do endereço dele.'
          : 'O vídeo é pedido primeiro a um armazenamento fora do alcance; o player tem que chegar ao arquivo pelo outro caminho, sozinho. Veja o evento "delivery" no registro. "Começar de novo" esquece o que a aba sabe; "Abrir outro vídeo" mostra o seguinte já começando pelo caminho que funcionou.'}
        {' '}Esta aba {hold ? `está indo pelo servidor (motivo: ${hold.reason})` : 'não tem nada guardado sobre o armazenamento'}.
      </small></p>
    </fieldset>

    <fieldset>
      <legend>Regras e posição</legend>
      <label><input checked={watchInOrder} onChange={event => setWatchInOrder(event.target.checked)} type="checkbox" /> Assistir em ordem</label>{' '}
      <label><input checked={fixedSpeed} onChange={event => setFixedSpeed(event.target.checked)} type="checkbox" /> Velocidade fixa</label>{' '}
      <label>Retomar em (s){' '}
        <input min={0} onChange={event => setResumeAt(event.target.value)} type="number" value={resumeAt} />
      </label>{' '}
      <label>Liberado até (s){' '}
        <input min={0} onChange={event => setFurthest(event.target.value)} type="number" value={furthest} />
      </label>
      <p><small>Retomar e liberado valem quando o vídeo é carregado ou a regra muda; troque o vídeo para aplicar de novo.</small></p>
    </fieldset>

    <fieldset>
      <legend>Atividades</legend>
      <label>Ponto em (s){' '}
        <input min={0} onChange={event => setNewSeconds(event.target.value)} type="number" value={newSeconds} />
      </label>{' '}
      <label>Título do ponto{' '}
        <input onChange={event => setNewTitle(event.target.value)} type="text" value={newTitle} />
      </label>{' '}
      <button onClick={addCheckpoint} type="button">Adicionar ponto de atividade</button>
      <ul aria-label="Pontos de atividade">
        {checkpoints.map(item => <li key={item.id}>{item.seconds}s - {item.title}{item.done ? ' (concluído)' : ''}</li>)}
      </ul>
    </fieldset>

    {src
      ? <SipatVideoPlayer
          activity={activity} checkpoints={checkpoints} furthest={number(furthest)} key={`${src}-${storage}-${round}`} onEvent={onEvent}
          resumeAt={number(resumeAt)} rules={{ watchInOrder, fixedSpeed }} sources={sources} title={title} />
      : <p>Escolha um vídeo.</p>}

    <fieldset>
      <legend>Vídeo externo</legend>
      <label><input checked={showExternal} onChange={event => setShowExternal(event.target.checked)} type="checkbox" /> Mostrar exemplo do YouTube (mesmo quadro, sem regras nem eventos)</label>
      {showExternal && <div style={{ aspectRatio: '16 / 9', marginTop: 8, overflow: 'hidden' }}>
        <ExternalVideoPlayer externalId="aqz-KE-bpKQ" provider="YouTube" title="Exemplo do YouTube" />
      </div>}
      {showExternal && <ExternalVideoLink externalId="aqz-KE-bpKQ" provider="YouTube" />}
    </fieldset>

    {quality && <section aria-label="Último resumo de qualidade" style={{ background: 'cornsilk', border: '1px solid goldenrod', borderRadius: 8, margin: '16px 0', padding: 12 }}>
      <strong>Último resumo de qualidade</strong>
      <pre style={{ margin: 0, whiteSpace: 'pre-wrap' }}>{JSON.stringify(quality, null, 2)}</pre>
    </section>}

    <h2>Eventos</h2>
    <ol aria-label="Registro de eventos" style={{ fontFamily: 'ui-monospace, monospace', fontSize: 13, listStyle: 'none', margin: 0, padding: 0 }}>
      {log.map(item => <li key={item.key}>
        {item.time} <strong>{item.event.type}</strong> {JSON.stringify(item.event, (key, value) => key === 'type' ? undefined : value)}
      </li>)}
    </ol>
  </main>;
}
