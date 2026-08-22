namespace PwMirror.Windows.MemoryReader;

public sealed record ProcessMemoryStringMatch(
    nuint Address,
    ProcessMemoryTextEncoding Encoding)
{
    public string AddressHex => $"0x{Address:X}";
}
