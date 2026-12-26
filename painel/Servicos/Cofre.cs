using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace AlfredoPainel.Servicos;

/// <summary>
/// Guarda o token do bot criptografado em disco.
///
/// Usa a DPAPI do Windows (CryptProtectData) amarrada à conta do usuário: o
/// arquivo só pode ser lido por este usuário, nesta máquina. Nem outro usuário
/// do mesmo PC consegue abrir. Não existe chave para vazar, porque a chave é
/// derivada das credenciais da conta pelo próprio Windows.
///
/// A API vem por P/Invoke em vez do pacote NuGet System.Security.Cryptography
/// .ProtectedData, para o app não depender de restauração de pacotes.
/// </summary>
public static class Cofre
{
    private static readonly string Pasta = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "Alfredo");

    private static readonly string Arquivo = Path.Combine(Pasta, "token.dat");

    /// <summary>Entropia extra: dois arquivos de apps diferentes não se confundem.</summary>
    private static readonly byte[] Tempero = Encoding.UTF8.GetBytes("Alfredo.Mordomo.v2");

    public static bool TemToken => File.Exists(Arquivo);

    public static void Guardar(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
            throw new ArgumentException(T("Token vazio."), nameof(token));

        Directory.CreateDirectory(Pasta);
        var cifrado = Proteger(Encoding.UTF8.GetBytes(token.Trim()));
        File.WriteAllBytes(Arquivo, cifrado);
    }

    /// <summary>Devolve o token, ou null se não houver nenhum guardado.</summary>
    public static string? Ler()
    {
        if (!File.Exists(Arquivo)) return null;

        try
        {
            var bytes = Desproteger(File.ReadAllBytes(Arquivo));
            return Encoding.UTF8.GetString(bytes);
        }
        catch
        {
            // Arquivo corrompido, ou copiado de outra máquina/usuário.
            return null;
        }
    }

    public static void Esquecer()
    {
        if (File.Exists(Arquivo)) File.Delete(Arquivo);
    }

    /// <summary>Mostra só o suficiente para a pessoa reconhecer qual token é.</summary>
    public static string Mascarar(string? token)
    {
        if (string.IsNullOrEmpty(token)) return "nenhum";
        if (token.Length <= 12) return new string('•', token.Length);
        return $"{token[..6]}{new string('•', 20)}{token[^4..]}";
    }

    // ------------------------------------------------------------ DPAPI

    private const uint CRYPTPROTECT_UI_FORBIDDEN = 0x1;

    [StructLayout(LayoutKind.Sequential)]
    private struct DATA_BLOB
    {
        public int cbData;
        public IntPtr pbData;
    }

    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CryptProtectData(
        ref DATA_BLOB pDataIn, string? szDataDescr, ref DATA_BLOB pOptionalEntropy,
        IntPtr pvReserved, IntPtr pPromptStruct, uint dwFlags, ref DATA_BLOB pDataOut);

    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CryptUnprotectData(
        ref DATA_BLOB pDataIn, IntPtr ppszDataDescr, ref DATA_BLOB pOptionalEntropy,
        IntPtr pvReserved, IntPtr pPromptStruct, uint dwFlags, ref DATA_BLOB pDataOut);

    [DllImport("kernel32.dll")]
    private static extern IntPtr LocalFree(IntPtr hMem);

    private static DATA_BLOB ParaBlob(byte[] dados)
    {
        var blob = new DATA_BLOB { cbData = dados.Length, pbData = Marshal.AllocHGlobal(dados.Length) };
        Marshal.Copy(dados, 0, blob.pbData, dados.Length);
        return blob;
    }

    private static byte[] DoBlob(DATA_BLOB blob)
    {
        var dados = new byte[blob.cbData];
        Marshal.Copy(blob.pbData, dados, 0, blob.cbData);
        return dados;
    }

    private static byte[] Proteger(byte[] claro) => Transformar(claro, proteger: true);
    private static byte[] Desproteger(byte[] cifrado) => Transformar(cifrado, proteger: false);

    private static byte[] Transformar(byte[] entrada, bool proteger)
    {
        var blobEntrada = ParaBlob(entrada);
        var blobTempero = ParaBlob(Tempero);
        var blobSaida = new DATA_BLOB();

        try
        {
            var ok = proteger
                ? CryptProtectData(ref blobEntrada, "Alfredo", ref blobTempero,
                    IntPtr.Zero, IntPtr.Zero, CRYPTPROTECT_UI_FORBIDDEN, ref blobSaida)
                : CryptUnprotectData(ref blobEntrada, IntPtr.Zero, ref blobTempero,
                    IntPtr.Zero, IntPtr.Zero, CRYPTPROTECT_UI_FORBIDDEN, ref blobSaida);

            if (!ok)
                throw new InvalidOperationException(
                    T("DPAPI falhou (erro {0}).", Marshal.GetLastWin32Error()));

            return DoBlob(blobSaida);
        }
        finally
        {
            if (blobEntrada.pbData != IntPtr.Zero) Marshal.FreeHGlobal(blobEntrada.pbData);
            if (blobTempero.pbData != IntPtr.Zero) Marshal.FreeHGlobal(blobTempero.pbData);
            if (blobSaida.pbData != IntPtr.Zero) LocalFree(blobSaida.pbData);
        }
    }
}
