using System.Diagnostics;
using System.Globalization;
using PwMirror.Core.Models;
using PwMirror.Windows.InputSender;
using PwMirror.Windows.MemoryReader;
using PwMirror.Windows.ProcessManager;

return Run(args);

static int Run(string[] args)
{
    if (args.Length == 3 &&
        string.Equals(args[0], "input", StringComparison.OrdinalIgnoreCase))
    {
        return RunInputProbe(args[1], args[2]);
    }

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
        Console.Error.WriteLine("     PwMirror.Diagnostics input <PID> <Space|F1-F8|1-9>");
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

static int RunInputProbe(string processIdText, string keyText)
{
    if (!int.TryParse(
            processIdText,
            NumberStyles.None,
            CultureInfo.InvariantCulture,
            out var processId) ||
        processId <= 0 ||
        !TryParseMirrorKey(keyText, out var key))
    {
        Console.Error.WriteLine("Uso: PwMirror.Diagnostics input <PID> <Space|F1-F8|1-9>");
        return 2;
    }

    try
    {
        using var process = Process.GetProcessById(processId);
        var processCatalog = new SystemProcessCatalog();
        var snapshots = processCatalog
            .FindByNamesAsync([process.ProcessName])
            .AsTask()
            .GetAwaiter()
            .GetResult();
        var target = snapshots.SingleOrDefault(snapshot => snapshot.ProcessId == processId);

        if (target is null || target.WindowHandle == nint.Zero)
        {
            Console.Error.WriteLine($"Nenhum HWND utilizável foi encontrado para o PID {processId}.");
            return 1;
        }

        Console.WriteLine("PROBE EXPERIMENTAL: PostMessage WM_KEYDOWN/WM_KEYUP");
        Console.WriteLine($"PID:    {processId}");
        Console.WriteLine($"HWND:   0x{target.WindowHandle.ToInt64():X}");
        Console.WriteLine($"Título: {target.WindowTitle ?? "sem título"}");
        Console.WriteLine($"Tecla:  {FormatMirrorKey(key)}");

        var sender = new PostMessageInputSender();
        var keyDownResult = sender.SendKeyEvent(target.WindowHandle, key, KeyTransition.Down);
        if (!keyDownResult.Succeeded)
        {
            Console.Error.WriteLine(
                $"WM_KEYDOWN não foi enfileirado. Win32 error: {keyDownResult.NativeErrorCode}.");
            return 1;
        }

        Thread.Sleep(60);

        var keyUpResult = sender.SendKeyEvent(target.WindowHandle, key, KeyTransition.Up);
        if (!keyUpResult.Succeeded)
        {
            Console.Error.WriteLine(
                $"WM_KEYUP não foi enfileirado. Win32 error: {keyUpResult.NativeErrorCode}.");
            return 1;
        }

        Console.WriteLine("Mensagens enfileiradas. Isso NÃO confirma que o jogo processou a tecla.");
        Console.WriteLine("Confirme visualmente o efeito no cliente de destino em background.");
        return 0;
    }
    catch (Exception exception) when (
        exception is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
    {
        Console.Error.WriteLine($"Falha no probe de input: {exception.Message}");
        return 1;
    }
}

static bool TryParseMirrorKey(string text, out MirrorKey key)
{
    var normalized = text.Trim();
    if (string.Equals(normalized, "SpaceBar", StringComparison.OrdinalIgnoreCase))
    {
        normalized = "Space";
    }
    else if (normalized.Length == 1 && normalized[0] is >= '1' and <= '9')
    {
        normalized = $"D{normalized}";
    }

    return Enum.TryParse(normalized, ignoreCase: true, out key) &&
        Enum.IsDefined(key);
}

static string FormatMirrorKey(MirrorKey key) => key switch
{
    MirrorKey.Space => "SpaceBar",
    >= MirrorKey.D1 and <= MirrorKey.D9 => ((int)key - (int)MirrorKey.D1 + 1)
        .ToString(CultureInfo.InvariantCulture),
    _ => key.ToString()
};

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
