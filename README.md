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
  <img src="docs/img/resumo.png" alt="Aba Resumo: indicadores econômicos, análise do mês em tópicos e cartões de destaque" width="900">
</p>

## Sumário

- [A ideia](#a-ideia)
- [As telas](#as-telas)
- [Como a IA funciona](#como-a-ia-funciona)
- [Tecnologias](#tecnologias)
- [Como rodar](#como-rodar)
- [Configurando a IA sem mexer no código](#configurando-a-ia-sem-mexer-no-código)
- [Rotas da API](#rotas-da-api)
- [Onde os dados ficam](#onde-os-dados-ficam)
- [Estrutura](#estrutura)
- [O que falta fazer](#o-que-falta-fazer)

## A ideia

O MyFinance não é um app de banco nem uma planilha com gráficos. O centro de cada tela é um **bloco de análise escrito por IA**: alguns tópicos curtos com o que mudou, o que pesa e onde dá para agir. Quando você quer mais detalhe, pergunta no chat que fica dentro do próprio bloco.

É um projeto de estudo de desenvolvimento fullstack com **C#/.NET** e **Angular**, feito para aprender a integrar agentes de IA num produto real, com cuidado para a IA não inventar números.

## As telas

> Os prints usam os **dados de exemplo** e a **IA simulada** do próprio projeto. Nenhum dado real aparece aqui.

### Resumo

Indicadores econômicos no topo (dólar, Selic, IPCA, IGP-M), a análise geral do mês e cartões curtos de destaque. A análise do Resumo junta o que os outros quatro especialistas encontraram (veja [fan-in](#como-a-ia-funciona)).

### Receitas e Despesas

O total do período, filtros por mês e categoria, a análise da IA, o gráfico por categoria (barras ou pizza, em R$ ou %) e a lista de lançamentos com busca.

<p align="center">
  <img src="docs/img/despesas.png" alt="Aba Despesas: total do mês, análise da IA, gráfico por categoria e tabela de lançamentos" width="900">
</p>

O botão **Adicionar despesa** abre uma janela com dois caminhos:

- **Manual:** você preenche descrição, valor, data e categoria.
- **Extrato:** você envia um OFX, CSV, Excel (.xlsx), PDF ou imagem. Os lançamentos aparecem numa tabela de revisão, com a categoria sugerida e os que já existem no banco desmarcados. Você ajusta o que quiser e clica em **Adicionar N lançamentos**.

<p align="center">
  <img src="docs/img/nova-despesa.png" alt="Janela para adicionar despesa, com as opções Manual e Extrato" width="480">
</p>

### Metas

Um campo **Sobre você** para contar seu momento de vida, a análise das metas, **metas sugeridas pela IA** (que só são criadas se você clicar em Adicionar) e os cartões de cada meta, com progresso, quanto guardar por mês, Guardar valor e Remover.

<p align="center">
  <img src="docs/img/metas.png" alt="Aba Metas: campo Sobre você, análise, meta sugerida e cartões de metas" width="900">
</p>

### Investimentos

O patrimônio investido, a alocação por classe (clique numa classe para filtrar), a análise da carteira e a lista de ativos com a rentabilidade de cada um.

<p align="center">
  <img src="docs/img/investimentos.png" alt="Aba Investimentos: patrimônio, alocação por classe, análise da carteira e lista de ativos" width="900">
</p>

### Chat e celular

Cada análise tem um chat com perguntas prontas. O chat também **corrige e adiciona dados**: diga "gastei 45 no iFood ontem" ou "o PETR4 são 400 cotas" e a IA consulta o banco e responde com um cartão para você confirmar ou descartar. Nada é gravado sem o seu clique.

No celular, as abas viram uma barra fixa embaixo, como num aplicativo.

<table>
  <tr>
    <td width="68%"><img src="docs/img/chat.png" alt="Chat dentro do bloco de análise: pergunta e resposta da IA"></td>
    <td width="32%"><img src="docs/img/celular.png" alt="Aba Resumo no celular, com a barra de abas embaixo"></td>
  </tr>
</table>

## Como a IA funciona

```
Angular ── POST /api/ia/analise { secao, contexto } ──► ASP.NET
                                                          │
                     1. FactSheetBuilder: o C# faz todas as contas
                                                          │
                     2. SpecialistPrompts: monta o prompt da aba (system_prompt.json)
                                                          │
                     3. DeepSeek escreve a análise em JSON ◄┘
                                                          │
                     4. AnalysisValidator: confere o formato, aplica limites, limpa o texto
                                                          │
Angular ◄────────────── análise em tópicos ── 5. cache de 1 hora
```

**Princípios**

- **A IA não faz conta.** Variações, projeção do mês, percentuais e quanto guardar por meta saem do C#, já formatados em pt-BR. O modelo só escreve sobre esses fatos.
- **A IA nunca grava nada sozinha.** Metas sugeridas só entram com o seu clique. Mudanças pedidas no chat e lançamentos lidos de um extrato viram **propostas**: só depois da sua confirmação a tela as envia para `POST /api/propostas/aplicar`, que valida e grava o lote inteiro numa transação do banco (ou nada, se algo estiver errado).
- **Texto curto e limpo.** De 3 a 5 tópicos, com 1 ou 2 números cada. Detalhes ficam para o chat. O backend troca travessões por vírgulas e remove negrito quebrado, mesmo que o modelo erre.

**Os agentes**

| Especialista | O que analisa |
| --- | --- |
| Receitas | De onde vem o dinheiro e como variou |
| Despesas | Ritmo do mês, maior pressão e onde dá para ajustar |
| Metas | Progresso, aporte necessário por mês e se o plano cabe no orçamento |
| Investimentos | Concentração, destaques e ativos no negativo, sem recomendar compra ou venda |
| **Resumo** | Recebe os destaques dos quatro acima e escreve a visão geral |

**Fan-in do Resumo:** o pedido do Resumo é dividido em quatro contextos, os quatro especialistas rodam **em paralelo** (`Task.WhenAll`) e o Resumo escreve por cima dos resultados. Se uma área falhar, o Resumo sai assim mesmo e avisa o que ficou de fora.

**Chat com ferramentas**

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

**Importação de extratos**

| Formato | Como é lido | Vai para a IA? |
| --- | --- | --- |
| OFX | Leitor próprio, resultado exato | Não |
| CSV, Excel (.xlsx) | Colunas reconhecidas pelo nome (data, descrição, valor ou entrada/saída) | Só o cabeçalho e 3 linhas, se as colunas não forem reconhecidas |
| PDF com texto | PdfPig extrai o texto de cada página | Sim, o texto de cada página |
| Imagem ou PDF escaneado | OCR local com Tesseract (a imagem não sai do computador) | Sim, o texto reconhecido |

Cada lançamento recebe uma **impressão** (data + valor + descrição normalizada). Importar o mesmo extrato de novo, ou um lançamento com o mesmo valor a até 1 dia de distância de outro, chega marcado como "já existe". A categoria vem do seu histórico (a mesma descrição já categorizada antes), de regras por palavra-chave ou fica "Outros". O arquivo é lido da memória e descartado; o log registra só o formato e a quantidade.

**Custo e concorrência**

- Análises iguais são servidas do **cache**. Se as quatro abas já foram abertas, o Resumo custa 1 chamada em vez de 5.
- Pedidos iguais feitos **ao mesmo tempo** viram uma única chamada ao modelo.
- No máximo **3 chamadas** ao DeepSeek rodam ao mesmo tempo; as outras esperam a vez.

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

### Problemas comuns

| Sintoma | Causa e solução |
| --- | --- |
| `address already in use` | Uma versão antiga está rodando. Pare com Ctrl + C ou rode `kill $(lsof -t -i :5036)` (ou `:4200`) |
| "A IA não está configurada" (503) | Falta a chave do DeepSeek. Veja o passo 1 e reinicie a API |
| "Não foi possível falar com a API" | O backend não está rodando, ou o site não está na porta 4200 |
| 400 ao criar transação pelo Scalar | JSON inválido, geralmente uma vírgula faltando. Use `type` 1 para receita e 2 para despesa |
| "instale o Tesseract" ao importar imagem | Rode `sudo apt install tesseract-ocr tesseract-ocr-por` |
| "Não reconheci as colunas" no CSV | Renomeie o cabeçalho para Data, Descrição e Valor, ou configure a chave do DeepSeek para a IA identificar as colunas |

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

## Estrutura

```
MyFinance/
├── configs.json                    # configuração da IA e das cotações
├── system_prompt.json              # prompts da IA
├── docs/                           # prints deste README e arquivo de demonstração
├── scripts/demo/                   # gera os prints com dados fictícios
├── backend/
│   ├── MyFinance.sln
│   ├── src/
│   │   ├── MyFinance.Domain/          # o que o sistema é: transações, investimentos, rendas
│   │   ├── MyFinance.Application/     # o que o sistema faz: casos de uso, DTOs e interfaces
│   │   ├── MyFinance.Infrastructure/  # como ele fala com o mundo: banco, DeepSeek, brapi, OCR
│   │   └── MyFinance.Api/             # por onde se entra: rotas HTTP e Program.cs
│   └── tests/MyFinance.Tests/
└── frontend/src/
    ├── styles.css                  # tokens de cor, forma e movimento
    └── app/
        ├── core/                   # endereço da API, dados salvos no navegador, modo de exemplo
        ├── layout/                 # barra do topo e rodapé
        ├── shared/                 # funções de data, moeda e texto
        └── features/               # uma pasta por assunto
```

### As camadas do backend

Cada camada é um projeto separado, e uma só enxerga as que estão nas setas. Se a Application tentar usar uma classe da Infrastructure, por exemplo, o projeto não compila.

```
        Api ──────────► Application ──────────► Domain
         │                   ▲
         └─► Infrastructure ─┘
```

| Camada | O que mora aqui | O que não pode ter |
| --- | --- | --- |
| **Domain** | Entidades e regras que não dependem de nada (`Transaction`, `Investment`, `TransactionFingerprint`) | Banco, HTTP, JSON |
| **Application** | Uma pasta por assunto, com os serviços e uma pasta `Dtos/`. As interfaces dizem do que ela precisa (`IAppDbContext`, `IAiProvider`, `IQuoteSource`) | SQLite, chamadas HTTP, leitores de Excel e PDF |
| **Infrastructure** | Quem cumpre essas interfaces: `Data/` (EF Core e migrations), `Ai/`, `Quotes/`, `Indicators/`, `StatementImport/` | Regras de negócio |
| **Api** | `Endpoints/`, com um arquivo por assunto. Recebe o pedido, chama o serviço e devolve a resposta | Consultas ao banco e regras |

### As features

Backend e frontend usam os mesmos nomes:

| Assunto | Backend (`Application/`) | Frontend (`features/`) |
| --- | --- | --- |
| Resumo | | `overview` |
| Receitas e despesas | `Transactions`, `Incomes` | `transactions` |
| Metas | | `goals` (salvas no navegador) |
| Investimentos e cotações | `Investments`, `Portfolio`, `Quotes` | `investments` |
| Indicadores econômicos | `Indicators` | `indicators` |
| Propostas de mudança | `Proposals` | `proposals` |
| Importação de extratos | `StatementImport` | `statement-import` |
| Análises e chat | `Ai` | `ai` |

### Código em inglês, contrato em português

O código está em inglês e os comentários em português. Rotas, campos do JSON, `configs.json`, colunas do banco e dados salvos no navegador continuam com os nomes em português, para nada que já existe parar de funcionar. A tradução acontece em poucos lugares:

- **Backend:** `[JsonPropertyName("secao")]` nos DTOs, `[ConfigurationKeyName("Modelo")]` nas opções e `HasColumnName("Origem")` no mapeamento do banco.
- **Frontend:** os arquivos `*.dto.ts` têm os campos como a API manda, e os `*.mapper.ts` convertem para os modelos em inglês.

Cada arquivo com lógica começa com um cabeçalho que diz o que ele faz, quem o usa e, quando ajuda, o fluxo e uma legenda dos termos.

## O que falta fazer

### Já feito

- [x] Visual claro e responsivo nas cinco abas, com transições suaves
- [x] Transações lidas e gravadas no banco
- [x] Indicadores econômicos de APIs públicas
- [x] Cotações de ações, FIIs, ETFs, ativos dos EUA e moedas (brapi + Yahoo), com cache e troca automática de fonte
- [x] Aba Investimentos lendo a carteira do banco
- [x] Cinco especialistas de IA com DeepSeek, fan-in no Resumo, cache e deduplicação
- [x] Chat dentro de cada análise, que busca no banco e propõe inclusões, correções e exclusões com cartões de confirmação
- [x] Importação de OFX, CSV, Excel, PDF e imagem, com tabela de revisão e detecção de duplicados
- [x] Corrigir e excluir transações e investimentos pela API
- [x] Configuração e prompts da IA em arquivos JSON, com validação
- [x] Documentação da API no Scalar
- [x] Testes no backend e no frontend

### Próximos passos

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
