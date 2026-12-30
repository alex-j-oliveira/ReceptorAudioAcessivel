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

    // Versão 0.1.36: o ajudante só esperava o pid que recebeu.
    // Se outra cópia do programa estivesse aberta (dava para
    // abrir duas vezes sem perceber), ela segurava os arquivos
    // e a troca falhava nos 4 principais, três vezes seguidas —
    // e cada tentativa abria mais uma cópia. Agora ele confere
    // se há qualquer outra cópia aberta; se houver, cancela
    // sem abrir o programa de novo. Nunca mata processo nenhum:
    // matar abandonaria a sessão de Bluetooth, que é o que o
    // fechamento limpo evita.
    foreach (Process outro in Process.GetProcessesByName("ReceptorAudioAcessivel"))
    {
        if (outro.Id != pid)
        {
            Anotar("Há outra cópia do programa aberta. Feche todas as cópias e tente de novo.");
            return;
        }
    }

    if (!File.Exists(caminhoZip))
    {
        Anotar($"Arquivo da atualização não encontrado: {caminhoZip}");
        return;
    }

    // Versão 0.1.36: os arquivos do próprio ajudante agora são
    // guardados numa pasta temporária, para o programa principal
    // aplicar na próxima abertura (ver AplicarAtualizacaoAjudante
    // no MainWindow). Antes eles eram só ignorados, então o
    // ajudante ficava sempre na versão antiga. O marcador lista
    // só os arquivos que foram guardados com sucesso.
    string pastaHelperNovo = Path.Combine(pastaLog, "helper-novo");
    string caminhoMarcador = Path.Combine(pastaLog, "helper-novo.txt");
    var helperGuardados = new List<string>();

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
        // Versão 0.1.36: o ajudante não pode trocar os próprios
        // arquivos enquanto está rodando (o Windows trava o .exe
        // e a .dll em uso); se tentasse, a atualização parava no
        // meio e o programa não abria de novo. Antes eles eram
        // só ignorados, então o ajudante ficava sempre na versão
        // antiga. Agora eles são guardados numa pasta temporária
        // (helper-novo) e o programa principal aplica eles na
        // próxima abertura, quando o ajudante não está rodando
        // (ver AplicarAtualizacaoAjudante no MainWindow). Se não
        // der para guardar, só registra e continua: o programa
        // atualiza do mesmo jeito, e o ajudante fica na versão
        // antiga até a próxima atualização.
        if (nomeArquivo.StartsWith("Atualizador", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                Directory.CreateDirectory(pastaHelperNovo);
                string guardado = Path.Combine(pastaHelperNovo, nomeArquivo);
                using (Stream origem = entrada.Open())
                using (FileStream destinoArquivo = File.Create(guardado))
                {
                    await origem.CopyToAsync(destinoArquivo);
                }
                helperGuardados.Add(nomeArquivo);
                Anotar($"Guardado para atualizar na próxima abertura: {nome}");
            }
            catch (Exception exGuardar)
            {
                Anotar($"Não consegui guardar {nome} para a próxima abertura: {exGuardar.Message}");
            }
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
        // Versão 0.1.36: tenta cada arquivo até 3 vezes, com
        // uma espera curta entre as tentativas, para travas
        // passageiras (por exemplo, o antivírus) não contarem
        // como erro logo de cara.
        bool trocado = false;
        Exception? ultimoErro = null;
        for (int tentativa = 1; tentativa <= 3 && !trocado; tentativa++)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(destino)!);
                entrada.ExtractToFile(destino, overwrite: true);
                trocado = true;
            }
            catch (Exception exEntrada)
            {
                ultimoErro = exEntrada;
                if (tentativa < 3)
                {
                    await Task.Delay(500);
                }
            }
        }
        if (trocado)
        {
            Anotar($"Atualizado: {nome}");
        }
        else
        {
            erros++;
            Anotar($"Não consegui atualizar {nome}: {ultimoErro?.Message}");
        }
    }

    // Versão 0.1.36: o marcador lista só os arquivos do ajudante
    // que foram guardados com sucesso. O programa principal lê
    // ele na próxima abertura e apaga depois de aplicar.
    if (helperGuardados.Count > 0)
    {
        try
        {
            File.WriteAllLines(caminhoMarcador, helperGuardados);
        }
        catch (Exception exMarcador)
        {
            Anotar($"Não consegui escrever o marcador do ajudante: {exMarcador.Message}");
        }
    }

    // Versão 0.1.36: o programa só abre de novo quando a troca
    // termina sem erro. Antes ele abria mesmo com erros, e como
    // os arquivos principais não tinham sido trocados, a versão
    // velha continuava rodando — e cada tentativa abria mais
    // uma cópia, que travava a próxima tentativa. Com erro, o
    // programa não abre: o usuário fecha as cópias abertas e
    // tenta a atualização de novo.
    if (erros == 0)
    {
        Anotar("Arquivos trocados. Abrindo o programa de novo.");
        try
        {
            Process.Start(new ProcessStartInfo { FileName = exePrincipal, UseShellExecute = true });
        }
        catch (Exception exAbrir)
        {
            Anotar($"Não consegui abrir o programa de novo: {exAbrir.Message}");
        }

        try { File.Delete(caminhoZip); } catch { }
        Anotar("Atualização concluída.");
    }
    else
    {
        Anotar($"Arquivos trocados com {erros} erro(s). O programa não foi aberto de novo; feche todas as cópias do programa e tente a atualização de novo.");
        Anotar("Atualização terminada com erros; o ZIP foi mantido para diagnóstico.");
    }
}
catch (Exception ex)
{
    Anotar($"Erro na atualização: {ex.Message}");
}
