# Frontend do MyFinance

Site em Angular 22 (componentes standalone e signals). A visão geral do projeto, a configuração da IA e as rotas da API estão no [README da raiz](../README.md).

## Comandos

```bash
npm install
npm start                     # http://localhost:4200, com a API rodando na porta 5036
npx ng test --watch=false     # testes (Vitest)
npx ng build                  # versão de produção em dist/
```

Para abrir sem a API, mude as chaves de [`src/app/core/sample-mode.ts`](src/app/core/sample-mode.ts) para `true`.

## Pastas

```
src/app/
├── core/       # api.config (endereço da API), persisted-signal (localStorage), sample-mode
├── layout/     # top-bar, footer
├── shared/     # funções de data, moeda e texto
└── features/   # uma pasta por assunto
    ├── overview/  transactions/  goals/  investments/
    └── indicators/  proposals/  statement-import/  ai/
```

Dentro de uma feature, só existem as pastas de que ela precisa:

| Pasta | O que tem |
| --- | --- |
| `pages/` | Telas com rota própria, quando a feature tem mais de uma |
| `components/` | Partes da tela |
| `data/` | Serviços, conversores e dados de exemplo |
| `models/` | Tipos usados pelas telas, em inglês |

## Como um dado chega na tela

```
API ou localStorage ─► *.dto.ts ─► *.mapper.ts ─► *.model.ts ─► componente
  { secao: ... }       campos em    converte       campos em
                       português                   inglês
```

- **`*.dto.ts`**: o formato exato da API e do navegador. Mudar um campo aqui quebra o backend ou os dados já salvos.
- **`*.mapper.ts`**: o único lugar que conhece os dois lados.
- **`*.sample.ts`**: dados fictícios do modo de exemplo.

[`src/app/contract.spec.ts`](src/app/contract.spec.ts) confere os pedidos enviados à API e a leitura de dados salvos no formato antigo. Se ele falhar, o contrato mudou.

Um cuidado: a ordem dos campos do contexto da IA importa. A análise salva guarda esse contexto como texto, e outra ordem faz aparecer "Os dados mudaram" em todas as abas.
