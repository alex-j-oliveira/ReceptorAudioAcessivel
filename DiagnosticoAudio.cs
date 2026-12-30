using System;
using System.Runtime.InteropServices;

namespace ReceptorAudioAcessivel;

// Diagnóstico de áudio, versão 0.1.22: lê o estado do ponto de
// áudio e o nível de som (medidor de pico) direto na API de
// áudio do Windows (Core Audio), sem pacotes externos e sem
// internet. Tudo aqui é só leitura e protegido: se qualquer
// leitura falhar, devolve nulo e quem chamou registra a falha
// no log, sem travar o programa nem atrapalhar a conexão.
//
// Correção da 0.1.22: os Ids que o programa usa para conectar
// (CandidateIds) são Ids do AudioPlaybackConnection, e NÃO são
// Ids do Core Audio. O Id atual termina em "}\SNK" e o Id
// guardado é um endereço Bluetooth; nenhum dos dois tem o
// pedaço "{0.0.1.00000000}.", então a 0.1.21 nunca conseguiu
// achar o ponto e tudo vinha como "não foi possível ler". Por
// isso o diagnóstico agora procura o ponto de áudio de verdade
// pelo NOME do aparelho: lista todos os pontos de reprodução
// do Windows, lê o nome amigável de cada um e pega o que tem
// o nome do aparelho conectado. O Id do Core Audio de verdade
// usa "{0.0.1.00000000}." (e não "{0.0.0.00000000}.", como a
// 0.1.21 procurava).
//
// Correção da 0.1.23: a 0.1.22 procurava o ponto só entre os
// pontos de reprodução (saída), mas o ponto do iPhone não
// estava lá nem com o iPhone conectado — o som do celular
// entra no computador, então o ponto dele deve ser de captura
// (entrada). Agora o diagnóstico lista os pontos de saída E
// de entrada, e procura o aparelho nos dois.
//
// Mudança da 0.1.24: o log da 0.1.23 mostrou a resposta
// decisiva — a lista completa de 25 pontos é IDÊNTICA antes
// e depois de conectar o iPhone, e NENHUM se chama iPhone.
// O receptor A2DP não cria ponto de áudio no Windows: o som
// do celular vai direto para a saída padrão. Por isso a
// procura do ponto pelo nome do aparelho acabou aqui (o
// método ResolverPontoPorNome foi removido), e o nível de som
// agora é medido na saída padrão do Windows, em vez do ponto
// do aparelho. A lista completa de pontos continua sendo
// registrada, mas só ao abrir o programa, porque ela não muda
// ao conectar.
internal static class DiagnosticoAudio
{
    private enum EDataFlow
    {
        eRender = 0,
        eCapture = 1,
        eAll = 2,
    }

    private enum ERole
    {
        eConsole = 0,
        eMultimedia = 1,
        eCommunications = 2,
    }

    private const int CLSCTX_ALL = 0x17;

    // Todos os estados: Ativo (1), Desativado (2), Ausente (4)
    // e Desconectado (8).
    private const int DEVICE_STATE_ALL = 0xF;

    private static readonly Guid CLSID_MMDeviceEnumerator =
        new("BCDE0395-E52F-467C-8E3D-C4579291692E");

    private static readonly Guid IID_IAudioMeterInformation =
        new("C02216F6-8C67-4B5B-9D00-D008E73E0064");

    // Chave da propriedade com o nome amigável do ponto de
    // áudio (PKEY_Device_FriendlyName).
    private static readonly Guid FMTID_DeviceFriendlyName =
        new("A45C254E-DF1C-4EFD-8020-67D146A850E0");
    private const int PID_DeviceFriendlyName = 14;

    [ComImport]
    [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceEnumerator
    {
        [PreserveSig]
        int EnumAudioEndpoints(EDataFlow dataFlow, int dwStateMask, out IMMDeviceCollection ppDevices);

        [PreserveSig]
        int GetDefaultAudioEndpoint(EDataFlow dataFlow, ERole role, out IMMDevice ppEndpoint);

        [PreserveSig]
        int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string pwstrId, out IMMDevice ppDevice);

        [PreserveSig]
        int RegisterEndpointNotificationCallback(IntPtr pClient);

        [PreserveSig]
        int UnregisterEndpointNotificationCallback(IntPtr pClient);
    }

    [ComImport]
    [Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceCollection
    {
        [PreserveSig]
        int GetCount(out int pcDevices);

        [PreserveSig]
        int Item(int nDevice, out IMMDevice ppDevice);
    }

    [ComImport]
    [Guid("D666063F-1587-4E43-81F1-B948E807363F")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        [PreserveSig]
        int Activate(
            [MarshalAs(UnmanagedType.LPStruct)] Guid iid,
            int dwClsCtx,
            IntPtr pActivationParams,
            [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);

        [PreserveSig]
        int OpenPropertyStore(int stgmAccess, out IntPtr ppProperties);

        [PreserveSig]
        int GetId([MarshalAs(UnmanagedType.LPWStr)] out string ppstrId);

        [PreserveSig]
        int GetState(out int pdwState);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PropertyKey
    {
        public Guid fmtid;
        public int pid;
    }

    // Variante de propriedade do Windows. Só o que este
    // diagnóstico usa: o tipo (vt) e, quando é texto, o
    // ponteiro da cadeia de caracteres (VT_LPWSTR = 31).
    [StructLayout(LayoutKind.Explicit)]
    private struct PropVariant
    {
        [FieldOffset(0)]
        public ushort vt;

        [FieldOffset(8)]
        public IntPtr pwszVal;
    }

    [ComImport]
    [Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPropertyStore
    {
        [PreserveSig]
        int GetCount(out int cProps);

        [PreserveSig]
        int GetAt(int iProp, out PropertyKey pkey);

        [PreserveSig]
        int GetValue(ref PropertyKey key, out PropVariant pv);

        [PreserveSig]
        int SetValue(ref PropertyKey key, ref PropVariant propvar);

        [PreserveSig]
        int Commit();
    }

    [ComImport]
    [Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioMeterInformation
    {
        [PreserveSig]
        int GetPeakValue(out float pfPeak);

        [PreserveSig]
        int GetMeteringChannelCount(out int pnChannelCount);

        [PreserveSig]
        int GetChannelsPeakValues(int u32ChannelCount, [Out] float[] afPeakValues);

        [PreserveSig]
        int QueryHardwareSupport(out int pdwHardwareSupportMask);
    }

    [DllImport("ole32.dll")]
    private static extern int PropVariantClear(ref PropVariant pvar);

    private static IMMDeviceEnumerator? CriarEnumerador()
    {
        try
        {
            Type? tipo = Type.GetTypeFromCLSID(CLSID_MMDeviceEnumerator);
            if (tipo == null)
            {
                return null;
            }
            return Activator.CreateInstance(tipo) as IMMDeviceEnumerator;
        }
        catch
        {
            return null;
        }
    }

    // Abre um ponto de áudio pelo Id do Core Audio. Devolve
    // nulo se não der para abrir. Quem chamou libera o objeto.
    private static IMMDevice? AbrirDispositivo(string idMm)
    {
        IMMDeviceEnumerator? enumerador = CriarEnumerador();
        if (enumerador == null)
        {
            return null;
        }
        try
        {
            int hr = enumerador.GetDevice(idMm, out IMMDevice? device);
            if (hr != 0 || device == null)
            {
                return null;
            }
            return device;
        }
        catch
        {
            return null;
        }
        finally
        {
            Marshal.ReleaseComObject(enumerador);
        }
    }

    // Extrai o Id do Core Audio ("{0.0.1.00000000}.{guid}")
    // de dentro de um Id maior do Windows. Devolve nulo se
    // não achar. Os Ids de verdade usam "{0.0.1.00000000}.";
    // a 0.1.21 procurava só "{0.0.0.00000000}.", que não existe.
    public static string? IdMm(string swdId)
    {
        if (string.IsNullOrEmpty(swdId))
        {
            return null;
        }
        foreach (string prefixo in new[] { "{0.0.1.00000000}.", "{0.0.0.00000000}." })
        {
            int inicio = swdId.IndexOf(prefixo, StringComparison.OrdinalIgnoreCase);
            if (inicio < 0)
            {
                continue;
            }
            int fim = swdId.IndexOf('}', inicio);
            if (fim < 0)
            {
                return null;
            }
            return swdId.Substring(inicio, fim - inicio + 1);
        }
        return null;
    }

    // Aceita tanto um Id do Core Audio já pronto (começa com
    // "{0.0.") quanto um Id maior do Windows, de onde extrai
    // o pedaço do Core Audio. Devolve nulo se não for nenhum
    // dos dois, como acontece com os Ids de conexão Bluetooth.
    private static string? NormalizarIdMm(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return null;
        }
        if (id.StartsWith("{0.0.", StringComparison.OrdinalIgnoreCase) && id.IndexOf('}') > 0)
        {
            return id;
        }
        return IdMm(id);
    }

    // Só o guid entre chaves, para o log ficar curto e legível.
    // Se não der para extrair, devolve o fim do Id.
    public static string IdCurto(string swdId)
    {
        string? mm = NormalizarIdMm(swdId);
        if (mm != null)
        {
            int ponto = mm.LastIndexOf('.');
            if (ponto >= 0 && ponto + 1 < mm.Length)
            {
                return mm.Substring(ponto + 1);
            }
            return mm;
        }
        if (swdId.Length > 40)
        {
            return "..." + swdId.Substring(swdId.Length - 40);
        }
        return swdId;
    }

    // Nome amigável de um ponto de áudio, lido do Windows.
    // Devolve nulo se não der para ler.
    private static string? NomeAmigavel(IMMDevice device)
    {
        IntPtr lojaPtr = IntPtr.Zero;
        PropVariant valor = default;
        bool valorLido = false;
        try
        {
            int hr = device.OpenPropertyStore(0, out lojaPtr);
            if (hr != 0 || lojaPtr == IntPtr.Zero)
            {
                return null;
            }
            var loja = (IPropertyStore)Marshal.GetObjectForIUnknown(lojaPtr);
            var chave = new PropertyKey { fmtid = FMTID_DeviceFriendlyName, pid = PID_DeviceFriendlyName };
            hr = loja.GetValue(ref chave, out valor);
            if (hr != 0)
            {
                return null;
            }
            valorLido = true;
            if (valor.vt != 31 || valor.pwszVal == IntPtr.Zero)
            {
                return null;
            }
            return Marshal.PtrToStringUni(valor.pwszVal);
        }
        catch
        {
            return null;
        }
        finally
        {
            if (valorLido)
            {
                PropVariantClear(ref valor);
            }
            if (lojaPtr != IntPtr.Zero)
            {
                Marshal.Release(lojaPtr);
            }
        }
    }

    // Nome amigável de um ponto de áudio, pelo Id do Core
    // Audio. Devolve nulo se não der para ler.
    public static string? NomeAmigavel(string idMm)
    {
        string? id = NormalizarIdMm(idMm);
        if (id == null)
        {
            return null;
        }
        IMMDevice? device = AbrirDispositivo(id);
        if (device == null)
        {
            return null;
        }
        try
        {
            return NomeAmigavel(device);
        }
        finally
        {
            Marshal.ReleaseComObject(device);
        }
    }

    // Um ponto de áudio do Windows, para o log: nome amigável,
    // fluxo ("saída" ou "entrada"), estado e Id do Core Audio.
    public sealed record PontoAudio(string Nome, string Fluxo, string Estado, string IdMm);

    // Dados crus de um ponto de áudio, para uso interno.
    private sealed record PontoCru(string IdMm, string Nome, int Estado, EDataFlow Fluxo);

    // Texto do estado de um ponto, a partir do número do Windows.
    public static string TextoEstado(int estado)
    {
        return estado switch
        {
            1 => "Ativo",
            2 => "Desativado",
            4 => "Ausente",
            8 => "Desconectado",
            _ => $"desconhecido ({estado})",
        };
    }

    // Lista todos os pontos de áudio do Windows, de saída e
    // de entrada, todos os estados. Um ponto com problema é
    // pulado, sem impedir os outros. Nunca lança exceção.
    private static List<PontoCru> EnumerarPontosCrus()
    {
        var pontos = new List<PontoCru>();
        IMMDeviceEnumerator? enumerador = CriarEnumerador();
        if (enumerador == null)
        {
            return pontos;
        }
        try
        {
            foreach (EDataFlow fluxo in new[] { EDataFlow.eRender, EDataFlow.eCapture })
            {
                IMMDeviceCollection? colecao = null;
                try
                {
                    int hr = enumerador.EnumAudioEndpoints(fluxo, DEVICE_STATE_ALL, out colecao);
                    if (hr != 0 || colecao == null)
                    {
                        continue;
                    }
                    hr = colecao.GetCount(out int total);
                    if (hr != 0)
                    {
                        continue;
                    }
                    for (int i = 0; i < total; i++)
                    {
                        IMMDevice? device = null;
                        try
                        {
                            hr = colecao.Item(i, out device);
                            if (hr != 0 || device == null)
                            {
                                continue;
                            }
                            string? nome = NomeAmigavel(device);
                            if (string.IsNullOrEmpty(nome))
                            {
                                continue;
                            }
                            hr = device.GetState(out int estado);
                            if (hr != 0)
                            {
                                estado = int.MaxValue;
                            }
                            hr = device.GetId(out string id);
                            if (hr != 0 || string.IsNullOrEmpty(id))
                            {
                                continue;
                            }
                            pontos.Add(new PontoCru(id, nome, estado, fluxo));
                        }
                        catch
                        {
                            // Um ponto com problema não impede os outros.
                        }
                        finally
                        {
                            if (device != null)
                            {
                                Marshal.ReleaseComObject(device);
                            }
                        }
                    }
                }
                finally
                {
                    if (colecao != null)
                    {
                        Marshal.ReleaseComObject(colecao);
                    }
                }
            }
        }
        catch
        {
            // A lista nunca pode travar o programa.
        }
        finally
        {
            Marshal.ReleaseComObject(enumerador);
        }
        return pontos;
    }

    // Lista todos os pontos de áudio do Windows: saída e
    // entrada, todos os estados. Devolve uma lista vazia se
    // não der para ler nada.
    public static List<PontoAudio> ListarPontos()
    {
        var lista = new List<PontoAudio>();
        try
        {
            foreach (var ponto in EnumerarPontosCrus())
            {
                lista.Add(new PontoAudio(
                    ponto.Nome,
                    ponto.Fluxo == EDataFlow.eRender ? "saída" : "entrada",
                    TextoEstado(ponto.Estado),
                    ponto.IdMm));
            }
        }
        catch
        {
            // A lista nunca pode travar o programa.
        }
        return lista;
    }

    // Estado do ponto: Ativo, Desativado, Ausente ou
    // Desconectado. Recebe o Id do Core Audio (ou um Id maior
    // do Windows, de onde o pedaço é extraído). Devolve nulo
    // se não der para ler.
    public static string? EstadoDoPonto(string id)
    {
        string? idMm = NormalizarIdMm(id);
        if (idMm == null)
        {
            return null;
        }
        IMMDevice? device = AbrirDispositivo(idMm);
        if (device == null)
        {
            return null;
        }
        try
        {
            int hr = device.GetState(out int estado);
            if (hr != 0)
            {
                return null;
            }
            return TextoEstado(estado);
        }
        catch
        {
            return null;
        }
        finally
        {
            Marshal.ReleaseComObject(device);
        }
    }

    // Nível de pico atual do ponto, de 0 a 1. Recebe o Id do
    // Core Audio (ou um Id maior do Windows, de onde o pedaço
    // é extraído). Devolve nulo se não der para ler o medidor.
    // Zero com o celular tocando quer dizer que o áudio não
    // está chegando no ponto.
    public static float? PicoAtual(string id)
    {
        string? idMm = NormalizarIdMm(id);
        if (idMm == null)
        {
            return null;
        }
        IMMDevice? device = AbrirDispositivo(idMm);
        if (device == null)
        {
            return null;
        }
        object? medidorObj = null;
        try
        {
            int hr = device.Activate(IID_IAudioMeterInformation, CLSCTX_ALL, IntPtr.Zero, out medidorObj);
            if (hr != 0 || medidorObj is not IAudioMeterInformation medidor)
            {
                return null;
            }
            hr = medidor.GetPeakValue(out float pico);
            if (hr != 0)
            {
                return null;
            }
            return pico;
        }
        catch
        {
            return null;
        }
        finally
        {
            if (medidorObj != null)
            {
                Marshal.ReleaseComObject(medidorObj);
            }
            Marshal.ReleaseComObject(device);
        }
    }

    // Id do Core Audio da saída de som padrão do Windows
    // (reprodução, multimídia). Devolve nulo se não der para ler.
    public static string? IdPadraoRender()
    {
        IMMDeviceEnumerator? enumerador = CriarEnumerador();
        if (enumerador == null)
        {
            return null;
        }
        IMMDevice? device = null;
        try
        {
            int hr = enumerador.GetDefaultAudioEndpoint(EDataFlow.eRender, ERole.eMultimedia, out device);
            if (hr != 0 || device == null)
            {
                return null;
            }
            hr = device.GetId(out string id);
            if (hr != 0)
            {
                return null;
            }
            return id;
        }
        catch
        {
            return null;
        }
        finally
        {
            if (device != null)
            {
                Marshal.ReleaseComObject(device);
            }
            Marshal.ReleaseComObject(enumerador);
        }
    }
}
