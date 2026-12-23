<p align="center">
  <img src="myfinance.svg" alt="Logo do MyFinance" width="72" height="72">
</p>

<h1 align="center">MyFinance</h1>

<p align="center">
  <strong>E se agentes de IA pudessem analisar suas finanças?</strong><br>
  Você registra receitas, despesas, metas e investimentos. A IA lê os números e diz o que importa.
</p>

<p align="center">
  <img alt="Angular 22" src="https://img.shields.io/badge/Angular-22-1f7a4c">
  <img alt=".NET 10" src="https://img.shields.io/badge/.NET-10-1f7a4c">
  <img alt="SQLite" src="https://img.shields.io/badge/SQLite-EF%20Core-1f7a4c">
  <img alt="DeepSeek" src="https://img.shields.io/badge/IA-DeepSeek-1f7a4c">
  <img alt="Status" src="https://img.shields.io/badge/status-em%20desenvolvimento-a9dcbd">
</p>

<p align="center">
  <a href="docs/video/demo.mp4"><img src="docs/video/demo.gif" alt="Demonstração: registrar um gasto pelo chat, confirmar e importar um extrato" width="900"></a>
</p>

<p align="center">
  <a href="docs/video/demo.mp4"><strong>▶ Assistir ao vídeo completo (1 min)</strong></a><br>
  <sub>O vídeo e os prints usam dados fictícios e a IA simulada do projeto.</sub>
</p>

## Sumário

- [Sobre o projeto](#sobre-o-projeto)
- [Funcionalidades](#funcionalidades)
- [Tecnologias](#tecnologias)
- [Arquitetura](#arquitetura)
- [Backend](#backend)
- [Frontend](#frontend)
- [Como a IA funciona](#como-a-ia-funciona)
- [Decisões de engenharia](#decisões-de-engenharia)
- [Uso de IA no desenvolvimento](#uso-de-ia-no-desenvolvimento)
- [Como rodar](#como-rodar)
- [Configurando a IA sem mexer no código](#configurando-a-ia-sem-mexer-no-código)
- [Rotas da API](#rotas-da-api)
- [Onde os dados ficam](#onde-os-dados-ficam)
- [Limitações e próximos passos](#limitações-e-próximos-passos)

## Sobre o projeto

Este é o meu **primeiro projeto fullstack com IA**. Eu queria aprender a colocar agentes de IA dentro de um produto de verdade: com banco de dados, serviços externos que falham, custo por chamada e números que não podem ser inventados.

O MyFinance não é um app de banco nem uma planilha com gráficos. O centro de cada tela é um **bloco de análise escrito por IA**, com poucos tópicos sobre o que mudou, o que pesa e onde dá para agir. Para saber mais, você pergunta no chat que fica dentro do próprio bloco.

Duas regras guiam o sistema inteiro:

1. **A IA não faz conta.** O código calcula tudo e entrega os números prontos. A IA só escreve sobre eles.
2. **A IA não grava nada sozinha.** Ela propõe, e você confirma.

## Funcionalidades

### Resumo do mês

Indicadores econômicos no topo (dólar, Selic, IPCA e IGP-M), a análise geral do mês e cartões curtos de destaque.

<p align="center">
  <img src="docs/img/resumo.png" alt="Aba Resumo: indicadores econômicos, análise do mês em tópicos e cartões de destaque" width="900">
</p>

### Receitas e despesas

Total do período, filtros por mês e categoria, análise da IA, gráfico em barras ou pizza e a lista de lançamentos com busca. Clicar numa categoria do gráfico filtra a lista.

<p align="center">
  <img src="docs/img/despesas.png" alt="Aba Despesas: total do mês, análise da IA, gráfico por categoria e tabela de lançamentos" width="900">
</p>

### Chat que registra lançamentos

Diga "gastei 45 no iFood ontem" e a IA prepara o lançamento num cartão. Ele só vai para o banco quando você confirma. O chat também responde perguntas e propõe correções e exclusões.

<p align="center">
  <img src="docs/img/chat-propostas.png" alt="Chat com dois cartões de lançamento esperando confirmação" width="760">
</p>

### Importação de extratos

Envie um OFX, CSV, Excel, PDF ou imagem. Os lançamentos aparecem numa tabela de revisão, com a categoria sugerida e os que já existem desmarcados.

<p align="center">
  <img src="docs/img/importacao.png" alt="Revisão de um extrato OFX, com um lançamento repetido desmarcado" width="760">
</p>

### Metas

Você conta seu momento de vida, e a IA analisa e sugere metas. Cada meta mostra o progresso e quanto guardar por mês.

<p align="center">
  <img src="docs/img/metas.png" alt="Aba Metas: campo Sobre você, análise, meta sugerida e cartões de metas" width="900">
</p>

### Investimentos

Patrimônio, alocação por classe, análise da carteira e o rendimento de cada ativo pelo preço atual.

<p align="center">
  <img src="docs/img/investimentos.png" alt="Aba Investimentos: patrimônio, alocação por classe, análise da carteira e lista de ativos" width="900">
</p>

### No celular

As abas viram uma barra fixa embaixo, como num aplicativo.

<p align="center">
  <img src="docs/img/celular.png" alt="Aba Resumo no celular, com a barra de abas embaixo" width="300">
</p>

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

## Arquitetura

O frontend e o backend são projetos separados, que conversam por uma API HTTP em JSON.

```
┌──────────────────┐        ┌───────────────────────────────┐        ┌──────────────────────────┐
│ frontend/        │  HTTP  │ backend/                      │  HTTP  │ DeepSeek (IA)            │
│ Angular          │ ─────► │ ASP.NET Core                  │ ─────► │ brapi e Yahoo (cotações) │
│                  │  JSON  │ Api · Application             │        │ AwesomeAPI (dólar)       │
│ metas e conversas│ ◄───── │ Domain · Infrastructure       │        │ Banco Central (índices)  │
│ no localStorage  │        │        │                      │        └──────────────────────────┘
└──────────────────┘        │        ▼                      │
                            │ SQLite        Tesseract (OCR) │
                            └───────────────────────────────┘
```

O site nunca fala direto com a IA nem com as cotações. As chaves ficam só no backend.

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

### O caminho de um pedido

O que acontece quando você confirma um cartão do chat:

```
ProposalCard        você clica em Confirmar
   ▼
AnalysisBlock       marca o cartão como "salvando"
   ▼
ProposalsService    POST /api/propostas/aplicar
   ▼  ───────────── rede ─────────────
ProposalEndpoints   Api: recebe o pedido
   ▼
ProposalApplier     Application: valida tudo; um erro cancela o lote inteiro
   ▼
AppDbContext        Infrastructure: grava no SQLite numa transação só
   ▼  ───────────── rede ─────────────
TransactionsService atualiza o signal, e as telas se redesenham sozinhas
```

## Backend

O backend segue a **Clean Architecture**: quatro projetos, em que cada um só enxerga os das setas. Se a Application tentar usar uma classe da Infrastructure, o código não compila.

```
        Api ──────────► Application ──────────► Domain
         │                   ▲
         └─► Infrastructure ─┘
```

| Camada | O que mora aqui | O que não pode ter |
| --- | --- | --- |
| **Domain** | Entidades e regras puras (`Transaction`, `Investment`, `TransactionFingerprint`) | Banco, HTTP, JSON |
| **Application** | Uma pasta por assunto, com serviços, `Dtos/` e as interfaces do que ela precisa (`IAiProvider`, `IQuoteSource`) | SQLite, chamadas HTTP, leitores de Excel e PDF |
| **Infrastructure** | As classes que cumprem essas interfaces (`DeepSeekProvider`, `BrapiQuoteSource`, `AppDbContext`) | Regras de negócio |
| **Api** | `Endpoints/`, um arquivo por assunto: recebe, chama o serviço e responde | Consultas ao banco e regras |

### Features

| Pasta em `Application/` | O que faz |
| --- | --- |
| `Transactions`, `Incomes`, `Investments` | Cadastro de cada assunto |
| `Quotes` | Preço atual, com cache e fonte reserva |
| `Portfolio` | Junta investimentos e preços e calcula o rendimento |
| `Indicators` | Dólar, Selic, IPCA e IGP-M |
| `StatementImport` | Lê extratos e devolve propostas |
| `Proposals` | Valida e grava o que você confirmou |
| `Ai` | Análises, chat, cálculos e prompts |

### Serviços externos

| Serviço | Para quê | Se falhar |
| --- | --- | --- |
| DeepSeek | Análises, chat e leitura de PDF e imagens | A tela mostra o erro; o resto do app continua |
| brapi | Preço e classe dos ativos da B3 | Usa o Yahoo |
| Yahoo Finance | Reserva da brapi, ativos dos EUA e moedas | Usa o último preço (até 7 dias), marcado como antigo |
| AwesomeAPI e Banco Central | Dólar, Selic, IPCA e IGP-M | Usa o último valor válido; um não derruba os outros |

### Importação de extratos

| Formato | Como é lido | Vai para a IA? |
| --- | --- | --- |
| OFX | Leitor próprio, resultado exato | Não |
| CSV, Excel (.xlsx) | Colunas reconhecidas pelo nome (data, descrição, valor ou entrada/saída) | Só o cabeçalho e 3 linhas, se as colunas não forem reconhecidas |
| PDF com texto | PdfPig extrai o texto de cada página | Sim, o texto de cada página |
| Imagem ou PDF escaneado | OCR local com Tesseract (a imagem não sai do computador) | Sim, o texto reconhecido |

Cada lançamento recebe uma **impressão** (data + valor + descrição normalizada). Importar o mesmo extrato de novo, ou um lançamento com o mesmo valor a até 1 dia de distância de outro, chega marcado como "já existe". A categoria vem do seu histórico (a mesma descrição já categorizada antes), de regras por palavra-chave ou fica "Outros". O arquivo é lido da memória e descartado; o log registra só o formato e a quantidade.

## Frontend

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

```
Angular ── POST /api/ia/analise { secao, contexto } ──► ASP.NET
                                                          │
                     1. FactSheetBuilder: calcula variações, projeção e percentuais
                                                          │
                     2. SpecialistPrompts: monta o prompt da aba (system_prompt.json)
                                                          │
                     3. DeepSeek escreve a análise em JSON ◄┘
                                                          │
                     4. AnalysisValidator: confere o formato, aplica limites, limpa o texto
                                                          │
Angular ◄────────────── análise em tópicos ── 5. cache de 1 hora
```

### Princípios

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

### Custo e concorrência

- Análises iguais são servidas do **cache**. Se as quatro abas já foram abertas, o Resumo custa 1 chamada em vez de 5.
- Pedidos iguais feitos **ao mesmo tempo** viram uma única chamada ao modelo.
- No máximo **3 chamadas** ao DeepSeek rodam ao mesmo tempo; as outras esperam a vez.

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

Além de ter IA no produto, usei IA para construí-lo: o código foi escrito com a ajuda do **Claude Code**, inclusive na reorganização para a arquitetura atual, nos testes e nesta documentação.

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

## Rotas da API

Com a API rodando em desenvolvimento, a documentação interativa fica em **http://localhost:5036/scalar**, onde dá para testar cada rota. As requisições feitas ali são reais: gravam no banco e gastam créditos do DeepSeek.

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

## Onde os dados ficam

| Dado | Onde |
| --- | --- |
| Transações (manuais, do chat e importadas, com a coluna `Origem` dizendo de onde vieram) | Banco SQLite (`backend/src/MyFinance.Api/myfinance.db`) |
| Metas, "Sobre você", análises e conversas (com o estado de cada cartão de proposta) | `localStorage` do navegador |
| Investimentos | Banco SQLite; o preço atual vem da brapi ou do Yahoo e fica 30 min em memória |

O que fica no `localStorage` sobrevive a fechar o site, mas se perde ao limpar os dados do navegador ou ao trocar de navegador ou de dispositivo.

**Privacidade:** para gerar as análises, um resumo das suas finanças é enviado ao DeepSeek, que tem servidores na China. No chat, os lançamentos que a IA busca também vão para o modelo. Na importação, OFX, CSV e Excel ficam no seu computador; de PDF e imagens, só o texto vai para o DeepSeek (a imagem passa por OCR local antes). A API não grava em log os contextos, as perguntas, as respostas nem o conteúdo dos arquivos.

## Limitações e próximos passos

Hoje o MyFinance é feito para **uma pessoa, no próprio computador**: não tem login nem está publicado. As análises são informativas e não substituem um profissional.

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
