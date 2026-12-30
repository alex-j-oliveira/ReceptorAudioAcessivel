using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;

namespace ReceptorAudioAcessivel;

// Janelas pequenas e acessíveis da versão 0.1.20: lista de
// atalhos, guia de uso, colaboração e dica inicial. As janelas
// de texto abrem com o foco na lista, para ler linha por linha
// com as setas, e o Tab chega no botão OK. Enter e Esc fecham
// as janelas de texto.
public static class Dialogos
{
    // Janela só com um texto e um botão OK. O texto fica numa
    // lista, uma linha por item, como na 0.1.27 e na 0.1.30:
    // o leitor de tela anuncia a posição de cada linha ("item
    // de lista X de 11"), e isso fica, porque é o
    // comportamento normal do leitor de tela numa lista.
    // A versão 0.1.31 tentou trocar a lista por um campo de
    // edição só de leitura, igual ao campo de leitura do Open
    // Bible, para o leitor de tela falar só a linha, mas o
    // foco não chegava no campo e as setas só repetiam o
    // título da janela ("Teclas de atalho" no F1, "Guia de
    // uso" no F2) — o mesmo problema da 0.1.19, mesmo com o
    // foco dado depois da janela ativar. O campo de texto
    // falhou duas vezes pelo mesmo motivo, então a lista
    // voltou, igual à 0.1.30. Não tentar tirar a posição de
    // novo: as tentativas com lista especial (0.1.28 e 0.1.29)
    // quebraram o F1 e o F2, e o campo de texto (0.1.19 e
    // 0.1.31) não recebe o foco.
    public static void MostrarTexto(Window dono, string titulo, string texto)
    {
        var janela = new Window
        {
            Title = titulo,
            Owner = dono,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Width = 520,
            SizeToContent = SizeToContent.Height,
            MinWidth = 320,
            ResizeMode = ResizeMode.CanResize,
        };
        var painel = new StackPanel { Margin = new Thickness(16) };
        // Lista simples, uma linha por item, com as linhas do
        // texto separadas pela quebra de linha, incluindo as
        // linhas vazias, como na 0.1.30. As setas andam de
        // linha em linha, e o leitor de tela lê a linha e a
        // posição dela na lista.
        var lista = new ListBox
        {
            Height = 360,
            ItemsSource = texto.Split('\n'),
        };
        AutomationProperties.SetName(lista, titulo);
        painel.Children.Add(lista);
        var botaoOk = new Button
        {
            Content = "OK",
            Margin = new Thickness(0, 12, 0, 0),
            Padding = new Thickness(20, 8, 20, 8),
            HorizontalAlignment = HorizontalAlignment.Right,
            IsDefault = true,
            IsCancel = true,
        };
        botaoOk.Click += (_, _) => janela.Close();
        painel.Children.Add(botaoOk);
        janela.Content = painel;
        // O foco é dado na lista depois da janela ativar, com
        // o Dispatcher, e só na primeira ativação, para não
        // puxar o foco de volta se o usuário já foi para o
        // botão OK. Foco dado só no carregamento se perde
        // antes da janela ativar, e as setas passam a repetir
        // só o título.
        bool focoDado = false;
        janela.Activated += (_, _) =>
        {
            if (focoDado)
            {
                return;
            }
            focoDado = true;
            janela.Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
            {
                lista.SelectedIndex = 0;
                lista.Focus();
                Keyboard.Focus(lista);
            }));
        };
        janela.ShowDialog();
    }

    // Colaboração: texto com a chave Pix e botão para copiar.
    // A chave é passada como texto, para não ficar espalhada
    // no código, e é a mesma usada no menu Colabore conosco.
    // Versão 0.1.20: o botão de copiar não é mais o botão
    // padrão da janela, porque o botão padrão faz o leitor de
    // tela anunciar a tecla Enter ("retorno") depois do nome.
    // O nome acessível do botão é só "Copiar chave Pix".
    // O Enter continua funcionando, porque o botão já abre
    // com o foco nele.
    public static void MostrarColabore(Window dono, string chavePix)
    {
        var janela = new Window
        {
            Title = "Colabore conosco",
            Owner = dono,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Width = 520,
            SizeToContent = SizeToContent.Height,
            MinWidth = 320,
            ResizeMode = ResizeMode.CanResize,
        };
        var painel = new StackPanel { Margin = new Thickness(16) };
        var bloco = new TextBlock
        {
            Text = "O programa é totalmente gratuito, mas se você se sentir à vontade e quiser colaborar, segue a chave Pix: " + chavePix,
            TextWrapping = TextWrapping.Wrap,
        };
        painel.Children.Add(bloco);
        var botoes = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 12, 0, 0),
        };
        var botaoCopiar = new Button
        {
            Content = "Copiar chave Pix",
            Padding = new Thickness(16, 8, 16, 8),
            Margin = new Thickness(0, 0, 8, 0),
        };
        AutomationProperties.SetName(botaoCopiar, "Copiar chave Pix");
        botaoCopiar.Click += (_, _) =>
        {
            try
            {
                Clipboard.SetText(chavePix);
                MessageBox.Show(janela, "Chave Pix copiada para a área de transferência.", "Colabore conosco", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch
            {
                MessageBox.Show(janela, "Não foi possível copiar a chave Pix. A chave é: " + chavePix, "Colabore conosco", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        };
        var botaoFechar = new Button
        {
            Content = "Fechar",
            Padding = new Thickness(16, 8, 16, 8),
            IsCancel = true,
        };
        botaoFechar.Click += (_, _) => janela.Close();
        botoes.Children.Add(botaoCopiar);
        botoes.Children.Add(botaoFechar);
        painel.Children.Add(botoes);
        janela.Content = painel;
        janela.Loaded += (_, _) => botaoCopiar.Focus();
        janela.ShowDialog();
    }

    // Dica inicial: texto curto com F1 e F2 e uma caixa para
    // não mostrar mais. Devolve verdadeiro quando a caixa foi
    // marcada, para guardar a escolha nas configurações.
    public static bool MostrarDicaInicial(Window dono)
    {
        bool naoMostrar = false;
        var janela = new Window
        {
            Title = "Bem-vindo!",
            Owner = dono,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Width = 480,
            SizeToContent = SizeToContent.Height,
            MinWidth = 320,
            ResizeMode = ResizeMode.CanResize,
        };
        var painel = new StackPanel { Margin = new Thickness(16) };
        var bloco = new TextBlock
        {
            Text = "Bem-vindo ao Receptor de Áudio Bluetooth! Pressione F1 para ver as teclas de atalho e F2 para o guia de uso.",
            TextWrapping = TextWrapping.Wrap,
        };
        painel.Children.Add(bloco);
        var caixa = new CheckBox
        {
            Content = "Não mostrar esta mensagem novamente",
            Margin = new Thickness(0, 12, 0, 0),
        };
        painel.Children.Add(caixa);
        var botaoOk = new Button
        {
            Content = "OK",
            Margin = new Thickness(0, 12, 0, 0),
            Padding = new Thickness(20, 8, 20, 8),
            HorizontalAlignment = HorizontalAlignment.Right,
            IsDefault = true,
            IsCancel = true,
        };
        botaoOk.Click += (_, _) =>
        {
            naoMostrar = caixa.IsChecked == true;
            janela.Close();
        };
        painel.Children.Add(botaoOk);
        janela.Content = painel;
        janela.Loaded += (_, _) => botaoOk.Focus();
        janela.ShowDialog();
        return naoMostrar;
    }
}
