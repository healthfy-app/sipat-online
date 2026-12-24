# Plano B dos vídeos pelo servidor — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Quando a rede de quem assiste não alcança o R2 do Cloudflare, o player busca o mesmo vídeo pelo nosso servidor, sozinho, e o vídeo toca.

**Architecture:** Hoje a API responde ao pedido do vídeo com um redirecionamento para um link assinado em `<conta>.r2.cloudflarestorage.com`. Os mesmos endereços da API passam a aceitar `?via=server`: nesse caso a API lê o arquivo no R2 e o repassa em faixas de bytes (HTTP 206), sem gravar nada na VM. Cada fonte do player ganha um endereço reserva; o player troca para ele quando o vídeo dá erro ou não começa em 8 s, e lembra disso até a aba fechar.

**Tech Stack:** .NET 10 minimal APIs, AWSSDK.S3 (R2), xUnit; React + TypeScript, pacote `@sipat/video-player` (vitest); nginx.

**Spec:** não há documento separado. A decisão foi tomada na conversa de 28/11/2026 e está resumida aqui:

- Incidente: em 28/11/2026, numa rede cujo provedor descartava o tráfego para `172.64.66.1` / `172.64.190.1` (R2), a tela abria, a API respondia 302 em 0,2 s e o pedido do `720p.mp4` ficava pendente para sempre. Horas depois o mesmo endereço voltou a responder.
- O mesmo acontece em empresa cujo firewall libera `sipatonline.com` e não o endereço do R2.
- Regra: se a tela abriu, o vídeo tem que tocar.
- Sem cópia dos vídeos na VM: o R2 continua sendo o único lugar do arquivo. Queda do próprio R2 fica fora deste plano.
- Quem alcança o R2 continua indo direto a ele (a banda da VM só é usada no plano B).

## Global Constraints

- Branch `feat/video-plano-b` a partir de `dev`. PR → `dev` → `main`; o GitHub faz os deploys.
- Um commit por tarefa, mensagem em inglês no estilo do repositório (`feat(videos): …`).
- Nenhum CSS próprio; nenhum texto novo na tela (a troca é invisível).
- O parâmetro é exatamente `via=server`. Qualquer outro valor de `via` é ignorado (comporta-se como hoje).
- O tempo de espera é exatamente 8000 ms (`START_TIMEOUT_MS`).
- A chave do `sessionStorage` é exatamente `sipat-player-via-server`, valor `1`.
- Autorização não muda: `via=server` passa pelas mesmas checagens do endereço sem ele.
- `dotnet ef` não é usado: este plano não tem migração.

## Review Focus

1. Avançar o vídeo no plano B: `Range: bytes=N-` tem que voltar 206 com `Content-Range` certo; sem isso o vídeo toca mas não avança (Task 1 e 2).
2. Faixa além do fim do arquivo: 416 com `Content-Range: bytes */<total>`, não 500 (Task 2).
3. O plano B também falha (servidor fora, R2 fora): o player mostra o erro de sempre, uma vez, sem ficar trocando de endereço em laço (Task 4).
4. Conexão lenta, não bloqueada: aos 8 s sem começar o player vai para o servidor; tem que continuar do ponto em que a pessoa estava e sem perder o trecho já contado (Task 4).
5. Participante fecha a aba no meio: a leitura no R2 tem que ser encerrada (descartar o `GetObjectResponse`, não só o stream), senão as conexões da VM com o R2 se esgotam (Task 1).

---

### Task 1: O armazenamento lê uma faixa de bytes

**Files:**
- Modify: `src/Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/IPlatformCourseVideoStorage.cs`
- Modify: `src/Infrastructure/SipatOnline.Infrastructure/Learning/R2PlatformCourseVideoStorage.cs`
- Modify: `src/Infrastructure/SipatOnline.Infrastructure/Learning/FilePlatformCourseVideoStorage.cs`
- Test: `tests/SipatOnline.IntegrationTests/Learning/Videos/R2PlatformCourseVideoStorageTests.cs` (segue o padrão do arquivo, com MinIO) e um teste novo do armazenamento em arquivo ao lado dos existentes

**Interfaces:**
- Produces:
  ```csharp
  /// <summary>A stretch of the file. <paramref name="To"/> is inclusive. Disposing it ends the read at the storage.</summary>
  public sealed record VideoByteRange(Stream Content, long From, long To, long TotalLength) : IAsyncDisposable;

  // in IPlatformCourseVideoStorage
  /// <summary>from null = the whole file. to null = up to the end. Null result = no such file.</summary>
  /// <exception cref="ArgumentOutOfRangeException">from is at or beyond the end of the file.</exception>
  Task<VideoByteRange?> OpenRangeAsync(Guid videoId, VideoRendition rendition, long? from, long? to, CancellationToken cancellationToken);
  ```

- [ ] **Step 1: Write the failing tests**

  Para cada armazenamento, com um arquivo de 1000 bytes conhecidos (`bytes[i] = (byte)(i % 251)`):
  - `OpenRangeAsync(id, Hd720, null, null)` → `From == 0`, `To == 999`, `TotalLength == 1000`, conteúdo igual ao arquivo.
  - `OpenRangeAsync(id, Hd720, 100, 199)` → `From == 100`, `To == 199`, `TotalLength == 1000`, 100 bytes iguais a `bytes[100..200]`.
  - `OpenRangeAsync(id, Hd720, 900, null)` → `From == 900`, `To == 999`, 100 bytes.
  - `OpenRangeAsync(id, Hd720, 100, 5000)` → `To == 999` (o fim é aparado).
  - `OpenRangeAsync(id, Hd720, 1000, null)` → lança `ArgumentOutOfRangeException`.
  - vídeo que não existe → `null`.

- [ ] **Step 2: Run them, expect compile failure** — `dotnet test tests/SipatOnline.IntegrationTests --filter "FullyQualifiedName~OpenRange"`

- [ ] **Step 3: Implement**
  - R2: `GetObjectRequest` com `ByteRange` quando `from` vem. O total sai do cabeçalho `Content-Range` da resposta (`bytes a-b/total`); sem faixa, de `ContentLength`. `AmazonS3Exception` 404 → `null`; 416 (`InvalidRange`) → `ArgumentOutOfRangeException`. O `VideoByteRange` guarda o `GetObjectResponse` e o descarta no `DisposeAsync`.
  - Arquivo: `FileStream` com `Seek(from)`, envolvido para entregar só `To - From + 1` bytes.

- [ ] **Step 4: Run, expect PASS** (os testes do R2 ficam `Skipped` sem MinIO, como os demais do arquivo; os do armazenamento em arquivo têm que passar)

- [ ] **Step 5: Commit** — `feat(videos): the video storage reads a stretch of bytes`

---

### Task 2: Os endereços de vídeo aceitam `via=server`

**Files:**
- Create: `src/Api/SipatOnline.Api/Endpoints/VideoRelay.cs`
- Modify: `src/Api/SipatOnline.Api/Endpoints/LessonMediaEndpoints.cs:40-77`
- Modify: `src/Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs:526-554`
- Modify: `src/Api/SipatOnline.Api/Endpoints/TrainingEditorEndpoints.cs:244-256`
- Modify: `src/Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/PlatformCourseCatalogService.cs:999-1060` e `PlatformCourseCatalog.cs:81`
- Modify: `deploy/nginx/https.conf` e `deploy/nginx/http.conf` (bloco `location /api/`)
- Test: `tests/SipatOnline.IntegrationTests/Learning/Catalog/` (participante) e o arquivo de testes do catálogo da plataforma que já cobre `/videos/{id}/file`

**Interfaces:**
- Consumes: `OpenRangeAsync` e `VideoByteRange` (Task 1).
- Produces:
  ```csharp
  internal static class VideoRelay
  {
      /// <summary>True only for the exact value "server".</summary>
      public static bool Asked(string? via);

      /// <summary>The file through the API: 200 whole, 206 for "bytes=N-" or "bytes=N-M", 416 beyond the end, 404 when missing.</summary>
      public static Task<IResult> ServeAsync(HttpRequest request, IPlatformCourseVideoStorage storage, Guid videoId,
          VideoRendition rendition, string contentType, ILogger logger, CancellationToken cancellationToken);
  }

  // PlatformCourseCatalog.cs — replaces the old (RedirectTo, Content, ContentType)
  public sealed record PlatformVideoFile(Uri? RedirectTo, Guid VideoId, VideoRendition Rendition, string ContentType);

  // PlatformCourseCatalogService
  public Task<Result<PlatformVideoFile>> GetVideoFileAsync(Guid videoId, CancellationToken cancellationToken,
      VideoRendition rendition = VideoRendition.Hd720, bool throughServer = false);
  ```
  Os três endpoints ganham o parâmetro de consulta `string? via`.

- [ ] **Step 1: Write the failing tests** (vídeo de teste com N bytes conhecidos; os testes da API usam o armazenamento em arquivo)
  - `GET /api/learning/lessons/{id}/media?via=server` como o participante da aula → 200, `Accept-Ranges: bytes`, `Content-Length == N`, corpo igual ao arquivo.
  - mesmo endereço com `Range: bytes=10-19` → 206, `Content-Range: bytes 10-19/N`, 10 bytes.
  - `Range: bytes=10-` → 206, `Content-Range: bytes 10-{N-1}/N`.
  - `Range: bytes={N}-` → 416, `Content-Range: bytes */N`.
  - `Range: bytes=-5` e `Range: bytes=0-1,5-6` → 200 com o arquivo inteiro (formas não atendidas).
  - participante de outra empresa com `?via=server` → o mesmo 403 de hoje.
  - `?quality=1080p&via=server` num vídeo sem 1080p → 404 (como hoje sem `via`).
  - `GET /api/platform/catalog/videos/{id}/file?via=server` como operador → 200 com o arquivo; sem login → 401.
  - `?via=outro` → resposta idêntica à de hoje sem `via`.

- [ ] **Step 2: Run, expect FAIL** — `dotnet test tests/SipatOnline.IntegrationTests --filter "FullyQualifiedName~ViaServer"`

- [ ] **Step 3: Implement**
  - `VideoRelay.ServeAsync` escreve os cabeçalhos (`Accept-Ranges`, `Content-Length`, `Content-Range`, `Content-Type`, `X-Content-Type-Options: nosniff`, `Cache-Control: private, no-store`) e copia o stream para a resposta com o `cancellationToken` do pedido, descartando o `VideoByteRange` ao final (inclusive quando o cliente desconecta). Registra uma linha `Information` por pedido sem `Range` ou com `from == 0`: `Video {VideoId} {Rendition} relayed by the server`.
  - Nos três endpoints: `VideoRelay.Asked(via)` pula o redirecionamento. O caminho antigo de "sem link" (`Results.File(stream, …)`) passa a usar `VideoRelay.ServeAsync` também.
  - `GetVideoFileAsync` deixa de abrir o arquivo: devolve `RedirectTo` (nulo quando `throughServer` ou quando o armazenamento não tem link) e os dados para o endpoint servir. O erro `learning.platform_course.video_file_missing` sai do serviço; arquivo ausente vira o 404 de `ServeAsync`.
  - nginx, dentro de `location /api/` nos dois arquivos: `proxy_max_temp_file_size 0;` (o nginx não guarda o vídeo em disco enquanto o repassa).

- [ ] **Step 4: Run, expect PASS**; depois `dotnet test` inteiro e `dotnet format --verify-no-changes`

- [ ] **Step 5: Commit** — `feat(videos): the video addresses hand the file through the server on ?via=server`

---

### Task 3: A sessão do participante informa o endereço reserva

**Files:**
- Modify: `src/Modules/Learning/Application/SipatOnline.Learning.Application/LearningTrackCard.cs:45`
- Modify: `src/Infrastructure/SipatOnline.Infrastructure/Learning/CatalogVideoPlaybackProvider.cs:69-90`
- Modify: `src/Web/SipatOnline.Web/src/api.ts:714`
- Test: `tests/SipatOnline.Application.UnitTests` ou `CatalogPlaybackApiTests.cs`, onde `PlaybackSession.Sources` já é conferido

**Interfaces:**
- Produces:
  ```csharp
  public sealed record PlaybackSource(string Url, string? Quality, string? FallbackUrl = null);
  ```
  ```ts
  sources?: { url: string; quality: '1080p' | '720p' | '480p' | null; fallbackUrl?: string | null }[];
  ```

- [ ] **Step 1: Write the failing test** — com um armazenamento que devolve link (dublê de `IPlatformCourseVideoStorage` com `GetPlaybackUrlAsync` não nulo) e um vídeo com as três versões:
  - fonte `1080p` → `FallbackUrl == "/api/learning/lessons/{lessonId:D}/media?quality=1080p&via=server"`
  - fonte `720p` → `FallbackUrl == "/api/learning/lessons/{lessonId:D}/media?via=server"`
  - fonte `480p` → `FallbackUrl == "/api/learning/lessons/{lessonId:D}/media?quality=480p&via=server"`
  - com armazenamento sem link (a `Url` já é da API) → `FallbackUrl == null` nas três.

- [ ] **Step 2: Run, expect FAIL**
- [ ] **Step 3: Implement** em `CatalogVideoPlaybackProvider` e acrescente o campo em `api.ts`.
- [ ] **Step 4: Run, expect PASS**
- [ ] **Step 5: Commit** — `feat(videos): each version of a lesson's video comes with its address through the server`

---

### Task 4: O player troca para o endereço reserva

**Files:**
- Modify: `src/Web/SipatVideoPlayer/src/core/sources.ts`
- Modify: `src/Web/SipatVideoPlayer/src/core/attach.ts` (`switchTo`, `onError`, e todo `video.src = …`)
- Modify: `src/Web/SipatVideoPlayer/src/react/SipatVideoPlayer.tsx:155` (o `src` inicial)
- Test: `src/Web/SipatVideoPlayer/test/core/sources.test.ts`, `src/Web/SipatVideoPlayer/test/core/attach.test.ts`

**Interfaces:**
- Produces (em `sources.ts`, exportados também por `src/index.ts`):
  ```ts
  export interface VideoSource { src: string; quality?: SourceQuality; type?: string; /** The same file through our server. */ fallback?: string }
  export const START_TIMEOUT_MS = 8000;
  export const VIA_SERVER_KEY = 'sipat-player-via-server';
  /** True once a video of this tab needed the server. Storage that throws means false. */
  export function readViaServer(storage?: Pick<Storage, 'getItem'>): boolean;      // default: sessionStorage
  export function saveViaServer(storage?: Pick<Storage, 'setItem'>): void;          // writes '1'
  /** The address to load: the reserve one when the tab is on the server and the source has it. */
  export function addressOf(source: VideoSource, viaServer: boolean): string;
  ```

- [ ] **Step 1: Write the failing tests**

  `sources.test.ts`:
  - `addressOf({ src: 'a', fallback: 'b' }, false) === 'a'`; `(…, true) === 'b'`; `addressOf({ src: 'a' }, true) === 'a'`.
  - `readViaServer` → `false` sem a chave, `true` com `'1'`, `false` quando `getItem` lança. `saveViaServer` grava `'1'` e não lança quando `setItem` lança.

  `attach.test.ts` (timers falsos; fontes `[{ src: 'r2-720', quality: '720p', fallback: 'srv-720' }, { src: 'r2-480', quality: '480p', fallback: 'srv-480' }]`):
  - `error` no vídeo antes de qualquer `loadedmetadata` → `video.src` termina em `srv-720`, nenhum evento `{ type: 'error' }` emitido, `sessionStorage` com a chave em `'1'`.
  - `loadstart` e 8000 ms sem `loadedmetadata` → `video.src` termina em `srv-720`. Com `loadedmetadata` aos 7000 ms → continua em `r2-720`.
  - depois da troca, `error` de novo → um evento `{ type: 'error' }`, `video.src` continua `srv-720` (não volta, não repete).
  - troca no meio do vídeo (`currentTime = 42`, tocando) → depois do `loadedmetadata` da nova fonte, `currentTime === 42` e `play()` foi chamado.
  - depois da troca, mudar a qualidade para `480p` → `video.src` termina em `srv-480`.
  - fonte sem `fallback` e `error` → evento `{ type: 'error' }`, como hoje.
  - player criado com a chave já em `'1'` → o primeiro endereço já é `srv-720`.

- [ ] **Step 2: Run, expect FAIL** — em `src/Web/SipatVideoPlayer`: `npx vitest run test/core/sources.test.ts test/core/attach.test.ts`

- [ ] **Step 3: Implement**
  - Em `attach.ts`, um estado `viaServer` iniciado com `readViaServer()`. Todo carregamento usa `addressOf(fonte, viaServer)`.
  - A troca de endereço reaproveita o mecanismo de `switchTo` (guarda posição e se estava tocando, salva o trecho antes, retoma em `onMetadata`), sem emitir `qualityChange` e sem mudar `currentQuality`.
  - Gatilhos, só quando a fonte atual tem `fallback` e `viaServer` é falso: (a) `error` no vídeo; (b) temporizador de `START_TIMEOUT_MS` armado em `loadstart` e desarmado em `loadedmetadata`, `error` e ao desanexar.
  - Ao trocar: `viaServer = true`, `saveViaServer()`.
  - `SipatVideoPlayer.tsx`: `src={addressOf(initial, readViaServer())}`.

- [ ] **Step 4: Run, expect PASS**; depois `npx vitest run` no pacote inteiro
- [ ] **Step 5: Commit** — `feat(player): a video that does not start from the storage is fetched through the server`

---

### Task 5: As telas passam o endereço reserva ao player

**Files:**
- Modify: `src/Web/SipatOnline.Web/src/videoVersions.ts`
- Modify: `src/Web/SipatOnline.Web/src/learning/LearningTrackPage.tsx:587`
- Test: `src/Web/SipatOnline.Web/src/videoVersions.test.ts` (novo)

**Interfaces:**
- Consumes: `VideoSource.fallback` (Task 4), `fallbackUrl` (Task 3), `?via=server` (Task 2).

- [ ] **Step 1: Write the failing test** — `videoVersions('/api/x/file', { hasFhd1080: true, hasSd480: true })` devolve, nesta ordem:
  - `{ src: '/api/x/file?quality=1080p', quality: '1080p', fallback: '/api/x/file?quality=1080p&via=server' }`
  - `{ src: '/api/x/file', quality: '720p', fallback: '/api/x/file?via=server' }`
  - `{ src: '/api/x/file?quality=480p', quality: '480p', fallback: '/api/x/file?quality=480p&via=server' }`

  e `videoVersions('/api/x/file')` devolve `[{ src: '/api/x/file', quality: undefined, fallback: '/api/x/file?via=server' }]`.

- [ ] **Step 2: Run, expect FAIL** — em `src/Web/SipatOnline.Web`: `npx vitest run src/videoVersions.test.ts`
- [ ] **Step 3: Implement** em `videoVersions.ts`; em `LearningTrackPage.tsx` o mapa das fontes passa `fallback: source.fallbackUrl ?? undefined`. Isso cobre a biblioteca de vídeos, a prévia do editor e as prévias do montador, que já usam `videoVersions`.
- [ ] **Step 4: Run, expect PASS**; depois `npm test` e `npx tsc -b` em `src/Web/SipatOnline.Web`
- [ ] **Step 5: Commit** — `feat(videos): every screen that plays a video gives the player the address through the server`

---

### Task 6: Conferir na dev com o R2 bloqueado

- [ ] **Step 1:** PR `feat/video-plano-b` → `dev`, CI verde, merge; esperar o `Deploy dev`.
- [ ] **Step 2:** No Chrome, em `ops.dev.sipatonline.com/platform/videos`, DevTools → Network → "Block request domain" para `*.r2.cloudflarestorage.com`. Clicar em "Assistir". Esperado: em até 8 s o vídeo começa; na aba Network aparece `…/file?via=server` com 206; avançar o vídeo funciona.
- [ ] **Step 3:** O mesmo como participante em `/learning` de uma empresa de teste: o vídeo começa, avança só até onde já foi visto, e o progresso da aula sobe ao terminar.
- [ ] **Step 4:** Sem o bloqueio, numa aba nova: o vídeo vem do R2 (nenhum pedido `via=server`).
- [ ] **Step 5:** PR `dev` → `main`, CI verde, merge, conferir a versão no ar e criar a tag.

## Fora deste plano

- **Quantos simultâneos a VM aguenta no plano B.** Não foi medido. Depois do deploy, um teste de carga próprio (pasta `tests/carga`) com N participantes em `via=server`, para ter o limite antes do go-live; se for baixo, limitar a concorrência do repasse e responder 503 acima dela.
- **Queda do próprio R2.** Exigiria uma segunda cópia dos vídeos.
- **O quadro parado dos cartões da biblioteca** (`VideoFrame`, só para vídeo sem capa) continua indo direto ao R2.
