// =====================================================================
// ARQUIVOS DE CONFIGURAÇÃO DA RAIZ DO REPOSITÓRIO
//
//   configs.json        → modelo, temperatura, limites e cotações
//   system_prompt.json  → texto dos prompts
//
// Os dois são relidos quando mudam, sem reiniciar a API.
//
// ORDEM (quem vem depois vence):
//   arquivos ─► user-secrets (só em desenvolvimento) ─► variáveis de ambiente
// Assim as chaves nunca precisam ficar nos arquivos.
// =====================================================================

namespace MyFinance.Api.Configuration;

public static class ProjectConfigurationFiles
{
    public static void AddProjectConfigurationFiles(this WebApplicationBuilder builder)
    {
        // backend/src/MyFinance.Api → raiz do repositório
        var root = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, "..", "..", ".."));
        builder.Configuration
            .AddJsonFile(Path.Combine(root, "configs.json"), optional: false, reloadOnChange: true)
            .AddJsonFile(Path.Combine(root, "system_prompt.json"), optional: false, reloadOnChange: true);
        if (builder.Environment.IsDevelopment())
            builder.Configuration.AddUserSecrets<Program>(optional: true); // de novo, para a chave vencer os arquivos acima
        builder.Configuration.AddEnvironmentVariables();
    }
}
