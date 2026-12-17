using System.Globalization;
using MyFinance.API.Dtos;

namespace MyFinance.API.Features;

public class Indicators(HttpClient http) // o HttpClient é entregue pelo ASP.NET
{

    // definindo as rotas
    private const string ROTA_DOLAR = "https://economia.awesomeapi.com.br/last/USD-BRL";

    // meta da Selic (% ao ano), Banco Central
    private const string ROTA_SELIC = "https://api.bcb.gov.br/dados/serie/bcdata.sgs.432/dados/ultimos/1?formato=json";

    // variação do mês (%), Ipeadata
    private const string ROTA_IPCA = "https://www.ipeadata.gov.br/api/odata4/ValoresSerie(SERCODIGO='PRECOS12_IPCAG12')";
    private const string ROTA_IGPM = "https://www.ipeadata.gov.br/api/odata4/ValoresSerie(SERCODIGO='IGP12_IGPMG12')";


    public async Task<IndicatorsResponse> BuscarAsync()
    {
        // inicia as quatro buscas sem esperar uma pela outra
        var dolar = BuscarDolarAsync();
        var selic = BuscarSelicAsync();
        var ipca = BuscarIpeaAsync(ROTA_IPCA);
        var igpm = BuscarIpeaAsync(ROTA_IGPM);

        // espera todas terminarem
        await Task.WhenAll(dolar, selic, ipca, igpm);

        // aqui as tarefas já terminaram, o await só pega o resultado
        return new(await dolar, await selic, await ipca, await igpm);
    }

    private async Task<decimal> BuscarDolarAsync()
    {
        var resposta = await http.GetFromJsonAsync<RespostaDolar>(ROTA_DOLAR);
        return decimal.Parse(resposta!.Usdbrl.Bid, CultureInfo.InvariantCulture);
    }

    private async Task<decimal> BuscarSelicAsync()
    {
        var resposta = await http.GetFromJsonAsync<List<ItemBcb>>(ROTA_SELIC);
        return decimal.Parse(resposta![0].Valor, CultureInfo.InvariantCulture);
    }

    private async Task<decimal> BuscarIpeaAsync(string rota)
    {
        var resposta = await http.GetFromJsonAsync<RespostaIpea>(rota);
        return resposta!.Value.Last(item => item.ValValor != null).ValValor!.Value; // o mais recente
    }

    // formato das respostas das APIs externas
    private record CotacaoDolar(string Bid);
    private record RespostaDolar(CotacaoDolar Usdbrl);
    private record ItemBcb(string Valor);
    private record ItemIpea(decimal? ValValor);
    private record RespostaIpea(List<ItemIpea> Value);
}
