namespace PostProcessorEditor;

public static class TextFiles
{
    public sealed class Payload
    {
        public string Text { get; init; } = "";
        public bool Latin1 { get; init; }
        public bool Utf8Bom { get; init; }
        public string Newline { get; init; } = "\r\n";
    }

    public static Payload Read(string path)
    {
        var bytes = File.ReadAllBytes(path);
        var bom = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF;
        var start = bom ? 3 : 0;
        var utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
        string text;
        var latin1 = false;
        try
        {
            text = utf8.GetString(bytes, start, bytes.Length - start);
        }
        catch (DecoderFallbackException)
        {
            latin1 = true;
            text = Encoding.GetEncoding(1252).GetString(bytes);
        }

        var newline = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        return new Payload { Text = text, Latin1 = latin1, Utf8Bom = bom, Newline = newline };
    }

    public static void Write(string path, string text, Payload encoding)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        byte[] bytes;
        if (encoding.Latin1)
        {
            bytes = Encoding.GetEncoding(1252).GetBytes(text);
        }
        else
        {
            var raw = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(text);
            if (!encoding.Utf8Bom)
            {
                bytes = raw;
            }
            else
            {
                bytes = new byte[raw.Length + 3];
                bytes[0] = 0xEF;
                bytes[1] = 0xBB;
                bytes[2] = 0xBF;
                Buffer.BlockCopy(raw, 0, bytes, 3, raw.Length);
            }
        }

        File.WriteAllBytes(path, bytes);
    }

    public static string Canon(string text)
    {
        return text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\r", "\n", StringComparison.Ordinal).TrimEnd('\n');
    }

    public static string WithNewline(string text, string newline)
    {
        var canon = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\r", "\n", StringComparison.Ordinal);
        return newline == "\n" ? canon : canon.Replace("\n", newline, StringComparison.Ordinal);
    }
}
