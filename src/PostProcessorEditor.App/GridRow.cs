namespace PostProcessorEditor;

public sealed class GridRow
{
    public string A { get; set; } = "";
    public string B { get; set; } = "";
    public string C { get; set; } = "";
    public string D { get; set; } = "";
    public string E { get; set; } = "";
    public string F { get; set; } = "";
    public string G { get; set; } = "";
    public string Body { get; set; } = "";
    public string OriginalValue { get; set; } = "";
    public object? Source { get; set; }
    public object? Owner { get; set; }

    public bool Matches(string query)
    {
        return A.Contains(query, StringComparison.OrdinalIgnoreCase)
            || B.Contains(query, StringComparison.OrdinalIgnoreCase)
            || C.Contains(query, StringComparison.OrdinalIgnoreCase)
            || D.Contains(query, StringComparison.OrdinalIgnoreCase)
            || E.Contains(query, StringComparison.OrdinalIgnoreCase)
            || F.Contains(query, StringComparison.OrdinalIgnoreCase)
            || Body.Contains(query, StringComparison.OrdinalIgnoreCase);
    }
}
