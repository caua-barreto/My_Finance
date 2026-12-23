<p align="center">
  <img src="docs/img/capa.png" alt="MyFinance: suas finanças, explicadas por agentes de IA" width="100%">
</p>

<p align="center">
  <img alt="Angular 22" src="https://img.shields.io/badge/Angular-22-1f7a4c">
  <img alt=".NET 10" src="https://img.shields.io/badge/.NET-10-1f7a4c">
  <img alt="SQLite" src="https://img.shields.io/badge/SQLite-EF%20Core-1f7a4c">
  <img alt="DeepSeek" src="https://img.shields.io/badge/IA-DeepSeek-1f7a4c">
  <img alt="Status" src="https://img.shields.io/badge/status-em%20desenvolvimento-a9dcbd">
</p>

<p align="center">
  <a href="docs/video/demo.mp4"><strong>Vídeo</strong></a> ·
  <a href="#funcionalidades"><strong>Funcionalidades</strong></a> ·
  <a href="#arquitetura-em-camadas"><strong>Arquitetura</strong></a> ·
  <a href="#banco-de-dados-local"><strong>Banco de dados</strong></a> ·
  <a href="#programação-assíncrona"><strong>Assincronismo</strong></a> ·
  <a href="#documentação-da-api-com-scalar"><strong>API</strong></a> ·
  <a href="#como-rodar"><strong>Como rodar</strong></a>
</p>

## A proposta

**O problema.** Aplicativos de finanças mostram gráficos e deixam a interpretação com você. Saber que gastou R$&nbsp;4.182,60 não diz se isso é muito, por que aconteceu nem o que fazer.

**A ideia.** No MyFinance, o centro de cada tela é um **bloco de análise escrito por IA**: poucos tópicos sobre o que mudou, o que pesa e onde dá para agir. Para saber mais, você pergunta no chat que fica dentro do próprio bloco.

**O que torna diferente.** Duas regras guiam o sistema inteiro:

1. **A IA não faz conta.** O código calcula tudo e entrega os números prontos. A IA só escreve sobre eles, o que reduz o risco de números inventados (alucinações).
2. **A IA não grava nada sozinha.** Ela propõe, e você confirma.

<p align="center">
  <a href="docs/video/demo.mp4"><img src="docs/video/demo.gif" alt="Demonstração: registrar um gasto pelo chat, confirmar e importar um extrato" width="900"></a><br>
  <sub>Registrar um gasto pelo chat e importar um extrato. Os prints e o <a href="docs/video/demo.mp4">vídeo completo</a> usam dados fictícios e a IA simulada do projeto.</sub>
</p>

## Sobre o projeto

Este é o meu **primeiro projeto fullstack com IA**. Como hoje a maioria dos desenvolvedores usa IA na produção de código, busquei acima de tudo entender, de maneira ampla, as tecnologias que estou usando (**C#, .NET, Angular e TypeScript**), tomando como base a visão de **engenharia e arquitetura**.

Meu objetivo também foi aprender a colocar agentes de IA dentro de um produto de verdade: com banco de dados, serviços externos que falham, custo por chamada e números que não podem ser inventados.

Em vez de um banco com servidor próprio, como SQL Server, PostgreSQL ou MongoDB, apostei numa **infraestrutura enxuta e local**: os dados ficam num arquivo no seu computador, sem conta e sem nuvem. Só o necessário para as análises vai para a IA ([o que sai e o que fica](#privacidade)).

**O que pratiquei aqui:**

| Tema | Onde aparece |
| --- | --- |
| Arquitetura em camadas | [Quatro projetos](#arquitetura-em-camadas), com a separação garantida pelo compilador |
| Programação assíncrona | [Tarefas em paralelo, limites, cancelamento e deduplicação](#programação-assíncrona) |
| Banco de dados | [SQLite, EF Core, migrations, índice e transação](#banco-de-dados-local) |
| APIs | [Rotas documentadas com OpenAPI e Scalar](#documentação-da-api-com-scalar) |
| Frontend em componentes | [Angular com signals](#frontend-em-componentes) |
| IA aplicada | [Especialistas, ferramentas e validação](#como-a-ia-funciona) |

## Funcionalidades

<table>
<tr>
<td width="50%" valign="top">
<a href="docs/img/resumo.png"><img src="docs/img/resumo.png" alt="Resumo do mês"></a><br>
<strong>Resumo do mês</strong><br>
Indicadores econômicos, a análise geral e destaques curtos.
</td>
<td width="50%" valign="top">
<a href="docs/img/despesas.png"><img src="docs/img/despesas.png" alt="Receitas e despesas"></a><br>
<strong>Receitas e despesas</strong><br>
Filtros, gráfico em barras ou pizza, busca e a análise do período.
</td>
</tr>
<tr>
<td width="50%" valign="top">
<a href="docs/img/chat-propostas.png"><img src="docs/img/chat-propostas.png" alt="Chat que registra lançamentos"></a><br>
<strong>Chat que registra lançamentos</strong><br>
Diga “gastei 45 no iFood ontem” e confirme o cartão. Também responde perguntas e propõe correções.
</td>
<td width="50%" valign="top">
<a href="docs/img/importacao.png"><img src="docs/img/importacao.png" alt="Importação de extratos"></a><br>
<strong>Importação de extratos</strong><br>
OFX, CSV, Excel, PDF ou imagem, com categoria sugerida e repetidos desmarcados.
</td>
</tr>
<tr>
<td width="50%" valign="top">
<a href="docs/img/metas.png"><img src="docs/img/metas.png" alt="Metas"></a><br>
<strong>Metas</strong><br>
Progresso, quanto guardar por mês e metas sugeridas pelo seu momento de vida.
</td>
<td width="50%" valign="top">
<a href="docs/img/investimentos.png"><img src="docs/img/investimentos.png" alt="Investimentos"></a><br>
<strong>Investimentos</strong><br>
Patrimônio, alocação por classe e rendimento pelo preço atual.
</td>
</tr>
</table>

<details>
<summary><strong>Ver no celular</strong></summary>

<p align="center">
  <img src="docs/img/celular.png" alt="Aba Resumo no celular, com a barra de abas embaixo" width="300">
</p>

</details>

## Tecnologias

| Camada | Tecnologia |
| --- | --- |
| Frontend | Angular 22: signals, componentes standalone, View Transitions |
| Visual | CSS próprio com tokens (cores, raios, movimento), fonte Instrument Sans, responsivo até 375 px |
| Backend | ASP.NET Core Minimal API (.NET 10) |
| Banco de dados | SQLite com Entity Framework Core |
| IA | DeepSeek (API compatível com OpenAI), chamado direto do C# por `HttpClient` |
| Documentação da API | OpenAPI + Scalar |
| Cotações | brapi (B3) com Yahoo Finance como reserva; Yahoo para EUA e moedas |
| Importação | ClosedXML (Excel), PdfPig (PDF), Tesseract + Poppler (OCR local) |
| Testes | xUnit no backend (116 testes) e Vitest no frontend (63 testes) |

## Visão geral

O frontend e o backend são projetos separados, que conversam por uma API HTTP em JSON. O site nunca fala direto com a IA nem com as cotações, então as chaves ficam só no backend.

```mermaid
flowchart LR
    U([Você]) --> F["<b>Frontend</b><br/>Angular"]
    F <-->|"HTTP / JSON"| B["<b>Backend</b><br/>ASP.NET Core"]
    F -.- L[("localStorage<br/>metas e conversas")]
    B <--> D[("SQLite<br/>myfinance.db")]
    B --> IA["DeepSeek<br/>IA"]
    B --> Q["brapi e Yahoo<br/>cotações"]
    B --> E["AwesomeAPI e Banco Central<br/>indicadores"]
```

<details>
<summary><strong>Ver as pastas do repositório</strong></summary>

```
MyFinance/
├── configs.json                       # configuração da IA e das cotações
├── system_prompt.json                 # prompts da IA
├── backend/
│   ├── src/
│   │   ├── MyFinance.Domain/          # o que existe: transações, investimentos, rendas
│   │   ├── MyFinance.Application/     # o que o sistema faz: serviços, DTOs e interfaces
│   │   ├── MyFinance.Infrastructure/  # como falar com o que está fora: banco, IA, cotações, OCR
│   │   └── MyFinance.Api/             # por onde se entra: rotas HTTP
│   └── tests/MyFinance.Tests/
├── frontend/src/app/
│   ├── core/  layout/  shared/        # base do app, barra do topo e funções comuns
│   └── features/                      # uma pasta por assunto
├── docs/                              # prints, vídeo e extrato de demonstração
└── scripts/demo/                      # gera os prints e o vídeo com dados fictícios
```

</details>

## Arquitetura em camadas

Por noção de engenharia, utilizei a clássica **arquitetura em camadas**, no estilo da Clean Architecture. A ideia é que cada parte do sistema responda a **uma pergunta**:

| Camada | Pergunta que responde | O que mora nela | O que não pode ter |
| --- | --- | --- | --- |
| **Api** | Por onde o pedido entra? | As rotas: recebem o pedido do frontend, chamam o serviço certo e respondem | Regras e consultas ao banco |
| **Application** | O que o sistema faz com ele? | Os serviços (casos de uso), os DTOs e as interfaces do que ela precisa | SQLite, chamadas HTTP, leitores de Excel e PDF |
| **Domain** | O que existe no sistema? | As entidades e as regras principais: `Transaction`, `Investment`, `TransactionFingerprint` | Banco, HTTP, JSON |
| **Infrastructure** | Como falar com o que está fora? | A conexão com o banco (pelo Entity Framework Core), a IA, as cotações, o OCR | Regras de negócio |

As setas mostram quem conhece quem:

```mermaid
flowchart TD
    A["<b>Api</b><br/>rotas HTTP"] --> P["<b>Application</b><br/>serviços e interfaces"]
    A --> I["<b>Infrastructure</b><br/>banco, IA, cotações, OCR"]
    I --> P
    P --> D["<b>Domain</b><br/>entidades e regras"]
```

As setas apontam sempre para as regras. O Domain não conhece ninguém, e a Application não sabe que existem SQLite, brapi ou DeepSeek. Cada camada é um projeto `.csproj`, então isso não depende de disciplina: se a Application tentar usar uma classe da Infrastructure, **o código não compila**.

### Como a regra usa a brapi sem conhecer a brapi

A Application precisa de preços, mas não pode saber de onde eles vêm. Ela declara o que precisa numa **interface**:

```csharp
// Application/Quotes/IQuoteSource.cs
public interface IQuoteSource
{
    string Name { get; }
    bool Supports(string ticker);
    Task<Quote?> FetchAsync(string ticker, CancellationToken ct);
}
```

A Infrastructure cumpre esse contrato com `BrapiQuoteSource` e `YahooQuoteSource`, e a **injeção de dependência** liga as duas pontas:

```csharp
// Infrastructure/DependencyInjection.cs (a ordem importa: brapi primeiro)
services.AddSingleton<IQuoteSource>(sp => sp.GetRequiredService<BrapiQuoteSource>());
services.AddSingleton<IQuoteSource, YahooQuoteSource>();
```

O `QuoteService` recebe a lista de fontes e tenta uma por uma. Para trocar a brapi por outro serviço, crio uma classe nova e mudo o registro. A regra de negócio não muda, e nos testes uso uma fonte falsa no lugar.

### O caminho de um pedido

O que acontece quando você confirma um lançamento sugerido no chat:

```mermaid
sequenceDiagram
    actor V as Você
    participant F as Frontend
    participant E as Api
    participant A as Application
    participant D as SQLite
    V->>F: Confirmar o cartão
    F->>E: POST /api/propostas/aplicar
    E->>A: ProposalApplier
    A->>A: valida todas as propostas
    alt alguma está errada
        A-->>F: 400, com o erro de cada uma
    else todas corretas
        A->>D: grava tudo numa transação
        D-->>A: ids criados
        A-->>F: 200, lançamentos salvos
        F-->>V: a tela se atualiza
    end
```

### Features do backend

Dentro da Application, cada assunto tem a própria pasta:

| Pasta em `Application/` | O que faz |
| --- | --- |
| `Transactions`, `Incomes`, `Investments` | Cadastro de cada assunto |
| `Quotes` | Preço atual, com cache e fonte reserva |
| `Portfolio` | Junta investimentos e preços e calcula o rendimento |
| `Indicators` | Dólar, Selic, IPCA e IGP-M |
| `StatementImport` | Lê extratos e devolve propostas |
| `Proposals` | Valida e grava o que você confirmou |
| `Ai` | Análises, chat, cálculos e prompts |

<details>
<summary><strong>Serviços externos e o que acontece quando eles falham</strong></summary>

| Serviço | Para quê | Se falhar |
| --- | --- | --- |
| DeepSeek | Análises, chat e leitura de PDF e imagens | A tela mostra o erro; o resto do app continua |
| brapi | Preço e classe dos ativos da B3 | Usa o Yahoo |
| Yahoo Finance | Reserva da brapi, ativos dos EUA e moedas | Usa o último preço (até 7 dias), marcado como antigo |
| AwesomeAPI e Banco Central | Dólar, Selic, IPCA e IGP-M | Usa o último valor válido; um não derruba os outros |

</details>

<details>
<summary><strong>Como cada formato de extrato é lido</strong></summary>

| Formato | Como é lido | Vai para a IA? |
| --- | --- | --- |
| OFX | Leitor próprio, resultado exato | Não |
| CSV, Excel (.xlsx) | Colunas reconhecidas pelo nome (data, descrição, valor ou entrada/saída) | Só o cabeçalho e 3 linhas, se as colunas não forem reconhecidas |
| PDF com texto | PdfPig extrai o texto de cada página | Sim, o texto de cada página |
| Imagem ou PDF escaneado | OCR local com Tesseract (a imagem não sai do computador) | Sim, o texto reconhecido |

Cada lançamento recebe uma **impressão** (data + valor + descrição normalizada). Importar o mesmo extrato de novo, ou um lançamento com o mesmo valor a até 1 dia de distância de outro, chega marcado como "já existe". A categoria vem do seu histórico (a mesma descrição já categorizada antes), de regras por palavra-chave ou fica "Outros". O arquivo é lido da memória e descartado; o log registra só o formato e a quantidade.

</details>

## Banco de dados local

O MyFinance usa **SQLite**: o banco inteiro é um arquivo, o `myfinance.db`. Não há servidor para instalar, usuário para criar nem conta na nuvem. Na primeira vez que a API roda, ela cria o arquivo sozinha, vazio.

```mermaid
erDiagram
    Transactions {
        int Id PK
        text Description
        decimal Amount
        datetime Date
        int Type "1 receita, 2 despesa"
        text Category
        text Origem "manual, chat ou importacao"
        text Impressao "acha duplicadas (índice)"
    }
    Investments {
        int Id PK
        text Ticker
        int Quantity
        decimal AveragePrice
        datetime Date
        int Type
        text Discriminator "Equity ou FixedIncome"
        decimal PrefixRate "só renda fixa"
        decimal PosfixRate "só renda fixa"
        datetime LastDate "só renda fixa"
    }
    Incomes {
        int Id PK
        decimal MonthlyIncome
        text GoalsDescription
    }
```

As três tabelas são independentes, porque hoje o sistema atende uma pessoa só.

**Do C# para a tabela.** Não escrevo SQL à mão. O **Entity Framework Core** transforma as classes do Domain em tabelas e as consultas em C# em SQL. O que cada peça faz:

| Recurso | Para que serve aqui |
| --- | --- |
| **Migrations** | O histórico do banco em código. A API aplica as que faltam ao iniciar, então um banco antigo se atualiza sem perder dados |
| **Herança em uma tabela** | Renda variável e renda fixa dividem a tabela `Investments`, e a coluna `Discriminator` diz qual é qual |
| **Índice em `Impressao`** | Cada lançamento tem um "RG" feito de data, valor e descrição. É assim que a importação reconhece um extrato repetido |
| **Transação** | Um extrato com 40 lançamentos entra inteiro ou não entra. Nunca fica pela metade |
| **`decimal` para dinheiro** | Evita os erros de arredondamento do `double`, em que 0,1 + 0,2 não dá exatamente 0,3 |
| **Leitura sem rastreamento** | `AsNoTracking()` em consultas que só leem, para gastar menos memória |

**Por que local?** Para uma pessoa no próprio computador, um servidor de banco só acrescentaria instalação e custo. O preço dessa escolha: não há acesso de outros aparelhos, o arquivo não é criptografado, e o backup é por sua conta.

**Backup:** pare a API e copie `backend/src/MyFinance.Api/myfinance.db`. O Git ignora esse arquivo, então seus dados não vão para o repositório.

**E se crescer?** Só a Infrastructure conhece o SQLite. Migrar para PostgreSQL seria trocar o provedor do EF Core e refazer as migrations, sem reescrever as regras.

### O que fica no navegador

Metas, o texto "Sobre você", análises e conversas ficam no `localStorage`. Sobrevivem a fechar o site, mas se perdem ao limpar os dados do navegador ou trocar de aparelho. Levar isso para o SQLite é o próximo passo.

### Privacidade

Para gerar as análises, um resumo das suas finanças é enviado ao DeepSeek, que tem servidores na China. No chat, os lançamentos que a IA busca também vão para o modelo. Na importação, OFX, CSV e Excel ficam no seu computador; de PDF e imagens, só o texto vai para o DeepSeek (a imagem passa por OCR local antes). A API não grava em log os contextos, as perguntas, as respostas nem o conteúdo dos arquivos.

## Programação assíncrona

O sistema passa a maior parte do tempo **esperando**: o banco, a IA, as cotações. Uma análise leva alguns segundos. Com `async/await`, a thread que espera fica livre para atender outros pedidos em vez de ficar parada.

A partir daí, cada técnica resolve um problema concreto:

| Problema | Solução | Onde |
| --- | --- | --- |
| Buscar dólar, Selic, IPCA e IGP-M em fila seria lento | `Task.WhenAll`: as quatro buscas começam juntas | `PublicIndicatorsClient` |
| Dois pedidos iguais ao mesmo tempo pagariam a IA duas vezes | Os dois esperam a **mesma** `Task` | `InFlightCalls` |
| Chamadas demais ao DeepSeek ao mesmo tempo | `SemaphoreSlim`: no máximo 3 por vez, o resto espera | `CallLimiter` |
| Um serviço externo que não responde | Tempo limite com `CancellationToken` | Clientes de IA, cotações, indicadores e OCR |
| Repetir uma análise que não mudou | Cache de 1 hora | `FinancialAnalyst` |

O melhor exemplo é o Resumo. Quatro especialistas analisam cada área **em paralelo**, e um quinto escreve a visão geral a partir do que eles encontraram (*fan-out / fan-in*):

```mermaid
flowchart LR
    C["Dados do mês"] --> S1["Receitas"] & S2["Despesas"] & S3["Metas"] & S4["Investimentos"]
    S1 & S2 & S3 & S4 --> W{{"Task.WhenAll"}}
    W --> R["Resumo"]
```

```csharp
// Application/Ai/Analysis/FinancialAnalyst.cs
var areas = await Task.WhenAll(ContextSplitter.Split(context)
    .Select(async part => (Section: part.Key, Analysis: await TryAnalyzeAreaAsync(part.Key, part.Value, ct))));
```

Se uma área falhar, as outras continuam: o Resumo sai assim mesmo e avisa o que ficou de fora. E, se um pedido for cancelado, só a espera dele termina. Quem aguardava a mesma análise recebe o resultado normalmente.

## Documentação da API com Scalar

A API se documenta sozinha. Com ela rodando, abra **http://localhost:5036/scalar**:

<p align="center">
  <img src="docs/img/scalar.png" alt="Scalar: página inicial da documentação, com os grupos de rotas" width="900">
</p>

Cada rota tem descrição, campos obrigatórios, exemplo pronto em várias linguagens e o formato da resposta. O botão **Test** envia o pedido dali mesmo, sem precisar do frontend nem do Postman:

<p align="center">
  <img src="docs/img/scalar-rota.png" alt="Scalar: rota Criar transação, com campos, exemplo em curl e resposta" width="900">
</p>

**Como funciona.** O ASP.NET lê as rotas e gera um arquivo no padrão **OpenAPI** (`/openapi/v1.json`), que o **Scalar** transforma nessa tela. As descrições ficam no código, ao lado de cada rota, para mudarem junto com ela.

> [!WARNING]
> Os pedidos feitos pelo Scalar são reais: um `POST` grava no banco, e as rotas de IA gastam créditos. A tela só existe em ambiente de desenvolvimento.

<details>
<summary><strong>Ver todas as rotas</strong></summary>

| Método | Rota | O que faz |
| --- | --- | --- |
| GET | `/api/transactions` | Lista as transações |
| POST | `/api/transactions` | Cadastra uma transação (`type`: 1 = receita, 2 = despesa) |
| PUT / DELETE | `/api/transactions/{id}` | Corrige ou exclui uma transação |
| GET | `/api/investments` | Lista os investimentos |
| POST | `/api/investments/equity` | Cadastra renda variável |
| POST | `/api/investments/fixed-income` | Cadastra renda fixa |
| PUT / DELETE | `/api/investments/{id}` | Corrige (só os campos enviados) ou exclui um investimento |
| GET | `/api/income` | Mostra a renda cadastrada |
| POST | `/api/income` | Cadastra uma renda |
| GET | `/api/indicadores` | Dólar (AwesomeAPI), Selic, IPCA e IGP-M (Banco Central) |
| GET | `/api/cotacoes?tickers=PETR4,AAPL` | Preço atual de até 20 tickers (brapi, Yahoo como reserva) |
| GET | `/api/carteira` | Investimentos do banco já com o preço atual, a classe e o rendimento |
| POST | `/api/ia/analise` | Gera a análise de uma aba |
| POST | `/api/ia/conversa` | Responde no chat de uma aba e devolve `propostas` quando você pede uma mudança |
| POST | `/api/importacao` | Lê um extrato (multipart, campo `arquivo`, até 10 MB) e devolve propostas, sem gravar |
| POST | `/api/propostas/aplicar` | Valida e grava as propostas aceitas, tudo ou nada |

Exemplo de corpo para `POST /api/transactions`:

```json
{
  "description": "Mercado",
  "amount": 230.50,
  "date": "2026-12-19T12:00:00",
  "type": 2,
  "category": "Alimentação"
}
```

</details>

## Frontend em componentes

O frontend é **orientado a componentes**: cada parte da tela é uma classe TypeScript com seu próprio HTML e CSS, e as telas são montadas juntando essas partes.

```
App
├── TopBar
├── Overview ─────────────► AnalysisBlock
├── Expenses / Income ────► TransactionsPanel
│                             ├── TransactionFilters
│                             ├── AnalysisBlock
│                             ├── CategoryChart
│                             ├── TransactionTable
│                             └── AddTransaction ──► ImportReview
├── Goals ────────────────► AnalysisBlock
├── Investments ──────────► AnalysisBlock
└── Footer

AnalysisBlock ──► AiText (texto formatado) + ProposalCard (cartão do chat)
```

**Componentes reaproveitados.** O `AnalysisBlock` é o coração do app e aparece nas cinco abas. Muda só o que ele recebe:

```html
<app-analysis-block section="metas" title="Análise das suas metas" [context]="context()" />
```

Receitas e Despesas são a mesma tela, o `TransactionsPanel`. A página de Despesas inteira é uma linha:

```html
<app-transactions-panel kind="despesa" title="Despesas" [canAdd]="true" />
```

**Dados descem, avisos sobem.** O componente pai busca os dados e guarda os filtros. Os filhos recebem por `input()` e avisam o que você fez por `output()`. Quando você clica numa categoria do gráfico, ele só avisa o painel, e é o painel que filtra a tabela.

**Estado com signals.** Totais, listas e percentuais são `computed()`: quando um filtro ou um lançamento muda, o que depende dele se recalcula. Metas e conversas usam um `persistedSignal`, um signal que também se salva no navegador.

**Tela separada dos dados.** Componentes não chamam a API. Isso fica nos serviços de cada feature, e um conversor traduz os campos do JSON para os modelos usados no código:

```
API ou localStorage ─► *.dto.ts ─► *.mapper.ts ─► *.model.ts ─► componente
```

Os gráficos e o visual são CSS próprio, sem biblioteca de componentes. Mais detalhes no [README do frontend](frontend/README.md).

## Como a IA funciona

```mermaid
flowchart LR
    A["Dados<br/>da aba"] --> B["<b>FactSheetBuilder</b><br/>faz as contas"]
    B --> C["<b>SpecialistPrompts</b><br/>monta o prompt"]
    C --> D["<b>DeepSeek</b><br/>escreve em JSON"]
    D --> E["<b>AnalysisValidator</b><br/>confere e limpa"]
    E --> F["Análise<br/>na tela"]
```

- **A IA não faz conta.** O site soma os totais por categoria; variações, projeção do mês, percentuais e quanto guardar por meta saem do C#, já formatados em pt-BR. O modelo só escreve sobre esses fatos.
- **A IA nunca grava nada sozinha.** Metas sugeridas só entram com o seu clique. Mudanças pedidas no chat e lançamentos lidos de um extrato viram **propostas**: só depois da sua confirmação a tela as envia para `POST /api/propostas/aplicar`, que valida e grava o lote inteiro numa transação do banco (ou nada, se algo estiver errado).
- **Texto curto e limpo.** De 3 a 5 tópicos, com 1 ou 2 números cada. Detalhes ficam para o chat. O backend troca travessões por vírgulas e remove negrito quebrado, mesmo que o modelo erre.

### Os agentes

| Especialista | O que analisa |
| --- | --- |
| Receitas | De onde vem o dinheiro e como variou |
| Despesas | Ritmo do mês, maior pressão e onde dá para ajustar |
| Metas | Progresso, aporte necessário por mês e se o plano cabe no orçamento |
| Investimentos | Concentração, destaques e ativos no negativo, sem recomendar compra ou venda |
| **Resumo** | Recebe os destaques dos quatro acima e escreve a visão geral |

**Fan-in do Resumo:** o pedido do Resumo é dividido em quatro contextos, os quatro especialistas rodam **em paralelo** (`Task.WhenAll`) e o Resumo escreve por cima dos resultados. Se uma área falhar, o Resumo sai assim mesmo e avisa o que ficou de fora.

### Chat com ferramentas

```
pergunta ─► DeepSeek ─┬─► texto ────────────────────────────────► resposta + cartões
                      └─► ferramentas ─► C# executa ─► DeepSeek    (até 4 rodadas)
```

| Ferramenta | O que faz |
| --- | --- |
| `buscar_transacoes` | Lê lançamentos por período, texto, categoria, tipo ou valor (só leitura) |
| `listar_investimentos` | Lê a carteira (só leitura) |
| `propor_lancamento`, `propor_investimento` | Guarda uma proposta de inclusão |
| `propor_correcao`, `propor_exclusao` | Guarda uma proposta de mudança em um registro que existe (o C# confere o id) |

As ferramentas de proposta não gravam nada: o C# confere os campos, devolve um erro ao modelo quando falta algo (para ele perguntar a você) e guarda a proposta para virar um cartão.

## Decisões de engenharia

Toda escolha tem um custo. Estas são as principais, com o motivo e o que perdi em troca:

| Decisão | Por quê | O custo |
| --- | --- | --- |
| **O código calcula, a IA só escreve** | Modelos de linguagem erram contas, e um número errado sobre dinheiro destrói a confiança | Cada análise nova exige programar os fatos que ela vai usar |
| **Mudanças viram propostas** | Um erro da IA não chega ao banco sem alguém ver | Um clique a mais em cada lançamento |
| **Tudo ou nada ao gravar** | Evita um extrato importado pela metade | Um item inválido segura o lote inteiro |
| **Quatro projetos em vez de pastas** | O compilador garante a separação das camadas | Mais arquivos e interfaces do que um projeto pequeno exigiria |
| **`IAppDbContext` em vez de repositórios** | Menos código repetido, porque o EF Core já faz esse papel | A Application conhece o EF Core, embora não conheça o SQLite |
| **SQLite** | Roda sem instalar nada; o banco é um arquivo | Teria de ser trocado para atender muitos usuários |
| **Especialistas em paralelo no Resumo** | Cada um recebe só os dados da sua área, e a espera é menor | Até 5 chamadas no primeiro Resumo; o cache reduz as seguintes |
| **brapi com Yahoo de reserva** | O plano grátis tem limite de pedidos e pode falhar | Dois formatos de resposta para manter |
| **OCR no próprio computador** | A imagem do extrato não sai da máquina | É preciso instalar o Tesseract |
| **Prompts e limites em JSON** | Dá para ajustar a IA sem recompilar | Um valor errado só aparece ao rodar, por isso há validação |
| **Código em inglês, rotas e JSON em português** | O código ficou num idioma só sem quebrar o banco e os dados já salvos | Precisa de conversão entre os dois |
| **Metas no `localStorage`** | Foi o jeito mais simples de começar | Elas se perdem ao trocar de navegador; levar para o banco é o próximo passo |

**Testes.** São 116 no backend e 63 no frontend. Parte deles congela o contrato entre os dois (nomes dos campos do JSON e formato dos dados salvos), para uma refatoração não quebrar o que já existe. Nenhum chama a IA ou outro serviço de verdade.

## Uso de IA no desenvolvimento

Além de ter IA no produto, usei IA para construí-lo: o código foi escrito com ajuda de IA, porém as ideias de produto e as noções de engenharia e arquitetura são de autoria minha.

Por isso os arquivos com lógica começam com um cabeçalho em português que diz o que fazem, quem os usa e, quando ajuda, o fluxo. O objetivo é que eu, ou qualquer pessoa, consiga entender e explicar cada parte sem depender da ferramenta que ajudou a escrevê-la.

## Como rodar

Você precisa do **.NET 10 SDK**, do **Node.js 24** (24.15 ou mais novo) e do `dotnet-ef`:

```bash
dotnet tool install --global dotnet-ef --version "10.0.*"
```

### 1. Chave do DeepSeek (só para a IA)

Gere a chave em platform.deepseek.com e guarde no **user-secrets**, fora do repositório:

```bash
cd backend/src/MyFinance.Api
dotnet user-secrets set "DeepSeek:ApiKey" "sua-chave"
```

Em servidor, use a variável de ambiente `DeepSeek__ApiKey`. Nunca coloque a chave no `configs.json` nem em outro arquivo do projeto. Sem a chave o app funciona normalmente; só as rotas de IA respondem 503.

### 2. Token da brapi (só para as cotações)

Crie uma chave grátis em brapi.dev e guarde também no user-secrets:

```bash
cd backend/src/MyFinance.Api
dotnet user-secrets set "Cotacoes:BrapiToken" "seu-token"
```

Sem o token, as cotações vêm todas do Yahoo Finance. Em servidor, use `Cotacoes__BrapiToken`.

### Tesseract (só para importar imagens e PDFs escaneados)

```bash
sudo apt install tesseract-ocr tesseract-ocr-por
```

O `pdftoppm` (pacote `poppler-utils`), que transforma páginas de PDF em imagem, também é usado. Sem o Tesseract, OFX, CSV, Excel e PDF com texto funcionam normalmente; a importação de imagem responde com o comando acima.

### 3. Backend (http://localhost:5036)

```bash
cd backend/src/MyFinance.Api
dotnet run
```

A API aplica as migrações sozinha ao iniciar (cria o `myfinance.db` na primeira vez e atualiza bancos antigos).

### 4. Frontend (http://localhost:4200), em outro terminal

```bash
cd frontend
npm install
npm start
```

O frontend precisa estar na porta 4200, porque a API só aceita pedidos dessa origem.

### Sem backend e sem chave

Para ver o app só com dados de exemplo e IA simulada, mude para `true` as quatro chaves de [`frontend/src/app/core/sample-mode.ts`](frontend/src/app/core/sample-mode.ts):

```ts
export const USE_SAMPLE_TRANSACTIONS = true; // lançamentos fictícios em vez do banco
export const USE_SAMPLE_INDICATORS = true;   // dólar, Selic etc. fixos em vez das APIs públicas
export const USE_SAMPLE_PORTFOLIO = true;    // carteira fictícia em vez do banco + cotações
export const USE_SIMULATED_AI = true;        // textos gerados no navegador em vez do DeepSeek
```

### Testes

```bash
cd backend && dotnet test
cd frontend && npx ng test --watch=false
```

<details>
<summary><strong>Problemas comuns</strong></summary>

| Sintoma | Causa e solução |
| --- | --- |
| `address already in use` | Uma versão antiga está rodando. Pare com Ctrl + C ou rode `kill $(lsof -t -i :5036)` (ou `:4200`) |
| "A IA não está configurada" (503) | Falta a chave do DeepSeek. Veja o passo 1 e reinicie a API |
| "Não foi possível falar com a API" | O backend não está rodando, ou o site não está na porta 4200 |
| 400 ao criar transação pelo Scalar | JSON inválido, geralmente uma vírgula faltando. Use `type` 1 para receita e 2 para despesa |
| "instale o Tesseract" ao importar imagem | Rode `sudo apt install tesseract-ocr tesseract-ocr-por` |
| "Não reconheci as colunas" no CSV | Renomeie o cabeçalho para Data, Descrição e Valor, ou configure a chave do DeepSeek para a IA identificar as colunas |

</details>

## Configurando a IA sem mexer no código

Dois arquivos na raiz controlam a IA. A API relê os dois quando são salvos, sem reiniciar, e recusa valores inválidos com uma mensagem que diz qual campo está errado.

| Arquivo | O que define |
| --- | --- |
| [`configs.json`](configs.json) | Modelo, temperatura, limite de tokens, timeout, chamadas simultâneas, tempo de cache, número de tópicos e de insights, fan-in do Resumo, tamanho do histórico do chat |
| [`system_prompt.json`](system_prompt.json) | Regras gerais, o foco de cada aba, o formato da análise e do chat, as regras do chat com ferramentas, a leitura de extratos e o mapeamento de colunas |

Mudar o prompt ou o modelo invalida as análises em cache, para não aparecer texto gerado com a configuração antiga. Cada campo está explicado no `_comentarios` do próprio arquivo.

## Limitações e próximos passos

Hoje o MyFinance é feito para **uma pessoa, no próprio computador**: não tem login nem está publicado. Na primeira visita, a aba Metas vem com quatro metas de exemplo, que você pode remover. As análises são informativas e não substituem um profissional.

**Dados**
- [ ] Salvar metas, "Sobre você", análises e conversas no SQLite, para não depender do navegador
- [ ] Editar e excluir transações direto na lista (hoje só pelo chat ou pela API)
- [ ] Usar a renda cadastrada (`/api/income`), que o frontend ainda não lê

**Investimentos**
- [ ] Cadastrar e editar investimentos pela tela (hoje só pela API), com busca de tickers
- [ ] Cripto (CoinGecko)
- [ ] Valor atualizado da renda fixa, calculado pela taxa contratada e pelo histórico do CDI e do IPCA

**IA**
- [ ] Ler imagens com um modelo com visão, como alternativa ao OCR para prints difíceis
- [ ] Importar investimentos a partir da nota de corretagem
- [ ] Conferir se todo número escrito pela IA existe nos fatos calculados e tentar de novo se não existir
- [ ] Encurtar os textos da IA simulada para o novo formato em tópicos
- [ ] Cancelar a chamada da IA quando você sai da aba antes da resposta chegar
- [ ] Testar outros provedores (por exemplo, Claude) atrás da mesma interface `IAiProvider`

**Produto e infraestrutura**
- [ ] Login e dados separados por usuário
- [ ] Aviso de privacidade no app, antes da primeira análise
- [ ] Docker para subir API e frontend juntos
- [ ] CI rodando build e testes a cada push
- [ ] Origem do CORS configurável, para publicar fora do `localhost`
- [ ] Deploy

___________________________
*Desenvolvido por **Cauã de Freitas Barreto** — Junior Software Engineer· [GitHub](https://github.com/caua-barreto) · [LinkedIn](https://www.linkedin.com/in/caua-fbarreto-)*
