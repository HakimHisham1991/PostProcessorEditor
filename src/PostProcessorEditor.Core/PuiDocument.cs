namespace PostProcessorEditor;

public sealed class PuiDocument
{
    public string Newline { get; set; } = "\r\n";
    public string Version { get; set; } = "";
    public List<Piece> Pieces { get; } = [];
    public TextFiles.Payload Encoding { get; set; } = new();

    public abstract class Piece
    {
        public string Text { get; set; } = "";
    }

    public sealed class Literal : Piece;

    public sealed class Section : Piece
    {
        public string Name { get; set; } = "";
        public string Body { get; set; } = "";
        public string StartMarker { get; set; } = "";
        public string EndMarker { get; set; } = "";
        public bool BodyDirty { get; set; }

        public void Flush()
        {
            if (!BodyDirty)
                return;
            var body = Body;
            if (body.Length > 0 && !body.EndsWith('\n'))
                body += StartMarker.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
            Text = StartMarker + body + EndMarker;
            BodyDirty = false;
            Body = body;
        }
    }

    public Section? Find(string name)
    {
        foreach (var piece in Pieces)
        {
            if (piece is Section section && section.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
                return section;
        }

        return null;
    }

    public Section Add(string name, string body)
    {
        var newline = Newline;
        var section = new Section
        {
            Name = name,
            Body = body.EndsWith('\n') ? body : body + newline,
            StartMarker = "## " + name + " START" + newline,
            EndMarker = "## " + name + " END" + newline,
            BodyDirty = true
        };
        Pieces.Add(section);
        return section;
    }

    public string Compose()
    {
        foreach (var piece in Pieces)
        {
            if (piece is Section section)
                section.Flush();
        }

        var sb = new StringBuilder();
        foreach (var piece in Pieces)
            sb.Append(piece.Text);
        return sb.ToString();
    }
}
