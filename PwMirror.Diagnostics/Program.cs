using System.Diagnostics;
using System.Globalization;
using PwMirror.Windows.MemoryReader;

return Run(args);

static int Run(string[] args)
{
    if (args.Length == 3 &&
        string.Equals(args[0], "region", StringComparison.OrdinalIgnoreCase))
    {
        return DescribeRegion(args[1], args[2]);
    }

    if (args.Length != 2 ||
        !int.TryParse(args[0], NumberStyles.None, CultureInfo.InvariantCulture, out var processId) ||
        processId <= 0 ||
        string.IsNullOrWhiteSpace(args[1]))
    {
        Console.Error.WriteLine("Uso: PwMirror.Diagnostics <PID> <nick-conhecido>");
        Console.Error.WriteLine("     PwMirror.Diagnostics region <PID> <endereço-hex>");
        Console.Error.WriteLine("A ferramenta somente lê regiões acessíveis e não persiste o nick.");
        return 2;
    }

    try
    {
        var options = new ProcessMemoryScanOptions();

        Console.WriteLine($"Iniciando diagnóstico somente leitura no PID {processId}.");
        Console.WriteLine("O valor pesquisado não será exibido nem gravado.");

        foreach (var encoding in Enum.GetValues<ProcessMemoryTextEncoding>())
        {
            var result = ProcessMemoryStringScanner.Find(processId, args[1], encoding, options);
            Console.WriteLine();
            Console.WriteLine($"Encoding: {encoding}");
            Console.WriteLine($"Bytes lidos: {result.BytesRead:N0}");
            Console.WriteLine($"Falhas de leitura: {result.ReadFailures:N0}");
            Console.WriteLine($"Busca limitada: {(result.WasLimited ? "sim" : "não")}");
            Console.WriteLine($"Ocorrências: {result.Matches.Count:N0}");

            foreach (var match in result.Matches)
            {
                Console.WriteLine($"  {match.AddressHex}");
            }
        }

        Console.WriteLine();
        Console.WriteLine("Uma ocorrência isolada não é um offset validado.");
        return 0;
    }
    catch (Exception exception) when (
        exception is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
    {
        Console.Error.WriteLine($"Falha no diagnóstico: {exception.Message}");
        return 1;
    }
}

static int DescribeRegion(string processIdText, string addressText)
{
    if (!int.TryParse(
            processIdText,
            NumberStyles.None,
            CultureInfo.InvariantCulture,
            out var processId) ||
        processId <= 0 ||
        !TryParseAddress(addressText, out var address))
    {
        Console.Error.WriteLine("Uso: PwMirror.Diagnostics region <PID> <endereço-hex>");
        return 2;
    }

    try
    {
        var region = ProcessMemoryStringScanner.DescribeRegion(processId, address);
        Console.WriteLine($"Endereço:       0x{region.Address:X}");
        Console.WriteLine($"Base da região: 0x{region.BaseAddress:X}");
        Console.WriteLine($"Base alocação:  0x{region.AllocationBase:X}");
        Console.WriteLine($"Tamanho região: {region.RegionSize:N0} bytes");
        Console.WriteLine($"Estado:         0x{region.State:X}");
        Console.WriteLine($"Proteção:       0x{region.Protection:X}");
        Console.WriteLine($"Tipo:           {FormatMemoryType(region.Type)} (0x{region.Type:X})");
        Console.WriteLine($"Módulo:         {FindContainingModule(processId, address) ?? "nenhum"}");
        return 0;
    }
    catch (Exception exception) when (
        exception is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
    {
        Console.Error.WriteLine($"Falha no diagnóstico: {exception.Message}");
        return 1;
    }
}

static bool TryParseAddress(string text, out nuint address)
{
    var normalized = text.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
        ? text[2..]
        : text;

    if (ulong.TryParse(
            normalized,
            NumberStyles.AllowHexSpecifier,
            CultureInfo.InvariantCulture,
            out var parsed) &&
        (nuint.Size == sizeof(ulong) || parsed <= uint.MaxValue))
    {
        address = (nuint)parsed;
        return true;
    }

    address = 0;
    return false;
}

static string FormatMemoryType(uint type) => type switch
{
    0x0002_0000 => "MEM_PRIVATE",
    0x0004_0000 => "MEM_MAPPED",
    0x0100_0000 => "MEM_IMAGE",
    _ => "desconhecido"
};

static string? FindContainingModule(int processId, nuint address)
{
    using var process = Process.GetProcessById(processId);

    foreach (ProcessModule module in process.Modules)
    {
        var moduleBase = (nuint)module.BaseAddress;
        var moduleEnd = moduleBase + (nuint)module.ModuleMemorySize;
        if (address >= moduleBase && address < moduleEnd)
        {
            return module.ModuleName;
        }
    }

    return null;
}
