using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;
using Windows.Media.Audio;

namespace ReceptorAudioAcessivel;

// Configuração guardada em arquivo local, sem internet.
// Caminho: %AppData%\ReceptorAudioAcessivel\config.json
public sealed class AppConfig
{
    public string? LastDeviceId { get; set; }
    public string? LastDeviceName { get; set; }
    public bool AutoReconnect { get; set; }

    // Dica inicial, versão 0.1.18: mostrar a mensagem de
    // boas-vindas com F1 e F2 ao abrir. Começa verdadeiro, e
    // vira falso quando o usuário marca "Não mostrar esta
    // mensagem novamente". Arquivos de configuração antigos,
    // sem esta linha, continuam mostrando a dica na primeira
    // vez depois da atualização, porque o valor inicial é
    // verdadeiro e só muda quando o usuário marca a caixa.
    public bool MostrarDicaInicial { get; set; } = true;
}

// Um item da lista. O ToString devolve o nome, porque o leitor de
// tela do WPF usa o ToString do item para anunciar o ListBoxItem.
// Sem isso, o NVDA e o JAWS liam o nome da classe
// "Windows.Devices.Enumeration.DeviceInformation" em vez do nome
// do aparelho, como "iPhone de Alex".
// CandidateIds: primeiro o Id da lista de áudio
// (AudioPlaybackConnection.GetDeviceSelector), que é o Id correto
// para o TryCreateFromId, e depois, se houver, o Id do pareamento
// Bluetooth comum, como alternativa.
public sealed class PairedDevice : INotifyPropertyChanged
{
    private bool _isConnected;

    public PairedDevice(string name, IEnumerable<string> candidateIds)
    {
        Name = string.IsNullOrWhiteSpace(name) ? "Aparelho sem nome" : name;
        CandidateIds = candidateIds.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct().ToList();
    }

    public string Name { get; }

    public IReadOnlyList<string> CandidateIds { get; }

    public string Id => CandidateIds.FirstOrDefault() ?? "";

    public bool IsConnected
    {
        get => _isConnected;
        set
        {
            if (_isConnected != value)
            {
                _isConnected = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(DisplayName));
            }
        }
    }

    public string DisplayName => IsConnected ? $"{Name} - conectado" : Name;

    public override string ToString() => DisplayName;

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

public partial class MainWindow : Window
{
    private AudioPlaybackConnection? _connection;
    private PairedDevice? _connectedDevice;
    private AppConfig _config = new AppConfig();
    private readonly string _configPath;
    private bool _isConnecting;
    private bool _suppressConfigSave;

    // Tempo de espera depois de desconectar, antes de conectar de
    // novo, e ao fechar com o celular conectado. Versão 0.1.15:
    // de volta à espera simples de 2 segundos. A espera pelo
    // evento Closed da 0.1.14 deixou tudo lento e não resolveu
    // o mudo, e o fechar-e-abrir por dentro da conexão foi
    // retirado (ver ConnectAsync).
    private const int ReconnectSettleDelayMs = 2000;

    // Tentativa automática, versão 0.1.26: depois de conectar, o
    // programa mede o nível de som da saída padrão. Se o nível
    // ficar abaixo deste limite, é o mudo — o teste da 0.1.25
    // mostrou 0,00 na tentativa muda e 0,40 na que funcionou.
    // Aí ele tenta de novo sozinho, no máximo 2 vezes por ação
    // de conexão (versão 0.1.27: era 2 vezes, virou 1 para o
    // ciclo ficar mais rápido com a medida curta; versão
    // 0.1.34: voltou a 2, a pedido do Alex, que achou melhor
    // com duas, mantendo a medida curta), e para assim que o
    // som aparecer. Se não der para ler o medidor, não tenta
    // nada.
    private const float LimiteNivelMudo = 0.02f;
    private const int MaxTentativasAutomaticas = 2;

    // Quantas tentativas automáticas já foram feitas na ação de
    // conexão atual. Zera a cada conexão pedida pelo usuário (ou
    // pela reconexão automática ao abrir); só cresce nas
    // tentativas automáticas.
    private int _tentativasAutomaticas;

    // Verdadeiro quando o usuário pediu para desconectar
    // (Alt+D) ou fechar o programa (Alt+F4) enquanto uma
    // tentativa automática esperava. Versão 0.1.26: sem isso,
    // uma tentativa automática que já estivesse na espera de
    // 2 segundos conectaria de novo depois do usuário pedir
    // para desconectar. Limpa a cada conexão pedida pelo usuário.
    private bool _desconectarPedido;

    // Verdadeiro quando o fechamento limpo já começou, para o
    // segundo Close não cancelar o fechamento de novo.
    private bool _cleanCloseStarted;

    // Segunda tentativa da reconexão automática ao abrir,
    // versão 0.1.34: verdadeiro quando a verificação da segunda
    // tentativa já rodou nesta sessão. Ela só roda uma vez por
    // abertura, nunca em laço.
    private bool _tentativaInicialExtraFeita;

    // Registro em memória para o gerador de logs da versão
    // 0.1.18: tentativas de conexão com hora e resultado,
    // para ajudar a investigar problemas como o áudio mudo.
    // Só fica na memória desta sessão, nada é enviado.
    private readonly List<string> _registro = new();

    private void Registrar(string mensagem)
    {
        _registro.Add($"{DateTime.Now:HH:mm:ss} - {mensagem}");
        if (_registro.Count > 200)
        {
            _registro.RemoveAt(0);
        }
    }

    // Diagnóstico, versão 0.1.22: registra a saída de som padrão
    // do Windows ao abrir. A 0.1.21 tentava achar o nome da
    // saída comparando o Id dela com os Ids de conexão, que
    // não são Ids de ponto de áudio, e nunca achava. Agora lê
    // o nome amigável da saída direto no Windows e vê se ele
    // tem o nome de algum aparelho pareado. Se não der para
    // ler, registra a falha e o programa continua normal.
    // O rótulo muda quando a saída é registrada de novo depois
    // de conectar, para dar para distinguir as duas leituras
    // no log.
    private void RegistrarSaidaPadrao(string rotulo = "Saída de som padrão do Windows")
    {
        try
        {
            string? idPadrao = DiagnosticoAudio.IdPadraoRender();
            if (idPadrao == null)
            {
                Registrar($"{rotulo}: não foi possível ler.");
                return;
            }
            string? nomePonto = DiagnosticoAudio.NomeAmigavel(idPadrao);
            string nome = nomePonto ?? "nome não encontrado";
            foreach (var aparelho in DevicesListBox.Items.OfType<PairedDevice>())
            {
                if (!string.IsNullOrEmpty(nomePonto) && nomePonto.Contains(aparelho.Name, StringComparison.OrdinalIgnoreCase))
                {
                    nome = $"{nomePonto} (aparelho pareado: {aparelho.Name})";
                    break;
                }
            }
            Registrar($"{rotulo}: {nome} ({DiagnosticoAudio.IdCurto(idPadrao)}).");
        }
        catch
        {
            Registrar($"{rotulo}: não foi possível ler.");
        }
    }

    // Diagnóstico, versão 0.1.23: registra a lista completa de
    // pontos de áudio do Windows — saída e entrada, todos os
    // estados — uma linha por ponto, com nome, fluxo, estado e
    // Id curto. É a informação que faltava na 0.1.22: o ponto
    // do iPhone não aparecia entre os de saída, então agora dá
    // para ver como ele se chama de verdade e se é saída ou
    // entrada. Se não der para ler, registra a falha e o
    // programa continua normal.
    private void RegistrarListaDePontos()
    {
        try
        {
            var pontos = DiagnosticoAudio.ListarPontos();
            if (pontos.Count == 0)
            {
                Registrar("Pontos de áudio do Windows: não foi possível ler.");
                return;
            }
            Registrar($"Pontos de áudio do Windows ({pontos.Count}):");
            foreach (var ponto in pontos)
            {
                Registrar($"- {ponto.Nome} ({ponto.Fluxo}, estado: {ponto.Estado}, {DiagnosticoAudio.IdCurto(ponto.IdMm)}).");
            }
        }
        catch
        {
            Registrar("Pontos de áudio do Windows: não foi possível ler.");
        }
    }

    // Diagnóstico, versão 0.1.24: registra os Ids de conexão
    // considerados numa tentativa de conexão, com a origem de
    // cada um (atual ou guardado). O estado deles não é lido,
    // porque Id de conexão não é Id de ponto de áudio. A
    // 0.1.22 e a 0.1.23 tentavam resolver o ponto de áudio de
    // verdade pelo nome do aparelho, mas o log da 0.1.23
    // mostrou que o iPhone não tem ponto de áudio no Windows:
    // a lista completa de pontos é igual antes e depois de
    // conectar, e nenhum se chama iPhone. Por isso essa
    // procura acabou aqui, e o nível de som agora é medido na
    // saída padrão do Windows, em AmostrarNivelAudioAsync.
    private void RegistrarPontosConsiderados(List<string> ids, string? idAtual)
    {
        try
        {
            var partes = new List<string>();
            foreach (string id in ids)
            {
                string origem = id == idAtual ? "atual" : "guardado";
                partes.Add($"{DiagnosticoAudio.IdCurto(id)} ({origem})");
            }
            Registrar($"Pontos de áudio considerados: {string.Join("; ", partes)}.");
        }
        catch
        {
            Registrar("Pontos de áudio considerados: não foi possível ler.");
        }
    }

    // Diagnóstico, versão 0.1.25: depois de conectar, lê o
    // nível de som da SAÍDA PADRÃO do Windows, 3 vezes, com
    // meio segundo entre elas, e registra o maior valor.
    // Versão 0.1.27: eram 5 vezes, viraram 3 para a medida
    // ficar mais curta e o ciclo de tentativas mais rápido. A
    // 0.1.22 e a 0.1.23 tentavam medir o ponto do aparelho
    // (resolvido pelo nome), mas o log da 0.1.23 mostrou que
    // o iPhone não tem ponto de áudio no Windows: o som do
    // celular vai direto para a saída padrão. Então o nível
    // agora é medido lá: se o celular está tocando e o nível
    // fica em zero, o áudio não está chegando na saída — é o
    // mudo, pego no flagra. Roda em segundo plano, sem travar
    // a tela, e nunca impede a conexão. Se desconectar no meio
    // da leitura, para sem registrar nada.
    // A espera de 3 segundos antes de medir, versão 0.1.25:
    // o medidor lê TODO o som da saída padrão, inclusive a
    // voz do leitor de tela anunciando "iPhone conectado"
    // logo depois de conectar. O log da 0.1.24 mediu 0,54,
    // 0,55 e 0,55 nas três tentativas, valores quase iguais
    // que podem ser só o anúncio do leitor de tela, e não a
    // música do celular. Esperando 3 segundos, o anúncio já
    // terminou, e a medida passa a refletir só a música do
    // celular. A espera é feita em passos de meio segundo,
    // conferindo a conexão a cada passo, para parar em
    // silêncio se o usuário desconectar durante a espera.
    // Versão 0.1.26: devolve o maior nível medido, de 0 a 1,
    // ou nulo se não deu para ler (ou se desconectou no meio
    // da leitura). Quem chamou decide o que fazer com o valor.
    // Versão 0.1.27: mede só 3 vezes, e para assim que uma
    // medida mostrar som (acima do limite), sem esperar as
    // restantes — isso só encurta uma medida que já deu som;
    // uma medida muda (tudo zero) continua até o fim.
    // Versão 0.1.37: recebe o rótulo da medida ("primeira
    // medida" ou "medida de confirmação"), que vai no registro,
    // e um flag dizendo se espera a voz do leitor de tela antes
    // de medir. A confirmação não espera, porque quem chama já
    // esperou os 4 segundos entre as duas medidas.
    private async Task<float?> AmostrarNivelAudioAsync(string rotuloMedida, bool esperarAnuncio = true)
    {
        var conexao = _connection;
        if (conexao == null)
        {
            return null;
        }
        try
        {
            // Espera a voz do leitor de tela terminar de
            // anunciar a conexão antes de começar a medir.
            // A medida de confirmação pula essa espera.
            if (esperarAnuncio)
            {
                for (int i = 0; i < 6; i++)
                {
                    await Task.Delay(500);
                    if (_connection == null || _connection != conexao)
                    {
                        return null;
                    }
                }
            }
            string? idPadrao = DiagnosticoAudio.IdPadraoRender();
            if (idPadrao == null)
            {
                Registrar($"Nível de áudio ({rotuloMedida}): não foi possível ler a saída padrão do Windows.");
                return null;
            }
            string? nomeSaida = DiagnosticoAudio.NomeAmigavel(idPadrao);
            string? estadoSaida = DiagnosticoAudio.EstadoDoPonto(idPadrao);
            string rotuloSaida = $"{nomeSaida ?? "saída padrão"} (estado: {estadoSaida ?? "não foi possível ler"})";
            float maximo = 0f;
            bool leuAlguma = false;
            for (int i = 0; i < 3; i++)
            {
                await Task.Delay(500);
                if (_connection == null || _connection != conexao)
                {
                    return null;
                }
                float? pico = DiagnosticoAudio.PicoAtual(idPadrao);
                if (pico.HasValue)
                {
                    leuAlguma = true;
                    if (pico.Value > maximo)
                    {
                        maximo = pico.Value;
                    }
                    if (maximo > LimiteNivelMudo)
                    {
                        // Som chegando: não precisa medir mais.
                        break;
                    }
                }
            }
            if (!leuAlguma)
            {
                Registrar($"Nível de áudio ({rotuloMedida}) na saída padrão ({rotuloSaida}): não foi possível ler o medidor.");
                return null;
            }
            string texto = $"Nível de áudio ({rotuloMedida}) na saída padrão ({rotuloSaida}): máximo {maximo:F2} (de 0 a 1).";
            if (maximo <= LimiteNivelMudo)
            {
                texto += " Se o celular está tocando, o áudio não está chegando na saída: mudo.";
            }
            Registrar(texto);
            return maximo;
        }
        catch
        {
            // A leitura do nível nunca pode travar o programa.
            return null;
        }
    }

    // Tentativa automática, versão 0.1.26: depois de conectar,
    // mede o nível de som da saída padrão (AmostrarNivelAudioAsync).
    // Se o nível ficar em zero (mudo) e ainda houver tentativas
    // automáticas, desconecta e conecta de novo sozinho, pelo
    // mesmo caminho do Alt+E, e mede de novo. Para assim que o
    // som aparecer, ou quando a tentativa acabar. Se não
    // der para ler o medidor, não tenta nada e deixa a conexão
    // como está. Se o usuário desconectar (Alt+D ou Alt+F4)
    // enquanto a medida está esperando, para em silêncio e
    // nunca reconecta: a conexão em curso é conferida antes de
    // tentar, e o pedido de desconectar e o fechamento também.
    // Versão 0.1.37: quando a primeira medida mostra som, mede
    // de novo uns 4 segundos depois para confirmar, porque a voz
    // do leitor de tela pode entrar na primeira janela e enganar
    // a medida (na sessão das 23:09 a primeira medida leu 0,40
    // com o áudio mudo, e a tentativa automática nem rodou). Se
    // a confirmação mostrar mudo, trata como mudo e tenta de
    // novo como antes. Se as duas mostrarem som, o áudio está
    // fluindo e nada é feito.
    private async Task VerificarAudioDepoisDeConectarAsync(PairedDevice device)
    {
        try
        {
            var conexao = _connection;
            if (conexao == null)
            {
                return;
            }
            float? pico = await AmostrarNivelAudioAsync("primeira medida");
            if (!pico.HasValue)
            {
                // Sem leitura do medidor não dá para saber se
                // está mudo, então não tenta nada.
                return;
            }
            if (pico.Value > LimiteNivelMudo)
            {
                // A primeira medida mostrou som, mas pode ter
                // sido a voz do leitor de tela na janela da
                // medida. Espera uns 4 segundos e mede de novo
                // para confirmar, parando em silêncio se o
                // usuário desconectar no meio da espera.
                for (int i = 0; i < 8; i++)
                {
                    await Task.Delay(500);
                    if (_cleanCloseStarted || _desconectarPedido || _connection == null || _connection != conexao)
                    {
                        return;
                    }
                }
                float? confirmacao = await AmostrarNivelAudioAsync("medida de confirmação", esperarAnuncio: false);
                if (!confirmacao.HasValue)
                {
                    // Sem leitura na confirmação não dá para
                    // saber se está mudo, então não tenta nada.
                    return;
                }
                if (confirmacao.Value > LimiteNivelMudo)
                {
                    // Som chegando nas duas medidas: nada a fazer.
                    return;
                }
                // A primeira medida mostrou som, mas a
                // confirmação mostrou mudo: o som da primeira
                // era a voz do leitor de tela. Trata como mudo.
                Registrar("A primeira medida mostrou som, mas a medida de confirmação mostrou mudo. Tratando como mudo.");
                pico = confirmacao;
            }
            // Mudo detectado. Confere de novo se a conexão
            // ainda é a mesma e se o usuário não pediu para
            // desconectar ou fechar durante a medida.
            if (_cleanCloseStarted || _desconectarPedido || _connection == null || _connection != conexao)
            {
                return;
            }
            if (_tentativasAutomaticas >= MaxTentativasAutomaticas)
            {
                SetStatus("Não consegui restaurar o áudio. Aperte Alt+E para tentar de novo.");
                Registrar("Tentativas automáticas esgotadas e o áudio continua mudo. Aperte Alt+E para tentar de novo.");
                return;
            }
            _tentativasAutomaticas++;
            Registrar($"Áudio não detectado (nível {pico.Value:F2}). Tentando conectar de novo (tentativa automática {_tentativasAutomaticas} de {MaxTentativasAutomaticas}).");
            SetStatus("Áudio não detectado, tentando conectar de novo...");
            await ConnectAsync(device, $"tentativa automática ({_tentativasAutomaticas} de {MaxTentativasAutomaticas})", tentativaAutomatica: true);
        }
        catch
        {
            // A verificação nunca pode travar o programa.
        }
    }

    // Versão 0.1.36: aplica os arquivos novos do ajudante que
    // foram guardados na atualização anterior. O ajudante não
    // consegue trocar os próprios arquivos enquanto roda, então
    // ele guarda eles numa pasta temporária (helper-novo) e deixa
    // um marcador (helper-novo.txt) listando eles. Ao abrir, o
    // programa copia eles para a pasta do programa — o ajudante
    // não está rodando agora, então nada trava. Se algum arquivo
    // não copiar, o marcador fica com ele para tentar de novo na
    // próxima abertura. Nada aqui pode travar a abertura: qualquer
    // erro só fica no registro e o programa continua normal.
    private void AplicarAtualizacaoAjudante()
    {
        try
        {
            string pastaTemp = Path.Combine(Path.GetTempPath(), "ReceptorAudioAcessivel-update");
            string marcador = Path.Combine(pastaTemp, "helper-novo.txt");
            string pastaNovo = Path.Combine(pastaTemp, "helper-novo");
            if (!File.Exists(marcador))
            {
                return;
            }
            string[] arquivos = File.ReadAllLines(marcador);
            string pastaPrograma = AppDomain.CurrentDomain.BaseDirectory;
            var pendentes = new List<string>();
            foreach (string linha in arquivos)
            {
                string nomeArquivo = linha.Trim();
                // Só nomes simples de arquivos do ajudante, sem
                // pastas, para nada sair da pasta do programa.
                if (string.IsNullOrWhiteSpace(nomeArquivo)
                    || !nomeArquivo.StartsWith("Atualizador", StringComparison.OrdinalIgnoreCase)
                    || nomeArquivo.IndexOfAny(new[] { '/', '\\' }) >= 0
                    || nomeArquivo.Contains("..", StringComparison.Ordinal))
                {
                    continue;
                }
                string origem = Path.Combine(pastaNovo, nomeArquivo);
                string destino = Path.Combine(pastaPrograma, nomeArquivo);
                if (!File.Exists(origem))
                {
                    Registrar($"Arquivo guardado do ajudante não encontrado: {nomeArquivo}");
                    continue;
                }
                try
                {
                    File.Copy(origem, destino, overwrite: true);
                    Registrar($"Ajudante atualizado: {nomeArquivo}");
                }
                catch
                {
                    pendentes.Add(nomeArquivo);
                    Registrar($"Não consegui atualizar o ajudante ({nomeArquivo}); tento de novo na próxima abertura.");
                }
            }
            if (pendentes.Count == 0)
            {
                try { File.Delete(marcador); } catch { }
                try { Directory.Delete(pastaNovo, recursive: true); } catch { }
            }
            else
            {
                try { File.WriteAllLines(marcador, pendentes); } catch { }
            }
        }
        catch
        {
            // A atualização do ajudante nunca pode travar a abertura.
        }
    }

    public MainWindow()
    {
        AplicarAtualizacaoAjudante();
        InitializeComponent();

        _configPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ReceptorAudioAcessivel",
            "config.json");

        LoadConfig();

        _suppressConfigSave = true;
        AutoReconnectCheckBox.IsChecked = _config.AutoReconnect;
        _suppressConfigSave = false;

        Loaded += MainWindow_Loaded;
        UpdateButtons();
        SetStatus("Desconectado.");
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        Registrar("Programa aberto.");
        await RefreshDeviceListAsync();

        // Diagnóstico, versão 0.1.22: registra qual é a saída
        // de som padrão do Windows ao abrir, para comparar com
        // o ponto que o programa usa ao conectar.
        RegistrarSaidaPadrao();

        // Diagnóstico, versão 0.1.23: registra também a lista
        // completa de pontos de áudio ao abrir, antes de
        // conectar, para comparar com a lista depois de
        // conectar.
        RegistrarListaDePontos();

        // Reconexão automática, só se a opção estiver marcada
        // e se houver um último aparelho guardado.
        if (_config.AutoReconnect && !string.IsNullOrEmpty(_config.LastDeviceId))
        {
            var lastDevice = DevicesListBox.Items
                .OfType<PairedDevice>()
                .FirstOrDefault(d => d.Id == _config.LastDeviceId);

            if (lastDevice != null)
            {
                DevicesListBox.SelectedItem = lastDevice;
                // Conserto da versão 0.1.11: esperar um momento
                // antes de reconectar ao abrir. Se o programa foi
                // fechado e aberto de novo rápido, o Windows pode
                // ainda estar desfazendo a sessão de áudio antiga;
                // sem essa espera, a conexão nova agarra o ponto
                // velho e o som fica mudo.
                SetStatus("Reconectando automaticamente ao último aparelho. Aguarde um momento.");
                await Task.Delay(ReconnectSettleDelayMs);
                await ConnectAsync(lastDevice, "reconexão automática ao abrir");
            }
            else
            {
                SetStatus($"Não encontrei o último aparelho, {_config.LastDeviceName ?? "sem nome"}, na lista de pareados. Verifique se ele está pareado e pressione Atualizar lista.");
            }
        }

        // Segunda tentativa da reconexão automática ao abrir,
        // versão 0.1.34: roda em segundo plano, sem travar a
        // tela, e só tenta de novo se o programa continuar
        // desconectado depois da primeira tentativa.
        _ = VerificarReconexaoInicialAsync();

        // Atualização automática, versão 0.1.13: depois da lista
        // carregar, olha no GitHub se saiu uma versão nova.
        await VerificarAtualizacaoAsync();

        // Dica inicial, versão 0.1.18: só depois de tudo abrir
        // (lista carregada, reconexão resolvida e verificação
        // de atualização feita), mostra a mensagem com F1 e F2.
        // Se a janela já estiver fechando, por exemplo porque
        // baixou uma atualização, não mostra a dica.
        if (!_cleanCloseStarted && _config.MostrarDicaInicial)
        {
            bool naoMostrar = Dialogos.MostrarDicaInicial(this);
            if (naoMostrar)
            {
                _config.MostrarDicaInicial = false;
                SaveConfig();
            }
        }
    }

    // Segunda tentativa da reconexão automática ao abrir,
    // versão 0.1.34: depois de abrir, se a reconexão automática
    // estiver ligada e houver um último aparelho guardado, mas
    // o programa continuar desconectado, tenta conectar uma
    // vez só, e nunca mais nesta sessão.
    //
    // Por que ela existe: ao abrir logo depois de uma
    // atualização, o programa pode não reconectar e ficar
    // mudo sem avisar nada. O caminho da primeira tentativa
    // tem três saídas silenciosas: se o último aparelho não
    // estiver na lista recém-carregada (o Windows ainda pode
    // estar desfazendo a sessão antiga e a lista vir
    // incompleta), não há tentativa nenhuma; se a conexão não
    // puder ser criada ou abrir, só fica o status; e se a
    // conexão abrir e o sistema fechar ela logo depois, o
    // _connection volta a nulo e ninguém tenta de novo. A
    // tentativa automática de áudio (0.1.26/0.1.27) não ajuda
    // nesses casos, porque ela só roda depois de uma conexão
    // bem-sucedida. Esta verificação cobre os três: espera
    // 10 segundos depois da primeira tentativa terminar (ou
    // depois da lista carregar, se não houve primeira
    // tentativa), confere se continua desconectado e tenta
    // uma vez só, pelo mesmo ConnectAsync de sempre.
    //
    // Regras: não tenta se o usuário desconectou (Alt+D) ou
    // fechou o programa (Alt+F4) no meio da espera; não tenta
    // se já conectou (sozinho ou pelo usuário); não tenta se
    // uma conexão estiver em andamento; não tenta se a
    // reconexão automática estiver desligada ou não houver
    // último aparelho guardado. Se o aparelho não estiver na
    // lista, atualiza a lista uma vez antes de desistir, para
    // o caso de a primeira lista ter vindo incompleta.
    private async Task VerificarReconexaoInicialAsync()
    {
        try
        {
            if (!_config.AutoReconnect || string.IsNullOrEmpty(_config.LastDeviceId))
            {
                return;
            }
            if (_tentativaInicialExtraFeita)
            {
                return;
            }
            _tentativaInicialExtraFeita = true;

            // Espera 10 segundos depois da primeira tentativa
            // terminar, em passos de meio segundo, para parar
            // em silêncio se o usuário desconectar ou fechar
            // no meio da espera (mesmo padrão da medida de
            // nível da 0.1.25).
            for (int i = 0; i < 20; i++)
            {
                await Task.Delay(500);
                if (_cleanCloseStarted || _desconectarPedido)
                {
                    return;
                }
            }

            // Se já conectou, se uma conexão estiver em
            // andamento, ou se o usuário pediu para desconectar
            // ou fechar durante a espera, não há nada a fazer.
            if (_cleanCloseStarted || _desconectarPedido || _connection != null || _isConnecting)
            {
                return;
            }

            // Procura o último aparelho na lista de novo. Se
            // não estiver lá, atualiza a lista uma vez: ao
            // abrir logo depois de uma atualização, a primeira
            // lista pode ter vindo incompleta e o aparelho pode
            // aparecer agora.
            PairedDevice? lastDevice = DevicesListBox.Items
                .OfType<PairedDevice>()
                .FirstOrDefault(d => d.Id == _config.LastDeviceId);
            if (lastDevice == null)
            {
                await RefreshDeviceListAsync();
                if (_cleanCloseStarted || _desconectarPedido || _connection != null || _isConnecting)
                {
                    return;
                }
                lastDevice = DevicesListBox.Items
                    .OfType<PairedDevice>()
                    .FirstOrDefault(d => d.Id == _config.LastDeviceId);
            }
            if (lastDevice == null)
            {
                Registrar("Segunda tentativa de reconexão ao abrir cancelada: último aparelho não está na lista.");
                return;
            }

            // Segunda e última tentativa de reconexão ao abrir.
            // É uma tentativa automática: não limpa o pedido de
            // desconectar. Mas zera o contador da tentativa de
            // áudio, para esta conexão ter a sua própria
            // tentativa automática quando o som ficar mudo,
            // como qualquer outra ação de conexão.
            Registrar("Reconexão automática ao abrir não conectou. Tentando de novo (segunda tentativa).");
            SetStatus("Tentando conectar de novo...");
            DevicesListBox.SelectedItem = lastDevice;
            _tentativasAutomaticas = 0;
            await ConnectAsync(lastDevice, "segunda tentativa de reconexão automática ao abrir", tentativaAutomatica: true);
        }
        catch
        {
            // A verificação nunca pode travar o programa.
        }
    }

    // Atualização automática, versão 0.1.13: pergunta antes de
    // baixar qualquer coisa. Se o usuário disser não, o programa
    // abre normal e pergunta de novo na próxima vez que abrir.
    // Sem internet, ou se der qualquer erro, não avisa nada.
    // Versão 0.1.18: no menu, a verificação é manual e sempre
    // avisa o resultado: se já estiver na versão mais recente,
    // se não deu para verificar, ou se tem uma versão nova.
    private async Task VerificarAtualizacaoAsync(bool manual = false)
    {
        ReleaseInfo? release = await Atualizacao.ObterUltimaVersaoAsync();
        if (release == null)
        {
            if (manual)
            {
                MessageBox.Show(this, "Não foi possível verificar a atualização. Verifique a internet e tente de novo.", "Verificar atualização", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            return;
        }
        Version? versaoNova = Atualizacao.VersaoDaTag(release.Tag);
        if (versaoNova == null || versaoNova <= Atualizacao.VersaoAtual())
        {
            if (manual)
            {
                MessageBox.Show(this, $"Você já está na versão mais recente ({Atualizacao.VersaoAtual().ToString(3)}).", "Verificar atualização", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            return;
        }
        Registrar($"Atualização disponível: versão {versaoNova.ToString(3)}.");
        MessageBoxResult resposta = MessageBox.Show(
            this,
            $"Nova versão {versaoNova} disponível. Deseja atualizar agora?",
            "Atualização disponível",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        if (resposta != MessageBoxResult.Yes)
        {
            SetStatus("Atualização adiada para outro dia.");
            return;
        }
        SetStatus("Baixando atualização. Aguarde um momento.");
        int ultimo = -1;
        var progresso = new Progress<int>(porcentagem =>
        {
            if (porcentagem != ultimo)
            {
                ultimo = porcentagem;
                SetStatus($"Baixando atualização... {porcentagem}%. Aguarde um momento.");
            }
        });
        string? caminhoZip = await Atualizacao.BaixarAsync(release, progresso);
        if (caminhoZip == null)
        {
            SetStatus("Não foi possível baixar a atualização. Verifique a internet e tente de novo outro dia.");
            return;
        }
        if (!Atualizacao.IniciarAtualizador(caminhoZip))
        {
            SetStatus("Não foi possível iniciar o atualizador. A atualização não foi aplicada.");
            return;
        }
        SetStatus("Atualização baixada. Fechando para atualizar e abrir de novo.");
        Close();
    }

    // Fechamento limpo, conserto da versão 0.1.11: quando o
    // programa é fechado com o celular conectado, primeiro
    // desconecta, espera o Windows terminar de desfazer a
    // sessão de áudio e só então fecha. Antes, ele desconectava
    // e saía na mesma hora, e a sessão velha ficava para trás:
    // ao abrir de novo, a reconexão automática agarrava o ponto
    // de áudio velho e o som ficava mudo.
    protected override async void OnClosing(CancelEventArgs e)
    {
        if (_cleanCloseStarted)
        {
            base.OnClosing(e);
            return;
        }

        if (_connection != null)
        {
            e.Cancel = true;
            _cleanCloseStarted = true;
            // Tentativa automática, versão 0.1.26: marca o pedido
            // de desconectar, para nenhuma tentativa automática
            // reconectar durante o fechamento.
            _desconectarPedido = true;
            DisconnectInternal();
            SetStatus("Fechando. Aguarde um momento.");
            await Task.Delay(ReconnectSettleDelayMs);
            Close();
            return;
        }

        base.OnClosing(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        DisconnectInternal();
        base.OnClosed(e);
    }

    // ---------- Lista de aparelhos ----------

    private async void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        await RefreshDeviceListAsync();
        DevicesListBox.Focus();
    }

    // Clicar ou escolher um item só seleciona, e NÃO muda o status.
    // Mudar o status a cada seleção fazia o NVDA misturar a fala
    // da lista ("iPhone, 2 de 2") com a fala do status, e ficava
    // confuso. O status só muda ao conectar, desconectar ou
    // atualizar a lista, e ao conectar diz só "iPhone conectado.",
    // sem frase extra. A lista em si já anuncia o nome e a posição
    // do item. Conectar continua com Enter ou duplo clique na lista.
    // A seleção só atualiza os botões, para habilitar Reconectar.
    private void DevicesListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdateButtons();
    }

    private async void DevicesListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DevicesListBox.SelectedItem is PairedDevice device)
        {
            await ConnectAsync(device, "duplo clique na lista");
        }
    }

    private async void DevicesListBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DevicesListBox.SelectedItem is PairedDevice device)
        {
            e.Handled = true;
            await ConnectAsync(device, "Enter na lista");
        }
    }

    private async Task RefreshDeviceListAsync()
    {
        SetStatus("Atualizando a lista de aparelhos. Aguarde.");

        try
        {
            // CORREÇÃO IMPORTANTE (versão 0.1.3): a lista certa é a
            // do AudioPlaybackConnection.GetDeviceSelector, como
            // diz a documentação da Microsoft. O seletor de
            // pareamento Bluetooth comum devolve aparelhos em geral,
            // com um Id que o TryCreateFromId não aceita para áudio,
            // e por isso conectar não fazia nada.
            // A lista de áudio só mostra aparelhos que oferecem
            // áudio Bluetooth (A2DP). Por isso, no iPhone, antes
            // de atualizar a lista, é preciso conectar o iPhone
            // ao PC em Ajustes, Bluetooth, tocando no nome do PC.
            var audioDevices = await DeviceInformation.FindAllAsync(
                AudioPlaybackConnection.GetDeviceSelector());

            // Lista de pareados, só como alternativa e para o
            // diagnóstico no status, quando a lista de áudio
            // estiver vazia.
            var pairedDevices = await DeviceInformation.FindAllAsync(
                BluetoothDevice.GetDeviceSelectorFromPairingState(true));

            string? selectedId = (DevicesListBox.SelectedItem as PairedDevice)?.Id;

            var byName = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            foreach (var d in audioDevices)
            {
                if (!byName.TryGetValue(d.Name, out var ids))
                {
                    ids = new List<string>();
                    byName[d.Name] = ids;
                }
                ids.Add(d.Id);
            }
            foreach (var d in pairedDevices)
            {
                if (!byName.TryGetValue(d.Name, out var ids))
                {
                    ids = new List<string>();
                    byName[d.Name] = ids;
                }
                if (!ids.Contains(d.Id))
                {
                    ids.Add(d.Id);
                }
            }

            var ordered = byName
                .Select(kv => new PairedDevice(kv.Key, kv.Value))
                .OrderBy(d => d.Name)
                .ToList();
            if (_connectedDevice != null)
            {
                var stillConnected = ordered.FirstOrDefault(d => d.CandidateIds.Intersect(_connectedDevice.CandidateIds).Any());
                if (stillConnected != null)
                {
                    stillConnected.IsConnected = true;
                    _connectedDevice = stillConnected;
                }
            }
            DevicesListBox.ItemsSource = ordered;

            if (!string.IsNullOrEmpty(selectedId))
            {
                DevicesListBox.SelectedItem = ordered.FirstOrDefault(d => d.CandidateIds.Contains(selectedId));
            }

            if (ordered.Count == 0)
            {
                SetStatus("Nenhum aparelho com áudio Bluetooth encontrado. No celular, abra Ajustes ou Configurações, Bluetooth, toque no nome do computador para conectar, depois pressione Atualizar lista.");
            }
            else if (audioDevices.Count == 0)
            {
                string pairedNames = string.Join(", ", pairedDevices.Select(d => d.Name));
                SetStatus($"Lista atualizada. Nenhum aparelho com áudio Bluetooth encontrado, mas encontrei estes pareados: {pairedNames}. No celular, abra Ajustes ou Configurações, Bluetooth, toque no nome do computador para conectar, depois pressione Atualizar lista.");
            }
            else if (ordered.Count == 1)
            {
                SetStatus("Lista atualizada. 1 aparelho com áudio Bluetooth encontrado. Escolha o aparelho na lista e pressione Conectar, ou Enter na lista.");
                DevicesListBox.SelectedIndex = 0;
            }
            else
            {
                SetStatus($"Lista atualizada. {ordered.Count} aparelhos encontrados. Escolha um aparelho na lista e pressione Conectar, ou Enter na lista.");
            }
            Registrar($"Lista atualizada: {ordered.Count} aparelho(s).");
        }
        catch (Exception ex)
        {
            SetStatus($"Não foi possível listar os aparelhos: {ex.Message} Verifique se o computador tem Bluetooth e se ele está ligado.");
            Registrar($"Erro ao listar aparelhos: {ex.Message}");
        }
    }

    // ---------- Conectar e desconectar ----------

    private async void ConnectButton_Click(object sender, RoutedEventArgs e)
    {
        if (DevicesListBox.SelectedItem is PairedDevice device)
        {
            await ConnectAsync(device, "botão Conectar (Alt+C)");
        }
        else
        {
            SetStatus("Escolha um aparelho na lista antes de pressionar Conectar.");
            DevicesListBox.Focus();
        }
    }

    private async Task ConnectAsync(PairedDevice device, string motivo = "conexão", bool tentativaAutomatica = false)
    {
        if (_isConnecting)
        {
            // Conserto da versão 0.1.11: não engolir em silêncio
            // o Reconectar pressionado durante uma conexão em
            // andamento. Avisa no status que já está conectando.
            SetStatus("Já estou conectando. Aguarde um momento e tente de novo.");
            return;
        }

        // Tentativa automática, versão 0.1.26: cada conexão
        // pedida pelo usuário (ou pela reconexão automática ao
        // abrir) começa com zero tentativas automáticas e sem
        // pedido de desconectar; só as tentativas automáticas
        // aumentam o contador.
        if (!tentativaAutomatica)
        {
            _tentativasAutomaticas = 0;
            _desconectarPedido = false;
        }

        _isConnecting = true;
        UpdateButtons();

        if (_connection != null)
        {
            DisconnectInternal();
            // Versão 0.1.15: espera simples de 2 segundos depois
            // de desconectar. A espera pelo evento Closed da
            // 0.1.14 deixou tudo lento e não resolveu o mudo.
            SetStatus($"Desconectando de {device.Name}. Aguarde um momento.");
            await Task.Delay(ReconnectSettleDelayMs);
            // Tentativa automática, versão 0.1.26: o usuário
            // pode ter pedido para desconectar (Alt+D) ou
            // fechar o programa (Alt+F4) durante esta espera.
            // Nesse caso, não conecta de novo.
            if (_cleanCloseStarted || _desconectarPedido)
            {
                SetStatus("Desconectado.");
                return;
            }
        }

        SetStatus($"Conectando a {device.Name}. Aguarde.");
        Registrar($"Tentando conectar a {device.Name} ({motivo}).");

        // Diagnóstico, versão 0.1.21: mede quanto tempo a
        // conexão leva, do começo até o fim.
        var cronometro = Stopwatch.StartNew();

        try
        {
            // Versão 0.1.16: antes de conectar, busca o Id atual
            // do aparelho direto no Windows, em vez de usar só o
            // Id guardado na lista de quando o programa abriu.
            // O Windows pode deixar para trás o ponto de áudio
            // da sessão antiga; o Id novo é o da sessão atual.
            // Se não achar, usa os Ids guardados como antes.
            // Versão 0.1.15: conectar uma vez só, sem fechar e
            // abrir de novo por dentro. O fechar-e-abrir (laço
            // da versão 0.1.6) dobrava os ciclos de desconectar
            // e conectar e nunca foi confirmado que ajudava; o
            // teste mostrou que o mudo varia a cada tentativa,
            // então cada conexão nova é uma chance nova, e se
            // ficar mudo é só tentar de novo com Alt+E.
            var idsParaTentar = new List<string>();
            string? idAtual = await ObterIdAtualAsync(device.Name);
            if (!string.IsNullOrEmpty(idAtual))
            {
                idsParaTentar.Add(idAtual);
            }
            foreach (string idGuardado in device.CandidateIds)
            {
                if (!idsParaTentar.Contains(idGuardado))
                {
                    idsParaTentar.Add(idGuardado);
                }
            }

            // Diagnóstico, versão 0.1.24: registra os Ids de
            // conexão considerados na tentativa.
            RegistrarPontosConsiderados(idsParaTentar, idAtual);

            AudioPlaybackConnection? connection = null;
            string? idUsado = null;
            foreach (string candidateId in idsParaTentar)
            {
                connection = AudioPlaybackConnection.TryCreateFromId(candidateId);
                if (connection != null)
                {
                    idUsado = candidateId;
                    break;
                }
            }
            if (connection == null)
            {
                SetStatus($"Não foi possível criar a conexão com {device.Name}. Esse aparelho pode não oferecer áudio Bluetooth, A2DP, ou pode não estar conectado. No celular, abra Ajustes ou Configurações, Bluetooth, toque no nome do computador para conectar, depois pressione Atualizar lista e tente de novo.");
                Registrar($"Não foi possível criar a conexão com {device.Name}.");
                return;
            }

            connection.StateChanged += Connection_StateChanged;
            _connection = connection;
            _connectedDevice = device;

            await connection.StartAsync();

            var openResult = await connection.OpenAsync();
            if (openResult.Status != AudioPlaybackConnectionOpenResultStatus.Success)
            {
                string reason = openResult.Status switch
                {
                    AudioPlaybackConnectionOpenResultStatus.RequestTimedOut => "tempo esgotado",
                    AudioPlaybackConnectionOpenResultStatus.DeniedBySystem => "negado pelo sistema",
                    AudioPlaybackConnectionOpenResultStatus.UnknownFailure => "falha desconhecida",
                    _ => "falha na conexão",
                };
                DisconnectInternal();
                SetStatus($"Não foi possível conectar a {device.Name}. Motivo: {reason}. Verifique se o celular está pareado e com o Bluetooth ligado, e tente de novo.");
                Registrar($"Falha ao conectar a {device.Name}: {reason}.");
                return;
            }

            MarkConnected(device);
            SetStatus($"{device.Name} conectado.");
            Registrar($"{device.Name} conectado.");
            // Diagnóstico, versão 0.1.24: registra qual Id de
            // conexão foi usado e quanto tempo a conexão levou,
            // e começa a leitura do nível de áudio da saída
            // padrão em segundo plano. O ponto de áudio do
            // aparelho não é mais procurado: o log da 0.1.23
            // mostrou que o iPhone não tem ponto de áudio no
            // Windows. A lista completa de pontos só é registrada
            // ao abrir o programa, porque ela não muda ao
            // conectar.
            if (idUsado != null)
            {
                Registrar($"Ponto usado: {DiagnosticoAudio.IdCurto(idUsado)}. Tempo para conectar: {cronometro.Elapsed.TotalSeconds:F1} s.");
                // Tentativa automática, versão 0.1.26: mede o
                // nível de som e, se estiver mudo, tenta de novo
                // sozinho, no máximo 2 vezes. Roda em segundo
                // plano, sem travar a tela.
                _ = VerificarAudioDepoisDeConectarAsync(device);
            }
            // Diagnóstico: depois de conectar, registra de novo
            // a saída padrão, para ver se conectar o aparelho
            // muda alguma coisa no Windows.
            RegistrarSaidaPadrao("Saída de som padrão do Windows depois de conectar");
            _config.LastDeviceId = device.Id;
            _config.LastDeviceName = device.Name;
            SaveConfig();
        }
        catch (Exception ex)
        {
            DisconnectInternal();
            SetStatus($"Erro ao conectar a {device.Name}: {ex.Message}");
            Registrar($"Erro ao conectar a {device.Name}: {ex.Message}");
        }
        finally
        {
            _isConnecting = false;
            UpdateButtons();
        }
    }

    private void DisconnectButton_Click(object sender, RoutedEventArgs e)
    {
        // Tentativa automática, versão 0.1.26: marca o pedido de
        // desconectar, para nenhuma tentativa automática
        // reconectar depois que o usuário pediu para desconectar.
        _desconectarPedido = true;
        string? nome = _connectedDevice?.Name;
        DisconnectInternal();
        if (!string.IsNullOrEmpty(nome))
        {
            Registrar($"Desconectado de {nome}.");
        }
        SetStatus("Desconectado.");
        DevicesListBox.Focus();
    }

    // Reconectar, sem reiniciar o Bluetooth.
    // O Alex descobriu testando: quando o áudio fica mudo, dar
    // Enter na lista já faz o som voltar. O Enter chama o
    // ConnectAsync, que já tem a correção: fecha a primeira
    // conexão e abre de novo uma vez, 1,2 segundo depois.
    // Este botão faz exatamente a mesma coisa, com um nome
    // claro e um atalho próprio, Alt mais E, para quem não
    // quiser procurar o Enter na lista. Ele desconecta e
    // conecta de novo no aparelho escolhido, ou no aparelho
    // que já estava conectado.
    private async void ReconnectButton_Click(object sender, RoutedEventArgs e)
    {
        PairedDevice? device = DevicesListBox.SelectedItem as PairedDevice ?? _connectedDevice;
        if (device == null)
        {
            SetStatus("Escolha um aparelho na lista antes de pressionar Reconectar.");
            DevicesListBox.Focus();
            return;
        }

        await ConnectAsync(device, "Reconectar (Alt+E)");
    }

    private void DisconnectInternal()
    {
        if (_connection != null)
        {
            try
            {
                _connection.StateChanged -= Connection_StateChanged;
                _connection.Dispose();
            }
            catch
            {
                // Desconectar não pode travar o programa.
            }
            finally
            {
                _connection = null;
                _connectedDevice = null;
                MarkConnected(null);
            }
        }

        UpdateButtons();
    }

    // Busca o Id atual do aparelho de áudio direto no Windows.
    // Versão 0.1.16: o Id guardado na lista pode ser o ponto de
    // áudio da sessão antiga, que o Windows deixou para trás;
    // buscando de novo na hora de conectar, o programa tenta
    // primeiro o ponto atual. Se der qualquer erro, devolve
    // nulo e o ConnectAsync usa os Ids guardados como antes.
    private async Task<string?> ObterIdAtualAsync(string nomeAparelho)
    {
        try
        {
            var audioDevices = await DeviceInformation.FindAllAsync(
                AudioPlaybackConnection.GetDeviceSelector());
            var atual = audioDevices.FirstOrDefault(d =>
                string.Equals(d.Name, nomeAparelho, StringComparison.OrdinalIgnoreCase));
            return atual?.Id;
        }
        catch
        {
            return null;
        }
    }

    // O evento pode chegar fora da thread da tela.
    // Por isso toda atualização de tela passa pelo Dispatcher.
    private void Connection_StateChanged(AudioPlaybackConnection sender, object args)
    {
        Dispatcher.Invoke(() =>
        {
            if (sender.State == AudioPlaybackConnectionState.Opened)
            {
                MarkConnected(_connectedDevice);
                SetStatus($"{_connectedDevice?.Name ?? "Aparelho"} conectado.");
            }
            else if (sender.State == AudioPlaybackConnectionState.Closed)
            {
                if (_connection == sender)
                {
                    _connection = null;
                    _connectedDevice = null;
                    MarkConnected(null);
                    SetStatus("Conexão fechada. O celular desconectou ou o áudio parou. Pressione Conectar para tentar de novo.");
                    Registrar("Conexão fechada.");
                    UpdateButtons();
                }
            }
            else
            {
                SetStatus("Estado da conexão desconhecido. Pressione Desconectar e depois Conectar para tentar de novo.");
            }
        });
    }

    // ---------- Botões e status ----------

    private void UpdateButtons()
    {
        bool connected = _connection != null;
        ConnectButton.IsEnabled = !connected && !_isConnecting;
        DisconnectButton.IsEnabled = connected;
        ReconnectButton.IsEnabled =
            DevicesListBox.SelectedItem is PairedDevice || _connectedDevice != null;
        // O Reconectar fica habilitado mesmo durante uma conexão
        // em andamento, para o Alt+E chegar ao ConnectAsync e
        // avisar "Já estou conectando" em vez de ser engolido
        // em silêncio. Conserto da versão 0.1.11.
        RefreshButton.IsEnabled = !_isConnecting;
        // A lista NUNCA fica desabilitada, nem quando conectado.
        // Foi um erro travar a lista ao conectar: o usuário perdia
        // a lista no Tab e não via qual aparelho estava conectado.
        // A lista continua navegável, e o aparelho conectado é
        // marcado com " - conectado" no nome.
        DevicesListBox.IsEnabled = true;
    }

    private void MarkConnected(PairedDevice? device)
    {
        foreach (var item in DevicesListBox.Items.OfType<PairedDevice>())
        {
            item.IsConnected = device != null && item == device;
        }
    }

    private void SetStatus(string message)
    {
        // O texto sempre traz a informação em palavras,
        // nunca só por cor. O LiveSetting Polite no XAML
        // faz o leitor de tela anunciar a mudança, e o
        // evento LiveRegionChanged abaixo força o anúncio
        // no NVDA e no JAWS, que nem sempre anunciam só
        // pela mudança do texto.
        StatusTextBlock.Text = "Status: " + message;
        try
        {
            var peer = UIElementAutomationPeer.FromElement(StatusTextBlock)
                ?? UIElementAutomationPeer.CreatePeerForElement(StatusTextBlock);
            peer?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }
        catch
        {
            // Se o anúncio falhar, o texto continua na tela.
        }
    }

    // ---------- Menu, versão 0.1.18 ----------

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F1)
        {
            e.Handled = true;
            MostrarAtalhos();
        }
        else if (e.Key == Key.F2)
        {
            e.Handled = true;
            MostrarGuiaDeUso();
        }
    }

    private void AtalhosMenuItem_Click(object sender, RoutedEventArgs e) => MostrarAtalhos();

    private void MostrarAtalhos()
    {
        Dialogos.MostrarTexto(this, "Teclas de atalho",
            "Teclas de atalho\n\n" +
            "- Alt: abrir o menu.\n" +
            "- F1: mostrar esta lista de atalhos.\n" +
            "- F2: mostrar o guia de uso.\n" +
            "- Alt mais A: Atualizar lista.\n" +
            "- Alt mais C: Conectar ao aparelho escolhido.\n" +
            "- Alt mais D: Desconectar.\n" +
            "- Alt mais E: Reconectar.\n" +
            "- Enter, na lista: Conectar ao aparelho escolhido.\n" +
            "- Setas para cima e para baixo, na lista: escolher um aparelho.\n" +
            "- Tab: passar de um botão para o outro.");
    }

    private void GuiaMenuItem_Click(object sender, RoutedEventArgs e) => MostrarGuiaDeUso();

    private void MostrarGuiaDeUso()
    {
        Dialogos.MostrarTexto(this, "Guia de uso",
            "Guia de uso\n\n" +
            "1. Primeiro, pareie o celular com o computador em Configurações, Bluetooth e dispositivos, no Windows. No celular, abra Ajustes (iPhone) ou Configurações (Android), Bluetooth, e toque no nome do computador para conectar o celular ao PC. Ele precisa aparecer como Conectado, não só Pareado.\n" +
            "2. Abra o programa e pressione Alt mais A para atualizar a lista.\n" +
            "3. Use as setas para cima e para baixo para escolher o celular na lista.\n" +
            "4. Pressione Alt mais C para Conectar, ou Enter na lista.\n" +
            "5. Se a caixa 'Reconectar automaticamente ao abrir' estiver marcada, é só aguardar que o programa conecta sozinho ao último aparelho usado, sem apertar nada.\n" +
            "6. Toque uma música no celular. O som vai sair nas caixas do computador.\n" +
            "7. Se o áudio ficar mudo, o programa tenta sozinho até duas vezes, e o som geralmente volta sem você apertar nada. Se mesmo assim não voltar, pressione Alt mais E para Reconectar.\n" +
            "8. Para desconectar, pressione Alt mais D. Para fechar o programa, desconecte primeiro e depois feche com Alt mais F4.\n\n" +
            "Os detalhes completos estão no arquivo Leia-me.txt, na pasta do programa.");
    }

    private async void VerificarAtualizacaoMenuItem_Click(object sender, RoutedEventArgs e)
    {
        await VerificarAtualizacaoAsync(manual: true);
    }

    private void GerarLogsMenuItem_Click(object sender, RoutedEventArgs e)
    {
        string textoLog = GerarTextoLog();
        var dialogo = new SaveFileDialog
        {
            Title = "Salvar arquivo de registro",
            DefaultExt = ".txt",
            Filter = "Arquivo de texto (*.txt)|*.txt",
            FileName = $"logs-{DateTime.Now:yyyy-MM-dd}.txt",
        };
        bool? resultado = dialogo.ShowDialog(this);
        if (resultado != true || string.IsNullOrWhiteSpace(dialogo.FileName))
        {
            return;
        }
        try
        {
            File.WriteAllText(dialogo.FileName, textoLog);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Não foi possível salvar o arquivo de registro: {ex.Message}", "Gerar logs", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        MessageBoxResult copiar = MessageBox.Show(this,
            $"Arquivo de registro salvo em {dialogo.FileName}.\nDeseja copiar o conteúdo do log para a área de transferência?",
            "Gerar logs",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        if (copiar == MessageBoxResult.Yes)
        {
            try
            {
                Clipboard.SetText(textoLog);
                MessageBox.Show(this, "Conteúdo do log copiado para a área de transferência.", "Gerar logs", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch
            {
                MessageBox.Show(this, "Não foi possível copiar o conteúdo do log.", "Gerar logs", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }

    private string GerarTextoLog()
    {
        var linhas = new List<string>
        {
            "Receptor de Áudio Bluetooth - Acessível",
            $"Versão: {Atualizacao.VersaoAtual().ToString(3)}",
            $"Data e hora: {DateTime.Now:dd/MM/yyyy HH:mm:ss}",
            $"Windows: {Environment.OSVersion.VersionString}",
            "",
            "Aparelhos pareados na lista:",
        };
        var aparelhos = DevicesListBox.Items.OfType<PairedDevice>().ToList();
        if (aparelhos.Count == 0)
        {
            linhas.Add("- (lista vazia)");
        }
        else
        {
            foreach (var aparelho in aparelhos)
            {
                linhas.Add($"- {aparelho.DisplayName}");
            }
        }
        linhas.Add("");
        linhas.Add("Registro desta sessão:");
        if (_registro.Count == 0)
        {
            linhas.Add("- (nada registrado ainda)");
        }
        else
        {
            linhas.AddRange(_registro);
        }
        return string.Join(Environment.NewLine, linhas);
    }

    private void GitHubMenuItem_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "https://github.com/alex-j-oliveira/ReceptorAudioAcessivel/releases/latest",
                UseShellExecute = true,
            });
        }
        catch (Exception ex)
        {
            SetStatus($"Não foi possível abrir a página do projeto no GitHub: {ex.Message}");
        }
    }

    private void SobreMenuItem_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show(this,
            $"Receptor de Áudio Bluetooth - Acessível\nVersão {Atualizacao.VersaoAtual().ToString(3)}\nCriado por Alex Oliveira\nPrograma gratuito, feito para a comunidade de pessoas cegas e com baixa visão.",
            "Sobre",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    // ---------- Configuração local ----------

    private void AutoReconnectCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppressConfigSave)
        {
            return;
        }

        _config.AutoReconnect = AutoReconnectCheckBox.IsChecked == true;
        SaveConfig();
    }

    private void LoadConfig()
    {
        try
        {
            if (File.Exists(_configPath))
            {
                string json = File.ReadAllText(_configPath);
                _config = JsonSerializer.Deserialize<AppConfig>(json) ?? new AppConfig();
            }
        }
        catch
        {
            // Se o arquivo estiver danificado, começa com a configuração padrão.
            _config = new AppConfig();
        }
    }

    private void SaveConfig()
    {
        try
        {
            string? folder = Path.GetDirectoryName(_configPath);
            if (!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
            }

            string json = JsonSerializer.Serialize(_config, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_configPath, json);
        }
        catch
        {
            // Não travar a conexão só porque não deu para salvar a configuração.
        }
    }
}
