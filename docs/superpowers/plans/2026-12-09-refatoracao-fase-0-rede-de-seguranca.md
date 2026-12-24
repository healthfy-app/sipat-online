# Fase 0 — Rede de segurança: plano de implementação

> **Para agentes:** use superpowers:subagent-driven-development (recomendado) ou superpowers:executing-plans para executar tarefa por tarefa. Os passos usam caixas (`- [ ]`).

**Objetivo:** pôr no CI seis testes de proteção sem mudar nenhum arquivo em `src/`:
- contrato das rotas;
- rota com banco;
- linhas e tipos por arquivo;
- inventário de empresa;
- sonda entre empresas;
- tamanho de interface e de construtor.

**Arquitetura:** há dois tipos de teste.
- **Contratos**, em `SipatOnline.IntegrationTests`. O arquivo de base é a verdade. Qualquer diferença falha e grava `<nome>.received.txt` ao lado, para conferir e aceitar.
- **Travas**, em `SipatOnline.ArchitectureTests`. O arquivo `Baselines/scoreboard.txt` guarda linhas `regra<TAB>chave<TAB>valor`.
  - O teste falha quando um valor sobe ou quando aparece uma chave nova acima do limite.
  - Quando um valor desce, o teste só avisa e grava `scoreboard.<regra>.received.txt`.

**Tecnologia:** xUnit 2, `WebApplicationFactory`, Testcontainers (`postgres:16-alpine`), modelo do EF Core 10 e ApiExplorer do ASP.NET Core. Nenhum pacote novo.

**Roteiro:** [`docs/superpowers/specs/2026-12-09-refatoracao-solid-design.md`](../specs/2026-12-09-refatoracao-solid-design.md), seções 8 e 9 (Fase 0).

## Restrições globais

- **Nada em `src/` muda.** Só mudam `tests/`, `.gitignore` e `.claude/CLAUDE.md`.
- **Nenhum pacote novo**, nem NuGet nem npm.
- **Branch:** `refactor/fase-0-rede-de-seguranca`, criada da `origin/dev` atualizada, num worktree próprio. PR para `dev`.
- **Commits:** um por tarefa. A mensagem segue o estilo do repositório (em inglês, uma frase que diz o efeito) e termina com `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
- **Limites exatos:**
  - arquivo novo: até **300** linhas;
  - arquivo C#: **1** tipo de topo;
  - interface: até **8** métodos;
  - construtor: até **6** parâmetros.
- **Arquivos de base:**
  - `tests/SipatOnline.IntegrationTests/Baselines/route-contract.txt`;
  - `tests/SipatOnline.IntegrationTests/Baselines/tenant-inventory.txt`;
  - `tests/SipatOnline.ArchitectureTests/Baselines/scoreboard.txt`.

  `*.received.txt` vai para o `.gitignore`.
- **Mensagens de falha** em português, dizendo o que fazer. Quem lê pode ser outra sessão, no log do CI.
- **Testes locais:**
  - só a classe da tarefa, com `dotnet test <projeto> --filter "FullyQualifiedName~<Classe>"`;
  - a suíte inteira roda só no CI;
  - `[DockerFact]` sem Docker conta como "não verificado", e quem decide é o CI.
- **Antes de cada commit:** `dotnet format whitespace SipatOnline.slnx --verify-no-changes --no-restore`.
- **Se a sonda (Tarefa 5) achar vazamento:**
  - parar;
  - registrar o incidente com `.claude/templates/incident.md`;
  - avisar o operador.

  A correção vai num PR `fix/` próprio, mergeado antes deste.

## Foco da revisão

1. **CRLF e LF.** A base é gerada no Windows (CRLF, `\`) e conferida no Linux do CI (LF, `/`); a contagem tem de dar igual nos dois.
   → Tarefa 2, teste `Counts_lines_alike_with_crlf_and_lf`.
2. **Pastas geradas.** `bin`, `obj`, `node_modules` e `dist` existem na máquina e não no CI; a varredura tem de ignorá-las nos dois.
   → Tarefa 2, teste `Skips_generated_folders`.
3. **Ordem instável.** Metadados ou dicionários em ordem variável deixariam o contrato instável.
   → Tarefa 1: gera duas vezes, compara as duas e confere que as linhas saem em ordem ordinal.
4. **Sonda sobre quase nada.** Um filtro de rota errado faria a sonda passar sem provar nada.
   → Tarefa 5: piso de 50 rotas GET sondadas e um controle positivo (a B vê o próprio marcador).
5. **Coluna sombra.** Uma coluna de empresa sem propriedade C# sumiria do inventário.
   → Tarefa 4: o inventário lê `FindProperty` do modelo, que inclui as sombras, e fixa dois casos conhecidos.

## Arquivos

| Arquivo | Tarefa | Responsabilidade |
| --- | --- | --- |
| `tests/SipatOnline.IntegrationTests/Baselines/Snapshot.cs` | 1 | compara linhas com o arquivo de base e grava o `.received.txt` |
| `tests/SipatOnline.IntegrationTests/Platform/RouteContract.cs` | 1 | uma linha de texto por rota |
| `tests/SipatOnline.IntegrationTests/Platform/RouteContractTests.cs` | 1 | teste do contrato |
| `tests/SipatOnline.IntegrationTests/Baselines/route-contract.txt` | 1 | base aceita |
| `.gitignore` | 1 | `*.received.txt` |
| `tests/SipatOnline.ArchitectureTests/Scoreboard/RepositoryFiles.cs` | 2 | raiz do repositório, varredura de `src/`, leitura normalizada |
| `tests/SipatOnline.ArchitectureTests/Scoreboard/ScoreboardFile.cs` | 2 | lê o `scoreboard.txt`, compara, avisa e falha |
| `tests/SipatOnline.ArchitectureTests/Scoreboard/ScoreboardTests.cs` | 2 | peças do placar (itens 1 e 2 do Foco da revisão) |
| `tests/SipatOnline.ArchitectureTests/EndpointDatabaseTests.cs` | 2 | reescrito: trava `endpoint-database` |
| `tests/SipatOnline.ArchitectureTests/Baselines/scoreboard.txt` | 2, 3, 6 | base das travas |
| `tests/SipatOnline.ArchitectureTests/Scoreboard/CodeHygieneRules.cs` | 3 | regras de texto |
| `tests/SipatOnline.ArchitectureTests/CodeHygieneTests.cs` | 3 | travas `file-lines` e `file-types`, mais os números do resto |
| `.claude/CLAUDE.md` | 3 | um item sobre o placar |
| `tests/SipatOnline.IntegrationTests/Platform/TenantInventory.cs` | 4 | uma linha por entidade |
| `tests/SipatOnline.IntegrationTests/Platform/TenantInventoryTests.cs` | 4 | teste do inventário |
| `tests/SipatOnline.IntegrationTests/Baselines/tenant-inventory.txt` | 4 | base aceita |
| `tests/SipatOnline.IntegrationTests/Support/TrainingAudienceScenario.cs` | 5 | `OtherCompanyAsync`, `SendAs`, `TenantId` |
| `tests/SipatOnline.IntegrationTests/Platform/CrossCompanyProbe.cs` | 5 | rotas GET e troca dos parâmetros pelos ids da B |
| `tests/SipatOnline.IntegrationTests/Platform/CrossCompanyProbeTests.cs` | 5 | a sonda |
| `tests/SipatOnline.ArchitectureTests/Scoreboard/TypeShape.cs` | 6 | métodos por interface e dependências por construtor |
| `tests/SipatOnline.ArchitectureTests/TypeShapeTests.cs` | 6 | travas `interface-methods` e `constructor-dependencies` |

O namespace segue a pasta: `SipatOnline.IntegrationTests.Baselines` e `SipatOnline.ArchitectureTests.Scoreboard`. Os `.txt` são lidos direto da árvore do repositório, sem copiar para a pasta de saída.

---

### Task 1: Contrato das rotas

**Arquivos:**
- Criar, em `tests/SipatOnline.IntegrationTests/`: `Baselines/Snapshot.cs`, `RouteContract.cs`, `RouteContractTests.cs` e `Baselines/route-contract.txt`.
- Alterar: `.gitignore`.

**Interfaces:**
- Usa: `TrainingAudienceScenario.StartAsync()` e `scenario.Factory.Services`.
- Entrega:
  - `internal static class Snapshot { public static string RepositoryRoot { get; } public static void Match(string baselinePath, IReadOnlyList<string> lines); }`. O `baselinePath` é relativo à raiz, a pasta que tem o `SipatOnline.slnx`.
  - `internal static class RouteContract { public static IReadOnlyList<string> Lines(IServiceProvider services); }`

**Formato de cada linha** (decidido aqui; o teste trava este formato):

```
{MÉTODO} {rota} | auth={…} | rate={…} | csrf={…} | in={…}
```

- **`MÉTODO`:** cada um de `IHttpMethodMetadata.HttpMethods`, uma linha por método; `ANY` se não houver nenhum.
- **`rota`:** `"/" + RoutePattern.RawText.TrimStart('/')`, com as restrições (`{id:guid}`).
- **`auth`:**
  - `anonymous` se houver `IAllowAnonymous`;
  - senão, junta estes itens, sem repetir, em ordem ordinal e separados por `,`:
    - de cada `IAuthorizeData`: `policy:<Policy>`, `roles:<Roles>`, `schemes:<AuthenticationSchemes>`, ou `user` se os três forem vazios;
    - de cada `AuthorizationPolicy` nos metadados: o nome do tipo de cada requisito; para `RolesAuthorizationRequirement`, `roles:<papéis separados por +>`;
  - `open` se não houver nada disso.
- **`rate`:** `EnableRateLimitingAttribute.PolicyName`; `off` se houver `DisableRateLimitingAttribute`; `-` se não houver nenhum dos dois.
- **`csrf`:** `IAntiforgeryMetadata.RequiresValidation` vira `yes` ou `no`; `-` se não houver.
- **`in`:** os parâmetros que o ApiExplorer descreve para o mesmo método e a mesma rota.
  - De onde vêm: `IApiDescriptionGroupCollectionProvider`, que o `AddOpenApi()` do `Program.cs` registra.
  - Como casar a rota: `ApiDescription.HttpMethod` igual ao método e `ApiDescription.RelativePath` igual a `RawText` sem a barra inicial.
  - Cada parâmetro sai como `nome:origem:forma`, separados por `,`, na ordem do ApiExplorer.
  - `origem` = `BindingSource.Id`.
  - `forma` = nome do tipo, sem namespace (`Nullable<T>` vira `T?`). Para `Body` e `Form`, vira `{prop:Tipo,…}`, com as propriedades públicas de instância em camelCase, em ordem ordinal e com um nível só.
  - Sem descrição no ApiExplorer (rota feita com `RequestDelegate`): `?`.

- [ ] **Passo 1: Escrever o teste**

```csharp
public sealed class RouteContractTests
{
    [DockerFact]
    public async Task Every_route_keeps_its_method_path_access_and_inputs()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();

        var lines = RouteContract.Lines(scenario.Factory.Services);

        Assert.Equal(lines, RouteContract.Lines(scenario.Factory.Services));
        Assert.Equal(lines.Order(StringComparer.Ordinal), lines);
        Assert.True(lines.Count >= 300, $"Só {lines.Count} rotas: a leitura dos endpoints está errada.");
        Assert.Contains(lines, line => line.Contains("rate=identity-auth", StringComparison.Ordinal));
        Snapshot.Match("tests/SipatOnline.IntegrationTests/Baselines/route-contract.txt", lines);
    }
}
```

- [ ] **Passo 2: Rodar e ver falhar**

Rodar: `dotnet test tests/SipatOnline.IntegrationTests --filter "FullyQualifiedName~RouteContractTests"`

Esperado: não compila, porque `RouteContract` e `Snapshot` não existem.

- [ ] **Passo 3: Implementar `Snapshot`**
  - **Raiz:** subir a partir de `AppContext.BaseDirectory` até achar `SipatOnline.slnx`.
  - **`Match`, leitura:** ler a base, trocando CRLF por LF; arquivo ausente conta como vazio.
  - **`Match`, se for igual:** apagar um `.received.txt` velho, se houver, e passar.
  - **`Match`, se for diferente:**
    - gravar `<base sem .txt>.received.txt` com `\n`;
    - falhar mostrando até 30 linhas `+ …` / `- …`;
    - incluir a frase: "Confira o .received.txt; se a mudança for de propósito, copie-o sobre o .txt no mesmo PR e explique no PR."

- [ ] **Passo 4: Implementar `RouteContract.Lines`** no formato acima, a partir de `EndpointDataSource` (só `RouteEndpoint`).

- [ ] **Passo 5: Rodar e conferir o primeiro contrato**

Esperado: FALHA por "base vazia", com `route-contract.received.txt` gravado. Conferir à mão:
- há pelo menos 300 linhas;
- as rotas que o `OpenDoorsTests` lista como abertas aparecem com `auth=anonymous` ou `auth=open`;
- cinco rotas de `SipatEventEndpoints` (grupo `/api/admin/sipats`) batem com os `Map…` do arquivo: método, caminho e parâmetros;
- se a maioria das linhas sair com `in=?`, o casamento pelo `RelativePath` está errado. Nesse caso, casar pelo `MethodInfo` do endpoint (`endpoint.Metadata.GetMetadata<MethodInfo>()`), que é o mesmo objeto presente em `ApiDescription.ActionDescriptor.EndpointMetadata`, mais o método HTTP.

- [ ] **Passo 6: Aceitar a base**

Renomear `route-contract.received.txt` para `route-contract.txt` e rodar de novo.

Esperado: PASSA.

- [ ] **Passo 7: Ignorar os `.received.txt` e commitar**

Acrescentar `*.received.txt` ao `.gitignore`, formatar e commitar:

```bash
git add .gitignore tests/SipatOnline.IntegrationTests/Baselines tests/SipatOnline.IntegrationTests/Platform/RouteContract.cs tests/SipatOnline.IntegrationTests/Platform/RouteContractTests.cs
git commit -m "test(routes): every route keeps its method, path, access rules and inputs" -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

---

### Task 2: Trava de rota com banco, e as peças do placar

**Arquivos:**
- Criar, em `tests/SipatOnline.ArchitectureTests/`: `Scoreboard/RepositoryFiles.cs`, `Scoreboard/ScoreboardFile.cs`, `Scoreboard/ScoreboardTests.cs` e `Baselines/scoreboard.txt`.
- Reescrever: `EndpointDatabaseTests.cs`.

**Interfaces:**
- Entrega:

```csharp
internal static class RepositoryFiles
{
    public static string Root { get; }                                      // pasta com SipatOnline.slnx
    public static IReadOnlyList<string> Source(params string[] extensions);  // arquivos sob src/: caminho relativo com '/', ordem ordinal, sem pastas geradas
    public static bool IsGenerated(string relativePath);                     // algum trecho do caminho é bin, obj, node_modules, dist, TestResults ou .git
    public static string Read(string relativePath);                          // texto com CRLF trocado por LF
    public static int CountLines(string text);                               // quantos '\n' (depois de trocar CRLF) + 1 se a última linha não termina em '\n'; "" = 0
}

internal sealed class ScoreboardFile
{
    public const string BaselinePath = "tests/SipatOnline.ArchitectureTests/Baselines/scoreboard.txt";
    public static ScoreboardFile Load();
    public static ScoreboardFile Parse(string text);
    public (IReadOnlyList<string> Worse, IReadOnlyList<string> Better) Compare(string rule, IReadOnlyDictionary<string, int> current, int limit);
    public static void WriteReceived(string rule, IReadOnlyDictionary<string, int> current);   // grava Baselines/scoreboard.<rule>.received.txt
    public void Enforce(string rule, IReadOnlyDictionary<string, int> current, int limit, ITestOutputHelper output);
}
```

- **Formato do `scoreboard.txt`:** uma entrada por linha, `regra<TAB>chave<TAB>valor`, em ordem ordinal por regra e chave. Linha que começa com `#` é comentário.
- **`Compare`:** `limit` é o maior valor aceito para uma chave nova. Os itens saem em ordem ordinal de chave:
  - chave nova acima do limite: piorou, `"{rule}: {chave} é novo, com {valor} (o limite é {limit})"`;
  - chave da base com valor maior: piorou, `"{rule}: {chave} subiu de {base} para {valor}"`;
  - valor menor: melhorou, `"{rule}: {chave} desceu de {base} para {valor}; baixe a linha"`;
  - chave da base que sumiu: melhorou, `"{rule}: {chave} saiu da lista; apague a linha"`.
- **`Enforce`:**
  - chama `Compare` e `WriteReceived`;
  - escreve o que melhorou no `output`;
  - se algo piorou, falha com os itens e a frase: "Separe o código. Se precisar mesmo crescer, ajuste a linha em tests/SipatOnline.ArchitectureTests/Baselines/scoreboard.txt no mesmo PR e diga por quê no PR. As linhas atuais estão em scoreboard.{rule}.received.txt."
  - Cada regra grava o próprio `.received.txt`, porque o xUnit roda as classes em paralelo.

- [ ] **Passo 1: Escrever os testes das peças**

```csharp
public sealed class ScoreboardTests
{
    [Fact]
    public void Counts_lines_alike_with_crlf_and_lf()
    {
        Assert.Equal(2, RepositoryFiles.CountLines("a\r\nb\r\n"));
        Assert.Equal(2, RepositoryFiles.CountLines("a\nb\n"));
        Assert.Equal(2, RepositoryFiles.CountLines("a\nb"));
        Assert.Equal(0, RepositoryFiles.CountLines(""));
    }

    [Theory]
    [InlineData("src/Web/SipatOnline.Web/node_modules/react/index.ts", true)]
    [InlineData("src/Api/SipatOnline.Api/bin/Release/net10.0/Program.cs", true)]
    [InlineData("src/Infrastructure/SipatOnline.Infrastructure/obj/Debug/Generated.cs", true)]
    [InlineData("src/Web/SipatOnline.Web/dist/assets/index.ts", true)]
    [InlineData("src/Api/SipatOnline.Api/Program.cs", false)]
    public void Skips_generated_folders(string path, bool generated) =>
        Assert.Equal(generated, RepositoryFiles.IsGenerated(path));

    [Fact]
    public void Source_paths_are_relative_with_forward_slashes()
    {
        var paths = RepositoryFiles.Source(".cs");

        Assert.Contains("src/Api/SipatOnline.Api/Program.cs", paths);
        Assert.All(paths, path => Assert.DoesNotContain('\\', path));
    }

    [Fact]
    public void Compare_tells_new_worse_better_and_gone()
    {
        var board = ScoreboardFile.Parse("rule\ta.cs\t10\nrule\tb.cs\t10\nrule\tc.cs\t10\n");

        var (worse, better) = board.Compare("rule", new Dictionary<string, int> { ["a.cs"] = 11, ["b.cs"] = 9, ["d.cs"] = 5 }, limit: 3);

        Assert.Equal(new[] { "rule: a.cs subiu de 10 para 11", "rule: d.cs é novo, com 5 (o limite é 3)" }, worse);
        Assert.Equal(new[] { "rule: b.cs desceu de 10 para 9; baixe a linha", "rule: c.cs saiu da lista; apague a linha" }, better);
    }
}
```

- [ ] **Passo 2: Rodar e ver falhar**

Rodar: `dotnet test tests/SipatOnline.ArchitectureTests --filter "FullyQualifiedName~ScoreboardTests"`

Esperado: não compila.

- [ ] **Passo 3: Implementar `RepositoryFiles` e `ScoreboardFile`** conforme as Interfaces.

- [ ] **Passo 4: Rodar de novo**

Esperado: PASSA.

- [ ] **Passo 5: Reescrever a trava**

`EndpointDatabaseTests.cs` passa a ter um teste só. O teste antigo, que protegia 2 arquivos, fica coberto por este.

```csharp
public sealed class EndpointDatabaseTests(ITestOutputHelper output)
{
    [Fact]
    public void Endpoint_files_do_not_start_or_grow_their_use_of_the_database_context()
    {
        var current = RepositoryFiles.Source(".cs")
            .Where(path => path.Contains("/Endpoints/", StringComparison.Ordinal))
            .Select(path => (path, uses: Regex.Count(RepositoryFiles.Read(path), @"\bPlatformDbContext\b")))
            .Where(item => item.uses > 0)
            .ToDictionary(item => item.path, item => item.uses);

        ScoreboardFile.Load().Enforce("endpoint-database", current, limit: 0, output);
    }
}
```

Rodar `--filter "FullyQualifiedName~EndpointDatabaseTests"`.

Esperado: FALHA com 11 arquivos "novos" e `scoreboard.endpoint-database.received.txt` gravado.

- [ ] **Passo 6: Conferir e aceitar a base**

O `.received.txt` deve ter exatamente estes 11 arquivos, de `src/Api/SipatOnline.Api/Endpoints/`, somando 83 usos:

| Arquivo | Usos |
| --- | --- |
| `CertificateTemplateEndpoints.cs` | 7 |
| `ClientErrorEndpoints.cs` | 1 |
| `CompanyVideoEndpoints.cs` | 10 |
| `CourseCategoryEndpoints.cs` | 6 |
| `GameExtrasEndpoints.cs` | 5 |
| `LearningEngagementEndpoints.cs` | 16 |
| `PlatformCourseCatalogEndpoints.cs` | 15 |
| `TenantAppearanceEndpoints.cs` | 3 |
| `TenantEndpoints.cs` | 1 |
| `TrainingEditorEndpoints.cs` | 7 |
| `VideoDetailsEndpoints.cs` | 12 |

- Se algum número diferir, conferir com `grep -o PlatformDbContext <arquivo> | wc -l` antes de aceitar.
- Copiar as linhas para `scoreboard.txt`, abaixo de um cabeçalho `# regra<TAB>chave<TAB>valor — ver docs/superpowers/specs/2026-12-09-refatoracao-solid-design.md`.
- Rodar de novo. Esperado: PASSA.

- [ ] **Passo 7: Ver a trava morder (sem commitar)**
  1. Acrescentar a linha `// PlatformDbContext` em `src/Api/SipatOnline.Api/Endpoints/SipatEventEndpoints.cs`.
  2. Rodar e ver falhar com "é novo, com 1".
  3. Desfazer com `git checkout -- src/Api/SipatOnline.Api/Endpoints/SipatEventEndpoints.cs`.

- [ ] **Passo 8: Formatar e commitar**

```bash
git add tests/SipatOnline.ArchitectureTests
git commit -m "test(architecture): endpoint files cannot start or grow their use of the database context" -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

---

### Task 3: Travas de linhas e de tipos, e os números do resto

**Arquivos:**
- Criar, em `tests/SipatOnline.ArchitectureTests/`: `Scoreboard/CodeHygieneRules.cs` e `CodeHygieneTests.cs`.
- Alterar: `Baselines/scoreboard.txt` e `.claude/CLAUDE.md`.

**Interfaces:**
- Usa: `RepositoryFiles` e `ScoreboardFile`, da Tarefa 2.
- Entrega:

```csharp
internal static class CodeHygieneRules
{
    public const int MaxLines = 300;
    public static IReadOnlyDictionary<string, int> FileLines();   // código de produção acima de 300 linhas
    public static IReadOnlyDictionary<string, int> FileTypes();   // arquivos .cs com mais de 1 tipo de topo
    public static IReadOnlyDictionary<string, IReadOnlyDictionary<string, int>> ReportOnly();   // regra → arquivo → ocorrências (só arquivos com 1 ou mais)
}
```

**O que conta como código de produção:**
- `.cs` sob `src/`, fora de `/Migrations/`;
- `.ts` e `.tsx` sob `src/`, sem `.test.` nem `.d.ts` no nome e fora de `/i18n/` e `/patchNotes/`.

**Regras** (expressões exatas; a de `file-types` usa `RegexOptions.Multiline`):

```
file-lines      produção            CountLines(texto), só acima de 300
file-types      .cs                 ^(?:public |internal |file )?(?:(?:sealed|static|abstract|partial|readonly|unsafe) )*(?:class|record struct|record class|record|interface|enum|struct) [A-Za-z_]\w*
                                    (só acima de 1; o projeto usa namespace de arquivo em todos os 274 arquivos com namespace, então os tipos de topo começam na coluna 0)
timespans       .cs sem Options.cs  TimeSpan\.From(?:Milliseconds|Seconds|Minutes|Hours|Days)\(\s*[0-9][0-9_.]*\s*\)
urls            .cs sem Options.cs,
                .ts, .tsx           ["'`]https?://
plan-names      .cs, .ts, .tsx      ["'`](?:Bronze|Prata|Ouro|Diamante)["'`]   (sem diferenciar maiúsculas)
colors          .ts, .tsx           \[#[0-9a-fA-F]{3,8}\]|["'`]#[0-9a-fA-F]{3,8}["'`]
messages        .cs fora de Development*.cs
                                    "[^"\n]*[áéíóúâêôãõçÁÉÍÓÚÂÊÔÃÕÇ][^"\n]*"
tenant-filters  .cs                 Where\([^)\n]*\b(?:TenantId|CompanyId)\b
```

`file-lines` e `file-types` são travas desde já. As outras seis só mostram os números: cada uma liga na fase em que a alternativa existir (roteiro, seção 11, item 8).

- [ ] **Passo 1: Escrever os testes**

```csharp
public sealed class CodeHygieneTests(ITestOutputHelper output)
{
    [Fact]
    public void New_files_stay_within_300_lines_and_big_files_do_not_grow() =>
        ScoreboardFile.Load().Enforce("file-lines", CodeHygieneRules.FileLines(), CodeHygieneRules.MaxLines, output);

    [Fact]
    public void New_files_hold_one_type_and_mixed_files_gain_none() =>
        ScoreboardFile.Load().Enforce("file-types", CodeHygieneRules.FileTypes(), limit: 1, output);

    [Fact]
    public void Prints_what_is_still_hardcoded()
    {
        var report = CodeHygieneRules.ReportOnly();

        Assert.Equal(new[] { "colors", "messages", "plan-names", "tenant-filters", "timespans", "urls" }, report.Keys.Order(StringComparer.Ordinal));
        foreach (var (rule, files) in report.OrderBy(item => item.Key, StringComparer.Ordinal))
            output.WriteLine($"{rule}: {files.Values.Sum()} em {files.Count} arquivos");
    }
}
```

- [ ] **Passo 2: Rodar e ver falhar**

Rodar: `dotnet test tests/SipatOnline.ArchitectureTests --filter "FullyQualifiedName~CodeHygieneTests"`

Esperado: não compila.

- [ ] **Passo 3: Implementar `CodeHygieneRules`** com as expressões acima.

- [ ] **Passo 4: Rodar de novo**

Esperado:
- as duas travas FALHAM, com todas as entradas como "novas" e os `.received.txt` gravados;
- o relatório PASSA.

- [ ] **Passo 5: Conferir os números antes de aceitar**
  - **`file-lines`:** 64 entradas (32 `.cs` e 32 `.ts`/`.tsx`). A maior é `src/Web/SipatOnline.Web/src/api.ts`, com 2865.
  - **`file-types`:** 127 entradas. A maior é `src/Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs`, com 48.
  - **Relatório:** os números devem ficar perto destes:

    | Regra | Ocorrências | Arquivos |
    | --- | --- | --- |
    | `timespans` | 66 | 30 |
    | `messages` | 737 | 117 |
    | `tenant-filters` | 183 | 43 |
    | `colors` | cerca de 500 | — |
    | `plan-names` | cerca de 80 | — |
    | `urls` | cerca de 39 | — |

    Em `colors`, 417 são do app web; o resto é do player. Em `urls`, são 13 no C# e 26 no TS.
  - Se `file-lines` ou `file-types` derem outro número, achar qual exclusão explica a diferença antes de aceitar.

- [ ] **Passo 6: Aceitar a base**

Copiar as linhas dos dois `.received.txt` para `scoreboard.txt` e rodar de novo.

Esperado: PASSA.

- [ ] **Passo 7: Avisar as outras sessões**

No `.claude/CLAUDE.md`, seção "Como executar testes", acrescentar este item:

```
- Placar (`tests/SipatOnline.ArchitectureTests/Baselines/scoreboard.txt`): arquivo de rota não passa a usar o `PlatformDbContext`; arquivo novo tem até 300 linhas e um tipo; os arquivos grandes de hoje não crescem. Se a trava falhar, separe o código; se precisar mesmo crescer, ajuste a linha no mesmo PR e diga por quê. Quando um número desce, copie a linha nova do `scoreboard.<regra>.received.txt`.
```

- [ ] **Passo 8: Formatar e commitar**

```bash
git add tests/SipatOnline.ArchitectureTests .claude/CLAUDE.md
git commit -m "test(architecture): new files stay small and single-type, and big files cannot grow" -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

---

### Task 4: Inventário de empresa

**Arquivos:** criar, em `tests/SipatOnline.IntegrationTests/`: `TenantInventory.cs`, `TenantInventoryTests.cs` e `Baselines/tenant-inventory.txt`.

**Interfaces:**
- Usa:
  - `Snapshot.Match`, da Tarefa 1;
  - `PlatformDbContextFactory` (`src/Infrastructure/SipatOnline.Infrastructure/PlatformDbContextFactory.cs`), que monta o modelo sem abrir conexão.
- Entrega: `internal static class TenantInventory { public static IReadOnlyList<string> Lines(); }`
  - uma linha por tipo de entidade do modelo, no formato `"{DisplayName()} | {coluna} | {situação}"`, em ordem ordinal;
  - `coluna` = `TenantId`; se não houver, `CompanyId`; se não houver nenhuma, `-`. A busca é por `FindProperty`, que inclui as propriedades sombra;
  - `situação` = `required`, `optional` (coluna anulável) ou `none`.

- [ ] **Passo 1: Escrever o teste**

É `[Fact]` comum, porque não precisa de banco.

```csharp
public sealed class TenantInventoryTests
{
    [Fact]
    public void Every_entity_states_its_company_column()
    {
        var lines = TenantInventory.Lines();

        Assert.Contains("SipatEventEntity | TenantId | required", lines);
        Assert.Contains("PlatformCourseEntity | TenantId | optional", lines);
        Snapshot.Match("tests/SipatOnline.IntegrationTests/Baselines/tenant-inventory.txt", lines);
    }
}
```

- [ ] **Passo 2: Rodar e ver falhar**

Rodar: `dotnet test tests/SipatOnline.IntegrationTests --filter "FullyQualifiedName~TenantInventoryTests"`

Esperado: não compila.

- [ ] **Passo 3: Implementar `TenantInventory.Lines`.**

- [ ] **Passo 4: Rodar de novo**

Esperado: FALHA por "base vazia", com `tenant-inventory.received.txt` gravado.

- [ ] **Passo 5: Conferir contra o código**
  - Entidades com `public Guid TenantId` saem como `required`.
  - Entidades com `public Guid? TenantId` saem como `optional`: AuditEntry, PlatformCourse, PlatformIdentityUser, UserAvatar, UserPicture e as que dividem arquivo com elas.
  - Tabelas do Identity, `DataProtectionKey` e as entidades sem coluna saem como `none`.
  - Cada `none` que pertence a uma empresa (por exemplo, a ligação vídeo–assunto) entra numa lista na descrição do PR. Essa lista é o trabalho da Fase 2.

- [ ] **Passo 6: Aceitar a base**

Renomear o `.received.txt` para `tenant-inventory.txt` e rodar de novo.

Esperado: PASSA.

- [ ] **Passo 7: Commitar**

```bash
git add tests/SipatOnline.IntegrationTests
git commit -m "test(tenancy): every entity states which company column it has" -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

---

### Task 5: Sonda entre empresas

**Arquivos:**
- Alterar: `tests/SipatOnline.IntegrationTests/Support/TrainingAudienceScenario.cs`.
- Criar: `tests/SipatOnline.IntegrationTests/Platform/CrossCompanyProbe.cs` e `tests/SipatOnline.IntegrationTests/Platform/CrossCompanyProbeTests.cs`.

**Interfaces:**
- Usa:
  - de `TrainingAudienceScenario`: `StartAsync`, `UnitAsync`, `SectorAsync`, `PersonAsync`, `TrainingAsync`, `OperationAsync`, `Admin` e `Factory`;
  - `CreateTenantRequest`, de `Tenancy.Application`;
  - o cabeçalho `X-Sipat-Company`, cujo valor é o id da empresa (ver `PlatformCompanyContextMiddleware.HeaderName`).
- Entrega, no cenário:
  - **`public Guid TenantId { get; }`:** na A é `SipatOnlineApiFactory.DefaultTenantId`; na B é o id criado.
  - **`public static Task<JsonElement> SendAs(HttpClient client, HttpMethod method, string path, object body, HttpStatusCode expected = HttpStatusCode.OK)`:** é o corpo atual de `Send`, com `client` no lugar de `Admin`. `Send` passa a chamar `SendAs(Admin, …)`.
  - **`public async Task<TrainingAudienceScenario> OtherCompanyAsync(string key, string name)`:**
    1. a operação cria a empresa com `POST /api/platform/companies` e `new CreateTenantRequest(key, name, "client-admin", $"{name} Admin", "CompanyAdminPassword123", "Diamante")`; espera `Created` e lê o `id`;
    2. abre um cliente em `https://{key}.localhost`;
    3. entra com `POST /api/identity/login` e `new LoginRequest("client-admin", "CompanyAdminPassword123")`; espera `NoContent`;
    4. devolve um cenário que divide o mesmo Postgres e a mesma `Factory`.
  - **Construtor:** ganha `Guid tenantId` e `bool ownsHost`. `DisposeAsync` sempre descarta o próprio `Admin`; `Factory` e Postgres, só quando `ownsHost`.
  - **`Client`:** passa a ser `Client(SipatOnlineApiFactory factory, string host = "integration-test.localhost")`.
- Entrega, na sonda:

```csharp
internal sealed record CrossCompanyIds(Guid Company, Guid Unit, Guid Sector, Guid Person, Guid Training)
{
    public IEnumerable<string> Expand(string routePattern);   // um caminho por combinação; só {id:guid} vira vários
}

internal static class CrossCompanyProbe
{
    public static IReadOnlyList<string> GetRoutes(IServiceProvider services);   // padrões GET sob /api/, fora de /api/platform/, ordem ordinal, sem repetição
}
```

**Troca de parâmetros em `Expand`** (pelo nome, sem olhar a restrição, salvo onde indicado):
- `unitId` vira `Unit`; `sectorId` vira `Sector`;
- `userId` e `participantId` viram `Person`;
- `sipatId` e `sipatEventId` viram `Training`;
- `companyId` e `tenantId` viram `Company`;
- `id` com `:guid` vira um caminho para cada um de `Unit`, `Sector`, `Person` e `Training`;
- qualquer outro `:guid` vira `00000000-0000-0000-0000-0000000000b0`;
- `:long` ou `:int` vira `1`;
- qualquer outro, inclusive `{*resto}`, vira `sonda`.

- [ ] **Passo 1: Escrever o teste**

O marcador `sonda-b` está no nome de tudo que a B cria. Se a validação de login recusar `sonda-b-pessoa`, usar outro login que contenha `sonda-b`, porque o `PersonAsync` usa o login como nome.

```csharp
public sealed class CrossCompanyProbeTests
{
    private const string Marker = "sonda-b";

    [DockerFact]
    public async Task No_company_sees_anything_of_another()
    {
        await using var a = await TrainingAudienceScenario.StartAsync();
        await using var b = await a.OtherCompanyAsync("sonda-b", "SONDA-B Empresa");
        var unit = await b.UnitAsync("SONDA-B Unidade");
        var sector = await b.SectorAsync("SONDA-B Setor");
        var person = await b.PersonAsync("sonda-b-pessoa", unit, sector);
        var training = await b.TrainingAsync("SONDA-B Treinamento", 2, (unit, sector));
        var ids = new CrossCompanyIds(b.TenantId, unit, sector, person, training);

        Assert.Contains(Marker, await BodyAsync(b.Admin, $"/api/admin/sipats/{training}"), StringComparison.OrdinalIgnoreCase);

        var routes = CrossCompanyProbe.GetRoutes(a.Factory.Services);
        Assert.True(routes.Count >= 50, $"Só {routes.Count} rotas GET para sondar.");

        var leaks = new List<string>();
        foreach (var path in routes.SelectMany(ids.Expand))
            if ((await BodyAsync(a.Admin, path)).Contains(Marker, StringComparison.OrdinalIgnoreCase))
                leaks.Add($"administrador da A: GET {path}");

        using var operation = await a.OperationAsync();
        operation.DefaultRequestHeaders.Add("X-Sipat-Company", a.TenantId.ToString("D"));
        foreach (var path in routes.Where(OperatorActsInCompany).SelectMany(ids.Expand))
            if ((await BodyAsync(operation, path)).Contains(Marker, StringComparison.OrdinalIgnoreCase))
                leaks.Add($"operação dentro da A: GET {path}");

        Assert.True(leaks.Count == 0, "Dados da empresa B apareceram para a A:\n" + string.Join('\n', leaks));
    }

    private static bool OperatorActsInCompany(string route) =>
        route.StartsWith("/api/admin/", StringComparison.Ordinal)
        || route.StartsWith("/api/tenant/branding", StringComparison.Ordinal)
        || route.StartsWith("/api/tenant/certificate-template", StringComparison.Ordinal);

    private static async Task<string> BodyAsync(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        return await response.Content.ReadAsStringAsync();
    }
}
```

- [ ] **Passo 2: Rodar e ver falhar**

Rodar: `dotnet test tests/SipatOnline.IntegrationTests --filter "FullyQualifiedName~CrossCompanyProbeTests"`

Esperado: não compila.

- [ ] **Passo 3: Mudar o cenário** conforme as Interfaces.

- [ ] **Passo 4: Implementar `CrossCompanyProbe` e `CrossCompanyIds`.**

- [ ] **Passo 5: Rodar a sonda**

Esperado: PASSA. Se falhar com vazamento, vale a regra das Restrições globais: parar, registrar o incidente e avisar.

- [ ] **Passo 6: Ver a sonda morder (sem commitar)**
  1. Trocar `a.Admin` por `b.Admin` no primeiro laço.
  2. Rodar e ver falhar, listando rotas da B.
  3. Desfazer a troca.

- [ ] **Passo 7: Conferir que o cenário continua servindo aos outros testes**

Mais 12 classes usam o cenário; o CI roda todas. Localmente, rodar só:

`--filter "FullyQualifiedName~OpenDoorsTests|FullyQualifiedName~TrainingAudienceApiTests"`

Esperado: PASSA.

- [ ] **Passo 8: Commitar**

```bash
git add tests/SipatOnline.IntegrationTests
git commit -m "test(tenancy): a company never sees another company's data on any GET route" -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

---

### Task 6: Interfaces e construtores pequenos

**Arquivos:**
- Criar, em `tests/SipatOnline.ArchitectureTests/`: `Scoreboard/TypeShape.cs` e `TypeShapeTests.cs`.
- Alterar: `Baselines/scoreboard.txt`.

**Interfaces:**
- Usa: `ScoreboardFile`, da Tarefa 2.
- Entrega:

```csharp
internal static class TypeShape
{
    public const int MaxInterfaceMethods = 8;
    public const int MaxConstructorDependencies = 6;
    public static IReadOnlyList<Type> ProductTypes();                          // tipos de todo SipatOnline.*.dll em AppContext.BaseDirectory cujo nome não termina em Tests
    public static IReadOnlyDictionary<string, int> InterfaceMethods();         // FullName da interface → métodos declarados (sem get/set/add/remove), só acima de 8
    public static IReadOnlyDictionary<string, int> ConstructorDependencies();  // FullName da classe → parâmetros do maior construtor público; só classes não abstratas com algum parâmetro de interface, só acima de 6
}
```

**Como carregar os tipos:**
- carregar cada assembly com `Assembly.Load(AssemblyName.GetAssemblyName(path))`;
- se vier `ReflectionTypeLoadException`, usar os tipos que carregaram;
- ignorar tipos gerados pelo compilador, os que têm `<` no nome.

- [ ] **Passo 1: Escrever os testes**

```csharp
public sealed class TypeShapeTests(ITestOutputHelper output)
{
    [Fact]
    public void Interfaces_do_not_grow_past_eight_methods() =>
        ScoreboardFile.Load().Enforce("interface-methods", TypeShape.InterfaceMethods(), TypeShape.MaxInterfaceMethods, output);

    [Fact]
    public void Classes_do_not_take_more_than_six_dependencies() =>
        ScoreboardFile.Load().Enforce("constructor-dependencies", TypeShape.ConstructorDependencies(), TypeShape.MaxConstructorDependencies, output);

    [Fact]
    public void Reads_every_product_assembly()
    {
        var names = TypeShape.ProductTypes().Select(type => type.Assembly.GetName().Name ?? "").Distinct().ToList();

        Assert.Contains("SipatOnline.Api", names);
        Assert.Contains("SipatOnline.Learning.Application", names);
        Assert.DoesNotContain(names, name => name.EndsWith("Tests", StringComparison.Ordinal));
    }
}
```

- [ ] **Passo 2: Rodar e ver falhar**

Rodar: `dotnet test tests/SipatOnline.ArchitectureTests --filter "FullyQualifiedName~TypeShapeTests"`

Esperado: não compila.

- [ ] **Passo 3: Implementar `TypeShape`.**

- [ ] **Passo 4: Rodar e conferir**

Esperado: as duas travas FALHAM, com tudo como "novo". Conferir no `.received.txt`:
- `interface-methods` tem `ILearningStore` com 22 e `IPlatformCourseCatalogStore` com 20;
- `constructor-dependencies` tem `SipatPlanService` com 11.

- [ ] **Passo 5: Aceitar a base**

Copiar as linhas para `scoreboard.txt` e rodar de novo.

Esperado: PASSA.

- [ ] **Passo 6: Formatar e commitar**

```bash
git add tests/SipatOnline.ArchitectureTests
git commit -m "test(architecture): interfaces and constructors cannot grow past their limits" -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

---

### Fechamento

- [ ] Rodar `git diff --stat origin/dev -- src`.
  Esperado: nada. Se aparecer qualquer arquivo de `src/`, ele sai do PR.
- [ ] Abrir o PR para `dev`. A descrição traz:
  - o que cada teste trava;
  - os números do placar;
  - a lista de entidades `none` da Tarefa 4;
  - a frase "nenhum arquivo em src/ mudou".

  Depois, esperar o CI verde.
- [ ] Se os números medidos pelos testes diferirem da tabela "Placar" do roteiro, atualizar a tabela.
