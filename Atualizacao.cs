using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;

namespace ReceptorAudioAcessivel;

// Verificação de atualização automática, versão 0.1.13.
// Ao abrir, o programa olha no GitHub se saiu uma versão nova
// do repositório público alex-j-oliveira/ReceptorAudioAcessivel.
// Se tiver, pergunta ao usuário antes de baixar qualquer coisa.
// Sem internet, ou se der qualquer erro, o programa só abre
// normal, sem avisar nada. Nada é baixado sem o usuário aceitar.
public sealed class ReleaseInfo
{
    public required string Tag { get; init; }
    public required string DownloadUrl { get; init; }
}

public static class Atualizacao
{
    private const string Owner = "alex-j-oliveira";
    private const string Repo = "ReceptorAudioAcessivel";
    private const string ApiLatest = "https://api.github.com/repos/alex-j-oliveira/ReceptorAudioAcessivel/releases/latest";
    private const string LatestPage = "https://github.com/alex-j-oliveira/ReceptorAudioAcessivel/releases/latest";
    private const string UserAgent = "ReceptorAudioAcessivel";

    // Versão do programa em execução, do <Version> do .csproj.
    public static Version VersaoAtual()
    {
        return Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0, 0);
    }

    // "v0.1.14" vira 0.1.14. Devolve null se a tag não é uma versão.
    public static Version? VersaoDaTag(string tag)
    {
        string texto = tag.Trim().TrimStart('v', 'V');
        return Version.TryParse(texto, out Version? versao) ? versao : null;
    }

    // Devolve a última versão publicada no GitHub, ou null se não
    // deu para descobrir (sem internet, erro, limite da API).
    public static async Task<ReleaseInfo?> ObterUltimaVersaoAsync()
    {
        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
            using HttpResponseMessage resposta = await client.GetAsync(ApiLatest);
            if (!resposta.IsSuccessStatusCode)
            {
                return await ObterUltimaVersaoPorRedirecionamentoAsync();
            }

            using JsonDocument json = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
            JsonElement raiz = json.RootElement;
            if (!raiz.TryGetProperty("tag_name", out JsonElement tagElement))
            {
                return null;
            }
            string tag = tagElement.GetString() ?? "";
            if (string.IsNullOrWhiteSpace(tag))
            {
                return null;
            }

            // O download da atualização é pequeno, só os arquivos
            // do programa, nunca o instalador do .NET. Por isso
            // procura primeiro o arquivo de atualização pequeno
            // (ReceptorAudioAcessivel-vX.Y.Z-atualizacao.zip),
            // quando a versão publicada tiver um. Se não tiver,
            // usa o ZIP completo da versão, e o ajudante só
            // copia os arquivos do programa, ignorando o
            // instalador do .NET.
            string pequeno = $"ReceptorAudioAcessivel-{tag}-atualizacao.zip";
            string completo = $"ReceptorAudioAcessivel-{tag}.zip";
            string? url = null;
            string? urlCompleto = null;
            if (raiz.TryGetProperty("assets", out JsonElement assets))
            {
                foreach (JsonElement asset in assets.EnumerateArray())
                {
                    string nome = asset.TryGetProperty("name", out JsonElement nomeElemento)
                        ? nomeElemento.GetString() ?? "" : "";
                    string link = asset.TryGetProperty("browser_download_url", out JsonElement linkElemento)
                        ? linkElemento.GetString() ?? "" : "";
                    if (string.IsNullOrWhiteSpace(link))
                    {
                        continue;
                    }
                    if (nome == pequeno)
                    {
                        url = link;
                        break;
                    }
                    if (nome == completo)
                    {
                        urlCompleto = link;
                    }
                }
            }
            url ??= urlCompleto;
            if (string.IsNullOrWhiteSpace(url))
            {
                url = $"https://github.com/{Owner}/{Repo}/releases/download/{tag}/{completo}";
            }
            return new ReleaseInfo { Tag = tag, DownloadUrl = url };
        }
        catch
        {
            // Sem internet ou qualquer erro: não travar a abertura.
            return null;
        }
    }

    // Reserva: a página .../releases/latest redireciona para
    // .../releases/tag/vX.Y.Z. A tag está no endereço final.
    private static async Task<ReleaseInfo?> ObterUltimaVersaoPorRedirecionamentoAsync()
    {
        try
        {
            using var handler = new HttpClientHandler { AllowAutoRedirect = false };
            using var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(10) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
            using HttpResponseMessage resposta = await client.GetAsync(LatestPage);
            string? local = resposta.Headers.Location?.ToString();
            if (string.IsNullOrWhiteSpace(local))
            {
                return null;
            }
            string tag = local.TrimEnd('/').Split('/').Last();
            if (!tag.StartsWith("v", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }
            string url = $"https://github.com/{Owner}/{Repo}/releases/download/{tag}/ReceptorAudioAcessivel-{tag}.zip";
            return new ReleaseInfo { Tag = tag, DownloadUrl = url };
        }
        catch
        {
            return null;
        }
    }

    // Baixa o ZIP da atualização para a pasta temporária, avisando
    // o progresso (0 a 100). Devolve o caminho do arquivo, ou null
    // se falhou.
    public static async Task<string?> BaixarAsync(ReleaseInfo release, IProgress<int>? progresso)
    {
        string pasta = Path.Combine(Path.GetTempPath(), "ReceptorAudioAcessivel-update");
        Directory.CreateDirectory(pasta);
        string nomeArquivo = Path.GetFileName(new Uri(release.DownloadUrl).LocalPath);
        if (string.IsNullOrWhiteSpace(nomeArquivo))
        {
            nomeArquivo = $"ReceptorAudioAcessivel-{release.Tag}.zip";
        }
        string arquivo = Path.Combine(pasta, nomeArquivo);
        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
            using HttpResponseMessage resposta = await client.GetAsync(release.DownloadUrl, HttpCompletionOption.ResponseHeadersRead);
            resposta.EnsureSuccessStatusCode();
            long? total = resposta.Content.Headers.ContentLength;
            using Stream origem = await resposta.Content.ReadAsStreamAsync();
            using FileStream destino = new(arquivo, FileMode.Create, FileAccess.Write, FileShare.None);
            byte[] buffer = new byte[81920];
            long baixado = 0;
            int ultimoAviso = -1;
            int lidos;
            while ((lidos = await origem.ReadAsync(buffer)) > 0)
            {
                await destino.WriteAsync(buffer.AsMemory(0, lidos));
                baixado += lidos;
                if (total.HasValue && total.Value > 0)
                {
                    int porcentagem = (int)(baixado * 100 / total.Value);
                    if (porcentagem != ultimoAviso && porcentagem % 5 == 0)
                    {
                        ultimoAviso = porcentagem;
                        progresso?.Report(porcentagem);
                    }
                }
            }
            // Versão 0.1.17: conferir se o arquivo veio inteiro.
            // Se o download parar no meio, o ZIP fica cortado e
            // o ajudante não consegue abrir; sem essa checagem,
            // o arquivo cortado passava como se estivesse bom.
            if (total.HasValue && baixado != total.Value)
            {
                return null;
            }
            progresso?.Report(100);
            return arquivo;
        }
        catch
        {
            try { if (File.Exists(arquivo)) File.Delete(arquivo); } catch { }
            return null;
        }
    }

    // Lança o programa ajudante, que espera o programa principal
    // sair, troca os arquivos e abre o programa de novo. Devolve
    // false se o ajudante não foi encontrado na pasta do programa.
    public static bool IniciarAtualizador(string caminhoZip)
    {
        string pastaPrograma = AppDomain.CurrentDomain.BaseDirectory;
        string ajudante = Path.Combine(pastaPrograma, "Atualizador.exe");
        if (!File.Exists(ajudante))
        {
            return false;
        }
        var inicio = new ProcessStartInfo
        {
            FileName = ajudante,
            UseShellExecute = false,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden,
        };
        // Versão 0.1.17: passar os argumentos pela lista
        // (ArgumentList), em vez de montar o texto na mão.
        // A pasta do programa termina com barra invertida, e
        // entre aspas a sequência \" vira uma aspa de verdade
        // no nome: o ajudante recebia a pasta com uma aspa no
        // fim (C:\...\ReceptorAudioAcessivel") e parava com
        // erro de sintaxe, e a atualização nunca acontecia.
        // A lista escapa tudo certo, sozinha.
        inicio.ArgumentList.Add(Environment.ProcessId.ToString());
        inicio.ArgumentList.Add(caminhoZip);
        inicio.ArgumentList.Add(pastaPrograma);
        Process.Start(inicio);
        return true;
    }
}
