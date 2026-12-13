namespace PostProcessorEditor;

public sealed class DefDocument
{
    public string Newline { get; set; } = "\r\n";
    public string Prefix { get; set; } = "";
    public string Suffix { get; set; } = "";
    public List<Chunk> Chunks { get; } = [];
    public TextFiles.Payload Encoding { get; set; } = new();

    public abstract class Chunk
    {
        public string Original { get; set; } = "";
        public bool Dirty { get; set; }
        public abstract string Emit(string newline);
    }

    public sealed class RawChunk : Chunk
    {
        public override string Emit(string newline) => Original;
    }

    public sealed class FormatChunk : Chunk
    {
        public string Indent { get; set; } = "  ";
        public string Name { get; set; } = "";
        public string Picture { get; set; } = "";
        public bool Quoted { get; set; } = true;

        public override string Emit(string newline)
        {
            if (!Dirty)
                return Original;
            var picture = Quoted ? "\"" + Picture.Replace("\"", "", StringComparison.Ordinal) + "\"" : Picture;
            return Indent + "FORMAT " + Name + " " + picture + newline;
        }
    }

    public sealed class AddressChunk : Chunk
    {
        public string Indent { get; set; } = "  ";
        public string Name { get; set; } = "";
        public List<string> Interior { get; } = [];

        public override string Emit(string newline)
        {
            if (!Dirty)
                return Original;
            var sb = new StringBuilder();
            sb.Append(Indent).Append("ADDRESS ").Append(Name).Append(newline);
            sb.Append(Indent).Append('{').Append(newline);
            foreach (var line in Interior)
                sb.Append(line).Append(newline);
            sb.Append(Indent).Append('}').Append(newline);
            return sb.ToString();
        }

        public string Field(string key)
        {
            foreach (var line in Interior)
            {
                var trimmed = line.Trim();
                if (trimmed.Equals(key, StringComparison.Ordinal) || trimmed.StartsWith(key + " ", StringComparison.Ordinal) || trimmed.StartsWith(key + "\t", StringComparison.Ordinal))
                    return trimmed.Length <= key.Length ? "" : trimmed[(key.Length)..].Trim();
            }

            return "";
        }

        public void SetField(string key, string value)
        {
            var index = -1;
            for (var i = 0; i < Interior.Count; i++)
            {
                var trimmed = Interior[i].TrimStart();
                if (trimmed.Equals(key, StringComparison.Ordinal) || trimmed.StartsWith(key + " ", StringComparison.Ordinal) || trimmed.StartsWith(key + "\t", StringComparison.Ordinal))
                {
                    index = i;
                    break;
                }
            }

            if (value.Length == 0)
            {
                if (index >= 0)
                {
                    Interior.RemoveAt(index);
                    Dirty = true;
                }

                return;
            }

            var line = "      " + key.PadRight(12) + value;
            if (index >= 0)
            {
                if (Interior[index] == line)
                    return;
                Interior[index] = line;
            }
            else
            {
                Interior.Add(line);
            }

            Dirty = true;
        }
    }

    public sealed class BlockChunk : Chunk
    {
        public string Indent { get; set; } = "  ";
        public string Name { get; set; } = "";
        public string Body { get; set; } = "";

        public override string Emit(string newline)
        {
            if (!Dirty)
                return Original;
            var body = Body;
            if (body.Length > 0 && !body.EndsWith('\n'))
                body += newline;
            return Indent + "BLOCK_TEMPLATE " + Name + newline + Indent + "{" + newline + body + Indent + "}" + newline;
        }
    }

    public IEnumerable<FormatChunk> Formats => Chunks.OfType<FormatChunk>();
    public IEnumerable<AddressChunk> Addresses => Chunks.OfType<AddressChunk>();
    public IEnumerable<BlockChunk> Blocks => Chunks.OfType<BlockChunk>();

    public string Machine
    {
        get
        {
            var match = Regex.Match(Prefix, @"(?m)^MACHINE\s+(\S+)");
            return match.Success ? match.Groups[1].Value : "";
        }
        set
        {
            var machineLine = new Regex(@"(?m)^MACHINE\s+\S+");
            if (machineLine.IsMatch(Prefix))
                Prefix = machineLine.Replace(Prefix, "MACHINE  " + value.Trim(), 1);
            else
                Prefix = "MACHINE  " + value.Trim() + Newline + Prefix;
        }
    }

    public string Compose()
    {
        var sb = new StringBuilder();
        sb.Append(Prefix);
        foreach (var chunk in Chunks)
            sb.Append(chunk.Emit(Newline));
        sb.Append(Suffix);
        return sb.ToString();
    }

    public void AddFormat(string name, string picture)
    {
        var chunk = new FormatChunk { Name = name.Trim(), Picture = picture.Trim(), Dirty = true, Quoted = true };
        var index = LastIndex<FormatChunk>();
        Chunks.Insert(index < 0 ? FirstIndex<AddressChunk>() is var a && a >= 0 ? a : Chunks.Count : index + 1, chunk);
    }

    public void AddAddress(string name)
    {
        var chunk = new AddressChunk { Name = name.Trim(), Dirty = true };
        chunk.Interior.Add("      FORMAT      Coordinate");
        chunk.Interior.Add("      FORCE       off");
        chunk.Interior.Add("      LEADER      \"X\"");
        var index = LastIndex<AddressChunk>();
        Chunks.Insert(index < 0 ? FirstIndex<BlockChunk>() is var b && b >= 0 ? b : Chunks.Count : index + 1, chunk);
    }

    public void AddBlock(string name, string body)
    {
        Chunks.Add(new BlockChunk { Name = name.Trim(), Body = body, Dirty = true });
    }

    public void Remove(Chunk chunk) => Chunks.Remove(chunk);

    int LastIndex<T>() where T : Chunk
    {
        for (var i = Chunks.Count - 1; i >= 0; i--)
        {
            if (Chunks[i] is T)
                return i;
        }

        return -1;
    }

    int FirstIndex<T>() where T : Chunk
    {
        for (var i = 0; i < Chunks.Count; i++)
        {
            if (Chunks[i] is T)
                return i;
        }

        return -1;
    }
}
