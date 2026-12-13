namespace PostProcessorEditor;

public static class MachineDisplay
{
    public static string? ResolveImagePath(
        string appDirectory,
        string machineType,
        string fourthType,
        string fourthLeader,
        string fifthType,
        string fifthLeader)
    {
        foreach (var name in Candidates(machineType, fourthType, fourthLeader, fifthType, fifthLeader))
        {
            foreach (var folder in ImageFolders(appDirectory))
            {
                var path = Path.Combine(folder, name);
                if (File.Exists(path))
                    return path;
            }
        }

        return null;
    }

    public static IEnumerable<string> ImageFolders(string appDirectory)
    {
        yield return Path.Combine(appDirectory, "images", "mach_tool");
        var walk = new DirectoryInfo(appDirectory);
        for (var i = 0; i < 6 && walk != null; i++, walk = walk.Parent)
        {
            var linked = Path.Combine(walk.FullName, "reference_app", "POSTBUILD", "images", "mach_tool");
            if (Directory.Exists(linked))
                yield return linked;
        }
    }

    public static IEnumerable<string> Candidates(
        string machineType,
        string fourthType,
        string fourthLeader,
        string fifthType,
        string fifthLeader)
    {
        var type = machineType.Trim().ToLowerInvariant();
        var mount4 = MountCode(fourthType);
        var lead4 = LeaderCode(fourthLeader);
        var mount5 = MountCode(fifthType);
        var lead5 = LeaderCode(fifthLeader);

        if (type.Contains("5_axis", StringComparison.Ordinal))
        {
            foreach (var view in new[] { "v", "h" })
                yield return $"pb_m5x_{mount4}{lead4}_{mount5}{lead5}_{view}.gif";
            yield return "pb_5param.gif";
            yield return "pb_general.gif";
            yield break;
        }

        if (type.Contains("4_axis", StringComparison.Ordinal))
        {
            foreach (var view in new[] { "v", "h" })
                yield return $"pb_m4x_{mount4}{lead4}_{view}.gif";
            yield return "pb_4param.gif";
            yield return "pb_general.gif";
            yield break;
        }

        if (type.Contains("lathe", StringComparison.Ordinal))
        {
            yield return "pb_l2x.gif";
            yield return "pb_general.gif";
            yield break;
        }

        if (type.Contains("3_axis", StringComparison.Ordinal) || type.Contains("mill", StringComparison.Ordinal))
        {
            yield return "pb_m3x_v.gif";
            yield return "pb_m3x_h.gif";
            yield return "pb_3param.gif";
            yield return "pb_general.gif";
            yield break;
        }

        yield return "pb_general.gif";
        yield return "pb_5param.gif";
        yield return "pb_3param.gif";
    }

    static string MountCode(string type) =>
        type.Contains("head", StringComparison.OrdinalIgnoreCase) ? "H" : "T";

    static string LeaderCode(string leader)
    {
        var trimmed = leader.Trim();
        if (trimmed.Length == 0)
            return "A";
        return char.ToUpperInvariant(trimmed[0]).ToString();
    }
}
