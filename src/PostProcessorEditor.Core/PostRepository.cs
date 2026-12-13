namespace PostProcessorEditor;

public static class PostRepository
{
    public static PostSet Load(string puiPath)
    {
        var full = Path.GetFullPath(puiPath);
        var directory = Path.GetDirectoryName(full)!;
        var puiFile = TextFiles.Read(full);
        var set = new PostSet
        {
            PuiPath = full,
            Pui = PuiCodec.Parse(puiFile.Text)
        };
        set.Pui.Encoding = puiFile;
        set.Pui.Newline = puiFile.Newline;

        var handler = set.Pui.Find("POST EVENT HANDLER");
        var links = handler == null ? ("", "") : PuiCodec.ReadLinks(handler.Body);
        var baseName = Path.GetFileNameWithoutExtension(full);
        var defName = links.Item1.Length == 0 ? baseName + ".def" : links.Item1;
        var tclName = links.Item2.Length == 0 ? baseName + ".tcl" : links.Item2;
        LoadDef(set, Resolve(directory, defName));
        LoadTcl(set, Resolve(directory, tclName));

        var pbPath = Path.Combine(directory, baseName + ".pb");
        if (File.Exists(pbPath))
        {
            var pb = TextFiles.Read(pbPath);
            set.PbText = pb.Text;
            set.PbEncoding = pb;
            set.HadPb = true;
        }

        if (Directory.Exists(directory))
        {
            foreach (var cdl in Directory.GetFiles(directory, "*.cdl"))
            {
                var payload = TextFiles.Read(cdl);
                var name = Path.GetFileName(cdl);
                set.CdlFiles[name] = payload.Text;
                set.CdlEncodings[name] = payload;
            }
        }

        var preferred = baseName + ".cdl";
        set.ActiveCdl = set.CdlFiles.ContainsKey(preferred) ? preferred : set.CdlFiles.Keys.FirstOrDefault();
        return set;
    }

    public static void Save(PostSet set, string author, string version)
    {
        if (string.IsNullOrWhiteSpace(set.PuiPath))
            throw new InvalidOperationException("The post has no file path.");
        StampHistory(set, author, version);
        WriteAll(set);
    }

    public static void SaveAs(PostSet set, string directory, string baseName, string author, string version)
    {
        Directory.CreateDirectory(directory);
        var oldBase = set.BaseName;
        set.PuiPath = Path.Combine(directory, baseName + ".pui");
        var handler = set.Pui.Find("POST EVENT HANDLER");
        if (handler == null)
            handler = set.Pui.Add("POST EVENT HANDLER", "");
        handler.Body = PuiCodec.WriteLinks(handler.Body, baseName + ".def", baseName + ".tcl", set.Pui.Newline);
        handler.BodyDirty = true;
        RenameMatchingCdl(set, oldBase, baseName);
        StampHistory(set, author, version);
        WriteAll(set);
    }

    static void StampHistory(PostSet set, string author, string version)
    {
        var info = set.Pui.Find("POST INFORMATION");
        if (info == null)
            info = set.Pui.Add("POST INFORMATION", "");
        var who = author.Trim().Length == 0 ? Environment.UserName : author.Trim();
        var when = DateTimeOffset.Now.ToString("dddd, MMMM dd yyyy, HH:mm:ss zzz", CultureInfo.InvariantCulture);
        var line = "Saved " + set.BaseName + " with PostProcessorEditor Version " + version + " on " + when + " by " + who + ".";
        info.Body = PuiCodec.AppendHistory(info.Body, line, set.Pui.Newline);
        info.BodyDirty = true;
    }

    static void WriteAll(PostSet set)
    {
        CodeSync.SyncLinkedFiles(set);
        var directory = set.Directory;
        var handler = set.Pui.Find("POST EVENT HANDLER");
        var links = handler == null ? (set.BaseName + ".def", set.BaseName + ".tcl") : PuiCodec.ReadLinks(handler.Body);
        var defName = links.Item1.Length == 0 ? set.BaseName + ".def" : links.Item1;
        var tclName = links.Item2.Length == 0 ? set.BaseName + ".tcl" : links.Item2;
        var defPath = Resolve(directory, defName);
        var tclPath = Resolve(directory, tclName);
        var puiPath = set.PuiPath!;
        var pbPath = Path.Combine(directory, set.BaseName + ".pb");

        CopyBackup(set, directory, puiPath, defPath, tclPath, pbPath);

        TextFiles.Write(puiPath, set.Pui.Compose(), set.Pui.Encoding);
        TextFiles.Write(defPath, set.Def.Compose(), set.Def.Encoding);
        TextFiles.Write(tclPath, set.Tcl.Compose(), set.Tcl.Encoding);
        if (set.HadPb || set.PbText.Length > 0)
        {
            TextFiles.Write(pbPath, set.PbText, set.PbEncoding);
            set.HadPb = true;
        }

        foreach (var pair in set.CdlFiles)
        {
            var encoding = set.CdlEncodings.TryGetValue(pair.Key, out var known) ? known : new TextFiles.Payload { Newline = set.Pui.Newline };
            TextFiles.Write(Path.Combine(directory, pair.Key), pair.Value, encoding);
        }
    }

    static void CopyBackup(PostSet set, string directory, string puiPath, string defPath, string tclPath, string pbPath)
    {
        var sources = new List<string>();
        AddExisting(sources, puiPath);
        AddExisting(sources, defPath);
        AddExisting(sources, tclPath);
        if (set.HadPb || set.PbText.Length > 0)
            AddExisting(sources, pbPath);
        foreach (var name in set.CdlFiles.Keys)
            AddExisting(sources, Path.Combine(directory, name));
        if (sources.Count == 0)
            return;

        var folder = NextBackupFolder(directory, set.BaseName);
        Directory.CreateDirectory(folder);
        foreach (var source in sources)
            File.Copy(source, Path.Combine(folder, Path.GetFileName(source)), overwrite: false);
    }

    static void AddExisting(List<string> sources, string path)
    {
        if (File.Exists(path))
            sources.Add(path);
    }

    static string NextBackupFolder(string directory, string baseName)
    {
        var prefix = baseName + "_backup";
        var next = 1;
        if (Directory.Exists(directory))
        {
            foreach (var path in Directory.GetDirectories(directory, prefix + "*"))
            {
                var suffix = Path.GetFileName(path)[prefix.Length..];
                if (int.TryParse(suffix, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number >= next)
                    next = number + 1;
            }
        }

        return Path.Combine(directory, prefix + next.ToString("000", CultureInfo.InvariantCulture));
    }

    static void LoadDef(PostSet set, string path)
    {
        if (!File.Exists(path))
        {
            set.LoadWarnings.Add("Definition file was not found: " + path);
            set.Def = DefCodec.Parse("MACHINE  mill" + Environment.NewLine + Environment.NewLine + "FORMATTING" + Environment.NewLine + "{" + Environment.NewLine + "}" + Environment.NewLine);
            return;
        }

        var file = TextFiles.Read(path);
        set.Def = DefCodec.Parse(file.Text);
        set.Def.Encoding = file;
        set.Def.Newline = file.Newline;
    }

    static void LoadTcl(PostSet set, string path)
    {
        if (!File.Exists(path))
        {
            set.LoadWarnings.Add("Event handler was not found: " + path);
            set.Tcl = TclCodec.Parse("");
            return;
        }

        var file = TextFiles.Read(path);
        set.Tcl = TclCodec.Parse(file.Text);
        set.Tcl.Encoding = file;
        set.Tcl.Newline = file.Newline;
    }

    static void RenameMatchingCdl(PostSet set, string oldBase, string newBase)
    {
        var oldName = oldBase + ".cdl";
        var newName = newBase + ".cdl";
        if (!set.CdlFiles.TryGetValue(oldName, out var text) || oldName.Equals(newName, StringComparison.OrdinalIgnoreCase))
            return;
        set.CdlFiles.Remove(oldName);
        set.CdlFiles[newName] = text;
        if (set.CdlEncodings.TryGetValue(oldName, out var encoding))
        {
            set.CdlEncodings.Remove(oldName);
            set.CdlEncodings[newName] = encoding;
        }

        if (string.Equals(set.ActiveCdl, oldName, StringComparison.OrdinalIgnoreCase))
            set.ActiveCdl = newName;
    }

    public static string Resolve(string directory, string name)
    {
        return Path.IsPathRooted(name) ? name : Path.Combine(directory, name);
    }
}
