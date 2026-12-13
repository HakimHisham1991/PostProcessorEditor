namespace PostProcessorEditor;

public sealed record RotaryAxisPlane(string Plane, RotaryAxisPlane.Vector Normal)
{
    public const string Other = "Other";
    public static IReadOnlyList<string> Choices { get; } = Array.AsReadOnly(new[] { "XY", "YZ", "ZX", Other });
    public bool IsOther => Plane.Equals(Other, StringComparison.OrdinalIgnoreCase);

    public readonly record struct Vector(string I, string J, string K)
    {
        public bool IsValid =>
            IsComponent(I, out var i) && IsComponent(J, out var j) && IsComponent(K, out var k) &&
            (i != 0 || j != 0 || k != 0);

        static bool IsComponent(string text, out double value) =>
            double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && double.IsFinite(value);
    }

    public static RotaryAxisPlane Default(int axis)
    {
        _ = Prefix(axis);
        var plane = axis == 4 ? "ZX" : "XY";
        return new(plane, NormalFor(plane));
    }

    public static RotaryAxisPlane Read(IEnumerable<PuiCodec.Pair> pairs, TclDocument tcl, int axis)
    {
        var prefix = Prefix(axis);
        string? ReadValue(string suffix)
        {
            var variable = prefix + suffix;
            var value = pairs.FirstOrDefault(pair => pair.Key == "$" + variable)?.Value;
            return string.IsNullOrWhiteSpace(value) ? tcl.ReadFirstQuotedValue(variable) : value;
        }

        var i = ReadValue("vector(0)");
        var j = ReadValue("vector(1)");
        var k = ReadValue("vector(2)");
        var normal = new Vector(i ?? "", j ?? "", k ?? "");
        var storedPlane = ReadValue("plane")?.Trim();
        var plane = Choices.FirstOrDefault(item => item.Equals(storedPlane, StringComparison.OrdinalIgnoreCase));
        if (plane == null)
            plane = normal.IsValid ? InferPlane(normal) : Default(axis).Plane;
        if (plane != Other)
        {
            var preset = NormalFor(plane);
            normal = new Vector(i ?? preset.I, j ?? preset.J, k ?? preset.K);
        }
        return new(plane, normal);
    }

    public static void Apply(List<PuiCodec.Pair> pairs, TclDocument tcl, int axis, RotaryAxisPlane original, RotaryAxisPlane selected)
    {
        if (!selected.IsOther && selected.Plane == original.Plane)
            return;

        var prefix = Prefix(axis);
        var normal = selected.IsOther ? selected.Normal : NormalFor(selected.Plane);
        if (!normal.IsValid)
            throw new ArgumentException("The plane normal must contain three finite numbers and cannot be all zero.", nameof(selected));
        (string Variable, string Value)[] declarations =
        [
            (prefix + "plane", selected.IsOther ? Other : selected.Plane),
            (prefix + "vector(0)", normal.I),
            (prefix + "vector(1)", normal.J),
            (prefix + "vector(2)", normal.K)
        ];
        foreach (var (variable, value) in declarations)
        {
            var key = "$" + variable;
            var pair = pairs.FirstOrDefault(item => item.Key == key);
            if (pair == null)
                pairs.Add(new PuiCodec.Pair { Key = key, Value = value, Structural = true });
            else if (pair.Value != value)
            {
                pair.Value = value;
                pair.Structural = true;
            }
        }

        // Existing quoted declarations are updated by the normal PUI-to-Tcl sync.
        // For older posts without the fields, put new declarations beside the axis settings.
        tcl.InsertMissingQuotedDeclarations(declarations, prefix + "plane", prefix + "leader", "mom_kin_machine_type");
    }

    static string Prefix(int axis) => axis switch
    {
        4 => "mom_kin_4th_axis_",
        5 => "mom_kin_5th_axis_",
        _ => throw new ArgumentOutOfRangeException(nameof(axis))
    };

    static Vector NormalFor(string plane) => plane switch
    {
        "XY" => new("0", "0", "1"),
        "YZ" => new("1", "0", "0"),
        "ZX" => new("0", "1", "0"),
        _ => throw new ArgumentOutOfRangeException(nameof(plane))
    };

    static string InferPlane(Vector vector)
    {
        var i = double.Parse(vector.I, CultureInfo.InvariantCulture);
        var j = double.Parse(vector.J, CultureInfo.InvariantCulture);
        var k = double.Parse(vector.K, CultureInfo.InvariantCulture);
        if (i > 0 && j == 0 && k == 0)
            return "YZ";
        if (i == 0 && j > 0 && k == 0)
            return "ZX";
        if (i == 0 && j == 0 && k > 0)
            return "XY";
        return Other;
    }
}
