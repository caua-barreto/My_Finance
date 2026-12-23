# Arquivos de demonstração

Dados **fictícios**, para experimentar o MyFinance sem usar os seus.

| Arquivo | Para quê |
| --- | --- |
| `extrato-demo.ofx` | Extrato com 4 lançamentos de dezembro de 2026. Importe pela aba Despesas: **Adicionar despesa → Extrato**. O lançamento do Uber de R$ 64,00 repete um dos dados de demonstração, então aparece como "já existe" quando o banco tem esses dados. |

Os prints de `docs/img/` e o vídeo de `docs/video/` são gerados pelos scripts de [`scripts/demo/`](../../scripts/demo/), com estes mesmos dados e a IA simulada:

```bash
cd scripts/demo
npm install
npm run screenshots   # prints
npm run video         # vídeo e GIF
```

Os scripts usam o Chromium instalado no computador. Para usar outro navegador, informe o caminho na variável `CHROMIUM`.
