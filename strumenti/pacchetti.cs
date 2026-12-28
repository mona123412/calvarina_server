// Crea i pacchetti del server da caricare nella release di GitHub.
//
// Uso, dalla cartella del repository:
//   dotnet run strumenti/pacchetti.cs                 tutti
//   dotnet run strumenti/pacchetti.cs linux-arm64     solo quelli indicati
//
// I nomi dei file sono quelli usati dal sito e non contengono la versione: così il link
// ".../releases/latest/download/<nome>" resta valido anche con le release future.

#:property PublishAot=false

using System.Diagnostics;
using System.Formats.Tar;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

const string PackageFolder = "calvarina-server";
const string Project = "src/Calvarina.Server/Calvarina.Server.csproj";
string[] allTargets = ["win-x64", "linux-x64", "linux-arm64"];

if (!File.Exists(Project) || !File.Exists("LICENSE"))
    return Fail("Lancia il comando dalla cartella del repository calvarina_server.");

var targets = args.Length > 0 ? args : allTargets;
if (targets.Except(allTargets).FirstOrDefault() is { } unknown)
    return Fail($"Destinazione sconosciuta: {unknown}. Valide: {string.Join(", ", allTargets)}");

var version = Dotnet($"msbuild {Project} -getProperty:Version").Trim();
var packages = Dotnet("nuget locals global-packages --list").Split(": ", 2)[1].Trim();
var output = Path.GetFullPath("publish/pacchetti");
Directory.CreateDirectory(output);
Console.WriteLine($"Calvarina server {version}");

foreach (var target in targets)
{
    var folder = Path.GetFullPath(Path.Combine("publish", "lavoro", target, PackageFolder));
    if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);

    Console.WriteLine($"- {target}: compilazione...");
    Dotnet($"publish {Project} -c Release -r {target} --self-contained -p:DebugType=none -p:DebugSymbols=false -o \"{folder}\"");

    AddDocuments(folder, target);
    CheckNoPersonalData(folder);

    bool windows = target.StartsWith("win");
    var archive = Path.Combine(output, $"calvarina-server-{target}{(windows ? ".zip" : ".tar.gz")}");
    File.Delete(archive);
    if (windows) ZipFile.CreateFromDirectory(folder, archive, CompressionLevel.SmallestSize, includeBaseDirectory: true);
    else CreateTarGz(folder, archive);
    Console.WriteLine($"  {Path.GetFileName(archive)}  {new FileInfo(archive).Length / 1_000_000.0:0.0} MB");
}

WriteChecksums();
Console.WriteLine($"Pronti in {output}");
return 0;

// ── Contenuto ──

void AddDocuments(string folder, string target)
{
    File.Copy("LICENSE", Path.Combine(folder, "LICENSE"));
    File.Copy("LICENZE-DI-TERZI.txt", Path.Combine(folder, "LICENZE-DI-TERZI.txt"));

    // Il pacchetto contiene .NET: vanno incluse le sue licenze, della stessa versione.
    using var config = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "Calvarina.Server.runtimeconfig.json")));
    var licenses = Directory.CreateDirectory(Path.Combine(folder, "licenze-dotnet")).FullName;
    foreach (var framework in config.RootElement.GetProperty("runtimeOptions").GetProperty("includedFrameworks").EnumerateArray())
    {
        var name = framework.GetProperty("name").GetString()!;
        var pack = Path.Combine(packages, $"{name}.runtime.{target}".ToLowerInvariant(), framework.GetProperty("version").GetString()!);
        foreach (var file in Directory.GetFiles(pack).Where(f => Path.GetFileName(f).StartsWith("LICENSE") || Path.GetFileName(f).StartsWith("THIRD-PARTY")))
            File.Copy(file, Path.Combine(licenses, $"{name}-{Path.GetFileName(file)}"));
    }
    if (Directory.GetFiles(licenses).Length == 0)
        throw new InvalidOperationException("Licenze di .NET non trovate.");

    bool windows = target.StartsWith("win");
    var start = windows
        ? "Fai doppio clic su Calvarina.Server.exe. Se Windows lo chiede, consenti l'accesso alle reti private."
        : "Da terminale, in questa cartella:  ./Calvarina.Server";
    var reader = windows ? "" : """

        LETTORE NFC USB (facoltativo)
          sudo apt install pcscd libpcsclite1
          sudo systemctl enable --now pcscd

        """;
    var text = $"""
        CALVARINA SERVER {version}
        Gestione partite softair

        AVVIO
          {start}
          Poi apri nel browser  http://localhost:5080
          Dagli altri dispositivi della stessa rete:  http://IP-DI-QUESTO-COMPUTER:5080

        PRIMA COSA DA FARE
          Imposta una password in Dashboard, Impostazioni. Finché manca, chiunque
          sia collegato alla stessa rete può gestire la partita.
        {reader}
        DATI
          Squadre, carte, password e storico stanno nella cartella "data".
          Per aggiornare: chiudi il server, copia "data" al sicuro, estrai la nuova
          versione sopra quella vecchia. Se avevi cambiato la porta, rimettila in
          appsettings.json.

        Guida e problemi:  https://mona123412.github.io/calvarina-sito/
        Codice sorgente:   https://github.com/mona123412/calvarina_server
        Licenza GPL-3.0, vedi LICENSE. Librerie usate: LICENZE-DI-TERZI.txt.

        """;
    text = text.ReplaceLineEndings(windows ? "\r\n" : "\n");
    File.WriteAllText(Path.Combine(folder, "LEGGIMI.txt"), text, new UTF8Encoding(windows)); // BOM: Blocco note
}

/// Il database vero dell'autore sta in src/Calvarina.Server/data: non deve mai finire in un pacchetto.
static void CheckNoPersonalData(string folder)
{
    var forbidden = Directory.EnumerateFileSystemEntries(folder, "*", SearchOption.AllDirectories)
        .FirstOrDefault(p => Path.GetFileName(p) == "data" || p.Contains(".db") || p.EndsWith("Development.json"));
    if (forbidden != null) throw new InvalidOperationException($"File da non distribuire nel pacchetto: {forbidden}");
}

// ── Archivi ──

/// I permessi si scrivono a mano: Windows non li conosce e senza "x" su Linux il server non parte.
static void CreateTarGz(string folder, string archive)
{
    const UnixFileMode normal = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead;
    const UnixFileMode executable = normal | UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;

    var root = Path.GetDirectoryName(folder)!;
    using var file = File.Create(archive);
    using var gzip = new GZipStream(file, CompressionLevel.SmallestSize);
    using var tar = new TarWriter(gzip, TarEntryFormat.Pax);

    var entries = Directory.EnumerateFileSystemEntries(folder, "*", SearchOption.AllDirectories)
        .Order(StringComparer.Ordinal).Prepend(folder);
    foreach (var path in entries)
    {
        var name = Path.GetRelativePath(root, path).Replace('\\', '/');
        if (Directory.Exists(path))
        {
            tar.WriteEntry(new PaxTarEntry(TarEntryType.Directory, name + "/") { Mode = executable });
            continue;
        }
        using var content = File.OpenRead(path);
        bool runnable = Path.GetFileName(path) is "Calvarina.Server" or "createdump";
        tar.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, name) { Mode = runnable ? executable : normal, DataStream = content });
    }
}

void WriteChecksums()
{
    var lines = Directory.GetFiles(output, "calvarina-server-*").Order(StringComparer.Ordinal).Select(path =>
    {
        using var stream = File.OpenRead(path);
        return $"{Convert.ToHexStringLower(SHA256.HashData(stream))}  {Path.GetFileName(path)}\n";
    });
    File.WriteAllText(Path.Combine(output, "SHA256SUMS.txt"), string.Concat(lines));
}

// ── Utilità ──

static string Dotnet(string arguments)
{
    using var process = Process.Start(new ProcessStartInfo("dotnet", arguments) { RedirectStandardOutput = true })!;
    var text = process.StandardOutput.ReadToEnd();
    process.WaitForExit();
    return process.ExitCode == 0 ? text : throw new InvalidOperationException($"dotnet {arguments}\n{text}");
}

static int Fail(string message)
{
    Console.Error.WriteLine(message);
    return 1;
}
