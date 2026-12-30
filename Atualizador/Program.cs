using System.Diagnostics;
using System.IO;
using System.IO.Compression;

// Programa ajudante da atualização do Receptor de Áudio Bluetooth.
// O programa principal não consegue trocar os próprios arquivos
// enquanto está rodando, então ele chama este ajudante, que:
// 1. espera o programa principal fechar;
// 2. extrai o ZIP da atualização por cima da pasta do programa
//    (só os arquivos do programa; o instalador do .NET nunca
//    é copiado, e as configurações em %AppData% não são tocadas,
//    porque elas ficam fora da pasta do programa);
// 3. abre o programa de novo.
// Uso: Atualizador.exe <pid do programa principal> <caminho do ZIP> <pasta do programa>
// Tudo o que acontece é anotado em %TEMP%\ReceptorAudioAcessivel-update\atualizador.log.

string pastaLog = Path.Combine(Path.GetTempPath(), "ReceptorAudioAcessivel-update");
string caminhoLog = Path.Combine(pastaLog, "atualizador.log");

void Anotar(string mensagem)
{
    try
    {
        Directory.CreateDirectory(pastaLog);
        File.AppendAllText(caminhoLog, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {mensagem}{Environment.NewLine}");
    }
    catch
    {
        // O registro não pode travar a atualização.
    }
}

if (args.Length < 3)
{
    Anotar("Faltam argumentos. Uso: Atualizador.exe <pid> <caminho do ZIP> <pasta do programa>");
    return;
}

if (!int.TryParse(args[0], out int pid))
{
    Anotar($"PID inválido: {args[0]}");
    return;
}

string caminhoZip = args[1];
// Versão 0.1.17: as versões antigas passavam a pasta do
// programa com uma aspa no fim (a barra invertida no fim do
// caminho, entre aspas, vira uma aspa de verdade no nome), e
// o ajudante parava com erro de sintaxe. Tira a aspa e a
// barra do fim; se mesmo assim não for uma pasta válida,
// usa a pasta onde o próprio ajudante está rodando.
string pastaPrograma = args[2].Replace("\"", "").TrimEnd('\\');
if (string.IsNullOrWhiteSpace(pastaPrograma) || !Directory.Exists(pastaPrograma))
{
    pastaPrograma = AppContext.BaseDirectory.TrimEnd('\\');
    Anotar($"Pasta do programa inválida nos argumentos; usando a pasta do ajudante: {pastaPrograma}");
}
string exePrincipal = Path.Combine(pastaPrograma, "ReceptorAudioAcessivel.exe");

try
{
    Anotar($"Atualizador iniciado. Aguardando o programa principal (pid {pid}) fechar.");
    try
    {
        using Process processo = Process.GetProcessById(pid);
        if (!processo.WaitForExit(30000))
        {
            Anotar("O programa principal não fechou em 30 segundos. Atualização cancelada, nada foi trocado.");
            return;
        }
    }
    catch (ArgumentException)
    {
        // O processo já tinha fechado.
    }

    // Espera extra para o Windows soltar os arquivos.
    await Task.Delay(1000);

    if (!File.Exists(caminhoZip))
    {
        Anotar($"Arquivo da atualização não encontrado: {caminhoZip}");
        return;
    }

    string pastaProgramaCompleta = Path.GetFullPath(pastaPrograma);
    using ZipArchive arquivo = ZipFile.OpenRead(caminhoZip);
    int erros = 0;
    foreach (ZipArchiveEntry entrada in arquivo.Entries)
    {
        string nome = entrada.FullName.Replace('\\', '/');
        // O ZIP tem uma pasta no topo (ReceptorAudioAcessivel/...); tira ela.
        if (nome.StartsWith("ReceptorAudioAcessivel/", StringComparison.OrdinalIgnoreCase))
        {
            nome = nome["ReceptorAudioAcessivel/".Length..];
        }
        if (string.IsNullOrWhiteSpace(nome) || nome.EndsWith('/'))
        {
            continue;
        }
        string nomeArquivo = Path.GetFileName(nome);
        if (nomeArquivo.StartsWith("windowsdesktop-runtime-", StringComparison.OrdinalIgnoreCase))
        {
            Anotar($"Ignorado (instalador do .NET, não faz parte da atualização): {nome}");
            continue;
        }
        // Versão 0.1.17: o ajudante não pode trocar os próprios
        // arquivos enquanto está rodando (o Windows trava o .exe
        // e a .dll em uso); se tentasse, a atualização parava no
        // meio e o programa não abria de novo. O ajudante quase
        // nunca muda, então ele fica como está.
        if (nomeArquivo.StartsWith("Atualizador", StringComparison.OrdinalIgnoreCase))
        {
            Anotar($"Ignorado (arquivo do próprio ajudante): {nome}");
            continue;
        }
        string destino = Path.GetFullPath(Path.Combine(pastaPrograma, nome));
        if (!destino.StartsWith(pastaProgramaCompleta, StringComparison.OrdinalIgnoreCase))
        {
            Anotar($"Ignorado (fora da pasta do programa): {nome}");
            continue;
        }
        // Versão 0.1.17: cada arquivo é trocado por conta
        // própria; se um falhar, os outros continuam, e o
        // programa abre de novo mesmo assim no final. Antes,
        // um arquivo só que falhasse parava tudo e o programa
        // nem abria de novo.
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(destino)!);
            entrada.ExtractToFile(destino, overwrite: true);
            Anotar($"Atualizado: {nome}");
        }
        catch (Exception exEntrada)
        {
            erros++;
            Anotar($"Não consegui atualizar {nome}: {exEntrada.Message}");
        }
    }

    Anotar(erros == 0
        ? "Arquivos trocados. Abrindo o programa de novo."
        : $"Arquivos trocados com {erros} erro(s). Abrindo o programa de novo mesmo assim.");
    try
    {
        Process.Start(new ProcessStartInfo { FileName = exePrincipal, UseShellExecute = true });
    }
    catch (Exception exAbrir)
    {
        Anotar($"Não consegui abrir o programa de novo: {exAbrir.Message}");
    }

    if (erros == 0)
    {
        try { File.Delete(caminhoZip); } catch { }
        Anotar("Atualização concluída.");
    }
    else
    {
        Anotar("Atualização terminada com erros; o ZIP foi mantido para diagnóstico.");
    }
}
catch (Exception ex)
{
    Anotar($"Erro na atualização: {ex.Message}");
}
