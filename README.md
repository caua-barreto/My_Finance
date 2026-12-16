# MyFinance ( IA analisando suas Finanças )

Aplicação web para controle de finanças pessoais e investimentos.

É um projeto de estudo de desenvolvimento fullstack com **C#/.NET** e **Angular**. A ideia é primeiro ter o núcleo funcionando com dados manuais e só depois adicionar agentes de IA.

**Status:** backend simples funcionando; frontend criado, ainda sem telas próprias.

## Tecnologias

| Camada | Tecnologia |
| --- | --- |
| Frontend | Angular 22 (TypeScript) |
| Backend | ASP.NET Core Minimal API (.NET 10) |
| Banco de dados | SQLite com Entity Framework Core |
| IA (planejado) | Python, FastAPI e LangChain |

## O que já foi feito

- [x] Modelos de transação, renda e investimentos (renda variável e renda fixa)
- [x] Banco SQLite criado com migrations
- [x] Rotas para listar e cadastrar dados
- [x] Documentação da API com OpenAPI
- [x] CORS liberado para o Angular
- [x] Projeto Angular criado

## Como rodar

Você precisa do **.NET 10 SDK**, do **Node.js 24** (24.15 ou mais novo) e do `dotnet-ef`:

```bash
dotnet tool install --global dotnet-ef --version "10.0.*"
```

**Backend** (http://localhost:5036):

```bash
cd MyFinance.API
dotnet ef database update   # cria o myfinance.db
dotnet run
```

**Frontend** (http://localhost:4200), em outro terminal:

```bash
cd myfinance-web
npm install
npm start
```

## Rotas da API

| Método | Rota | O que faz |
| --- | --- | --- |
| GET | `/api/transactions` | Lista as transações |
| POST | `/api/transactions` | Cadastra uma transação |
| GET | `/api/investments` | Lista os investimentos |
| POST | `/api/investments/equity` | Cadastra renda variável |
| POST | `/api/investments/fixed-income` | Cadastra renda fixa |
| GET | `/api/income` | Mostra a renda cadastrada |
| POST | `/api/income` | Cadastra uma renda |

Com a API rodando em desenvolvimento, a descrição completa fica em http://localhost:5036/openapi/v1.json.

## Estrutura

```
MyFinance/
├── MyFinance.API/       # backend
│   ├── Data/            # conexão com o banco (AppDbContext)
│   ├── Dtos/            # dados que a API recebe
│   ├── Endpoints/       # rotas
│   ├── Features/        # modelos
│   └── Migrations/      # histórico do banco
└── myfinance-web/       # frontend
```

## Próximos passos

1. **Fechar o núcleo:** dashboard em Angular com formulário de lançamentos e filtros por mês, e cotações de ativos por uma API externa.
2. **Facilitar os lançamentos:** importar prints de extrato com IA, com revisão antes de salvar, e arquivos CSV/OFX.
3. **Analisar os gastos:** relatórios financeiros gerados por IA.
4. **Acompanhar metas:** comparar os objetivos declarados com os gastos reais.

___________________________
*Desenvolvido por **Cauã de Freitas Barreto** — Junior Software Engineer· [GitHub](https://github.com/caua-barreto) · [LinkedIn](https://www.linkedin.com/in/caua-fbarreto-)*
