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

O botão **Adicionar despesa** abre uma janela com dois caminhos: **Manual**, em que você preenche descrição, valor, data e categoria, e **Extrato**, que ainda está para ser feito.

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

Cada análise tem um chat com perguntas prontas. No celular, as abas viram uma barra fixa embaixo, como num aplicativo.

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
                     1. CalculadoraDeFatos: o C# faz todas as contas
                                                          │
                     2. Especialista da aba: monta o prompt (system_prompt.json)
                                                          │
                     3. DeepSeek escreve a análise em JSON ◄┘
                                                          │
                     4. Validador: confere o formato, aplica limites, limpa o texto
                                                          │
Angular ◄────────────── análise em tópicos ── 5. cache de 1 hora
```

**Princípios**

- **A IA não faz conta.** Variações, projeção do mês, percentuais e quanto guardar por meta saem do C#, já formatados em pt-BR. O modelo só escreve sobre esses fatos.
- **A IA nunca grava nada sozinha.** Metas sugeridas e, no futuro, lançamentos lidos do extrato só entram depois da sua confirmação.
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
| Testes | xUnit no backend (34 testes) e Vitest no frontend (31 testes) |

## Como rodar

Você precisa do **.NET 10 SDK**, do **Node.js 24** (24.15 ou mais novo) e do `dotnet-ef`:

```bash
dotnet tool install --global dotnet-ef --version "10.0.*"
```

### 1. Chave do DeepSeek (só para a IA)

Gere a chave em platform.deepseek.com e guarde no **user-secrets**, fora do repositório:

```bash
cd MyFinance.API
dotnet user-secrets set "DeepSeek:ApiKey" "sua-chave"
```

Em servidor, use a variável de ambiente `DeepSeek__ApiKey`. Nunca coloque a chave no `configs.json` nem em outro arquivo do projeto. Sem a chave o app funciona normalmente; só as rotas de IA respondem 503.

### 2. Backend (http://localhost:5036)

```bash
cd MyFinance.API
dotnet ef database update   # cria o myfinance.db na primeira vez
dotnet run
```

### 3. Frontend (http://localhost:4200), em outro terminal

```bash
cd myfinance-web
npm install
npm start
```

O frontend precisa estar na porta 4200, porque a API só aceita pedidos dessa origem.

### Sem backend e sem chave

Para ver o app só com dados de exemplo e IA simulada, mude para `true` as três chaves no topo de [`myfinance-web/src/app/dados/exemplo.ts`](myfinance-web/src/app/dados/exemplo.ts):

```ts
export const TRANSACOES_DE_EXEMPLO = true; // lançamentos fictícios em vez do banco
export const INDICADORES_FIXOS = true;     // dólar, Selic etc. fixos em vez das APIs públicas
export const USAR_IA_SIMULADA = true;      // textos gerados no navegador em vez do DeepSeek
```

### Testes

```bash
cd MyFinance.API.Tests && dotnet test
cd myfinance-web && npx ng test --watch=false
```

### Problemas comuns

| Sintoma | Causa e solução |
| --- | --- |
| `address already in use` | Uma versão antiga está rodando. Pare com Ctrl + C ou rode `kill $(lsof -t -i :5036)` (ou `:4200`) |
| "A IA não está configurada" (503) | Falta a chave do DeepSeek. Veja o passo 1 e reinicie a API |
| "Não foi possível falar com a API" | O backend não está rodando, ou o site não está na porta 4200 |
| 400 ao criar transação pelo Scalar | JSON inválido, geralmente uma vírgula faltando. Use `type` 1 para receita e 2 para despesa |

## Configurando a IA sem mexer no código

Dois arquivos na raiz controlam a IA. A API relê os dois quando são salvos, sem reiniciar, e recusa valores inválidos com uma mensagem que diz qual campo está errado.

| Arquivo | O que define |
| --- | --- |
| [`configs.json`](configs.json) | Modelo, temperatura, limite de tokens, timeout, chamadas simultâneas, tempo de cache, número de tópicos e de insights, fan-in do Resumo, tamanho do histórico do chat |
| [`system_prompt.json`](system_prompt.json) | Regras gerais, o foco de cada aba, o formato da análise e o formato do chat |

Mudar o prompt ou o modelo invalida as análises em cache, para não aparecer texto gerado com a configuração antiga. Cada campo está explicado no `_comentarios` do próprio arquivo.

## Rotas da API

Com a API rodando em desenvolvimento, a documentação interativa fica em **http://localhost:5036/scalar**, onde dá para testar cada rota. As requisições feitas ali são reais: gravam no banco e gastam créditos do DeepSeek.

| Método | Rota | O que faz |
| --- | --- | --- |
| GET | `/api/transactions` | Lista as transações |
| POST | `/api/transactions` | Cadastra uma transação (`type`: 1 = receita, 2 = despesa) |
| GET | `/api/investments` | Lista os investimentos |
| POST | `/api/investments/equity` | Cadastra renda variável |
| POST | `/api/investments/fixed-income` | Cadastra renda fixa |
| GET | `/api/income` | Mostra a renda cadastrada |
| POST | `/api/income` | Cadastra uma renda |
| GET | `/api/indicadores` | Dólar (AwesomeAPI), Selic (Banco Central), IPCA e IGP-M (Ipeadata) |
| POST | `/api/ia/analise` | Gera a análise de uma aba |
| POST | `/api/ia/conversa` | Responde uma pergunta no chat de uma aba |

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
| Transações (inclusive as lançadas pelo botão Adicionar) | Banco SQLite (`MyFinance.API/myfinance.db`) |
| Metas, "Sobre você", análises e conversas | `localStorage` do navegador |
| Investimentos | Dados de exemplo no frontend |

O que fica no `localStorage` sobrevive a fechar o site, mas se perde ao limpar os dados do navegador ou ao trocar de navegador ou de dispositivo.

**Privacidade:** para gerar as análises, um resumo das suas finanças é enviado ao DeepSeek, que tem servidores na China. A API não grava em log os contextos, as perguntas nem as respostas.

## Estrutura

```
MyFinance/
├── configs.json               # configuração da IA
├── system_prompt.json         # prompts da IA
├── docs/img/                  # prints usados neste README
├── MyFinance.API/             # backend
│   ├── Data/                  # conexão com o banco (AppDbContext)
│   ├── Dtos/                  # dados que a API recebe
│   ├── Endpoints/             # rotas e documentação do Scalar
│   ├── Features/              # modelos e indicadores econômicos
│   ├── Ia/                    # agentes de IA
│   │   ├── Fatos/             # cálculos feitos em C#
│   │   ├── Especialistas/     # um prompt por aba
│   │   ├── Provedores/        # DeepSeek (trocar de provedor fica isolado aqui)
│   │   ├── AnalistaIA.cs      # orquestra cache, fan-in e novas tentativas
│   │   └── ValidadorDeAnalise.cs
│   └── Migrations/            # histórico do banco
├── MyFinance.API.Tests/       # testes do backend
└── myfinance-web/             # frontend
    └── src/
        ├── styles.css         # tokens de cor, forma e movimento
        └── app/
            ├── components/    # páginas, barra do topo, transações
            ├── dados/         # serviços de dados e dados de exemplo
            └── ia/            # bloco de análise, chat, texto da IA e serviço
```

## O que falta fazer

### Já feito

- [x] Visual claro e responsivo nas cinco abas, com transições suaves
- [x] Transações lidas e gravadas no banco
- [x] Indicadores econômicos de APIs públicas
- [x] Cinco especialistas de IA com DeepSeek, fan-in no Resumo, cache e deduplicação
- [x] Chat dentro de cada análise
- [x] Configuração e prompts da IA em arquivos JSON, com validação
- [x] Documentação da API no Scalar
- [x] Testes no backend e no frontend

### Próximos passos

**Dados**
- [ ] Salvar metas, "Sobre você", análises e conversas no SQLite, para não depender do navegador
- [ ] Editar e excluir transações (hoje a API só lista e cria)
- [ ] Ligar a aba Investimentos às rotas `/api/investments`, que já existem, em vez dos dados de exemplo
- [ ] Usar a renda cadastrada (`/api/income`), que o frontend ainda não lê
- [ ] Importar arquivos CSV e OFX

**Investimentos**
- [ ] Cotação atual de ações e FIIs por uma API externa (por exemplo, brapi), com cache
- [ ] Valor atualizado da renda fixa, calculado pela taxa contratada e pelo histórico do CDI e do IPCA

**IA**
- [ ] **Extrato:** um agente lê o extrato, propõe os lançamentos e só grava depois da sua revisão
- [ ] Conferir se todo número escrito pela IA existe nos fatos calculados e tentar de novo se não existir
- [ ] Chat com ferramentas de leitura (buscar transações por período, categoria ou texto)
- [ ] Encurtar os textos da IA simulada para o novo formato em tópicos
- [ ] Cancelar a chamada da IA quando você sai da aba antes da resposta chegar
- [ ] Testar outros provedores (por exemplo, Claude) atrás da mesma interface `IProvedorIA`

**Produto e infraestrutura**
- [ ] Login e dados separados por usuário
- [ ] Aviso de privacidade no app, antes da primeira análise
- [ ] Docker para subir API e frontend juntos
- [ ] CI rodando build e testes a cada push
- [ ] Origem do CORS configurável, para publicar fora do `localhost`
- [ ] Deploy

___________________________
*Desenvolvido por **Cauã de Freitas Barreto** — Junior Software Engineer· [GitHub](https://github.com/caua-barreto) · [LinkedIn](https://www.linkedin.com/in/caua-fbarreto-)*
