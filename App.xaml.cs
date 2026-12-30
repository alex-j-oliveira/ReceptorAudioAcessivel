using System.Threading;
using System.Windows;

namespace ReceptorAudioAcessivel;

public partial class App : System.Windows.Application
{
    // Versão 0.1.36: só uma cópia do programa pode rodar. Antes,
    // dava para abrir o programa duas vezes sem perceber (o leitor
    // de tela não mostra que ele já está aberto, e as duas janelas
    // têm o mesmo título), e a segunda cópia segurava os arquivos
    // do programa. Quando o atualizador tentava trocar os arquivos,
    // não conseguia trocar os 4 principais e a atualização falhava
    // três vezes seguidas — e cada tentativa abria mais uma cópia.
    // O Mutex fica preso enquanto o processo vive; se o programa
    // fechar (mesmo matando o processo), o Windows solta ele
    // sozinho, então não fica travado para a próxima abertura.
    private Mutex? _mutexInstanciaUnica;

    protected override void OnStartup(StartupEventArgs e)
    {
        _mutexInstanciaUnica = new Mutex(true, "ReceptorAudioAcessivel", out bool criadoAgora);
        if (!criadoAgora)
        {
            _mutexInstanciaUnica.Dispose();
            _mutexInstanciaUnica = null;
            MessageBox.Show(
                "O programa já está aberto.",
                "Receptor de Áudio Bluetooth - Acessível",
                MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }
        base.OnStartup(e);
    }
}
