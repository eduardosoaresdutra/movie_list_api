namespace MovieList.Domain;

// An uploaded picture. The type comes from the first bytes of the file, not from what the
// browser says it is, so a web page cannot be uploaded as an image and served to friends.
public sealed record ImageFile(string ContentType, byte[] Content)
{
    public const int MaxBytes = 2 * 1024 * 1024;

    public static ImageFile? FromBytes(byte[] content) =>
        TypeOf(content) is { } type ? new ImageFile(type, content) : null;

    private static string? TypeOf(ReadOnlySpan<byte> bytes)
    {
        if (bytes.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF])) return "image/jpeg";
        if (bytes.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A])) return "image/png";
        if (bytes.StartsWith("GIF87a"u8) || bytes.StartsWith("GIF89a"u8)) return "image/gif";
        if (bytes.Length >= 12 && bytes.StartsWith("RIFF"u8) && bytes[8..12].SequenceEqual("WEBP"u8)) return "image/webp";
        return null;
    }
}
