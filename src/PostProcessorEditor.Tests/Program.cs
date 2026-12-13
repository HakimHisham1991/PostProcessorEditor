using System.Text.RegularExpressions;

namespace PostProcessorEditor.Tests;

public static class Program
{
    static int failed;

    public static int Main()
    {
        Case("definition round trip", DefinitionRoundTrip);
        Case("handler round trip", HandlerRoundTrip);
        Case("project round trip", ProjectRoundTrip);
        Case("edit address format block and procedure", EditStructures);
        Case("code sync updates handler and word values", CodeSyncUpdates);
        Case("kinematic edits update the event handler", KinematicSyncUpdatesTcl);
        Case("DMG custom rotary normal survives save and reload", DmgRotaryNormalRoundTrip);
        Case("rotary normals update only their declarations", RotaryNormalDeclarations);
        Case("new post saves and reloads", NewPostSaves);
        Case("backup folders keep the original file names", BackupFoldersKeepNames);
        Case("validator catches duplicate names", ValidatorCatchesDuplicates);
        Case("mom catalog reads a csv row", CatalogReadsCsv);
        Case("empty word group is removed", EmptyWordGroup);
        Case("sequence group markers stay in place", SequenceGroupsStayInPlace);
        Case("scoped program edits preserve adjacent groups", ScopedProgramEdits);
        Case("one block per line round-trips to the post sequence", SequenceBlockLines);
        Case("legacy program rows appear in the appropriate groups", LegacyProgramGroups);
        Case("new posts have all Post Builder sequence groups", NewPostProgramGroups);
        Case("linked post list reads the controller head mappings", LinkedPostMappings);
        Case("shipped mill base round trip", () => FileRoundTrip(MillBase("mill_base")));
        Case("shipped sample round trip", () => FileRoundTrip(Sample("i630V_mill_L.pui")));
        Case("machine display picks kinematic gif names", MachineDisplayCandidates);
        Case("post properties labels and defaults match machine configurations", PostPropertiesLabels);
        Console.WriteLine(failed == 0 ? "All tests passed." : failed + " failed.");
        return failed == 0 ? 0 : 1;
    }

    static void MachineDisplayCandidates()
    {
        var five = MachineDisplay.Candidates("5_axis_mill", "Head", "B", "Table", "C").ToList();
        Expect(five[0] == "pb_m5x_HB_TC_v.gif", "5-axis vertical candidate " + five[0]);
        Expect(five.Contains("pb_m5x_HB_TC_h.gif"), "5-axis horizontal fallback");

        var four = MachineDisplay.Candidates("4_axis_mill", "Table", "A", "", "").ToList();
        Expect(four[0] == "pb_m4x_TA_v.gif", "4-axis candidate " + four[0]);

        var three = MachineDisplay.Candidates("3_axis_mill", "", "", "", "").ToList();
        Expect(three[0] == "pb_m3x_v.gif", "3-axis candidate " + three[0]);
    }

    static void PostPropertiesLabels()
    {
        var mazak = PostProperties.Kinematics("5_axis_head_table");
        Expect(mazak.Label == "5-Axis Head Table", "Mazak kinematics label");
        Expect(mazak.DefaultDescription == "This is a 5-Axis Milling Machine With\nRotary Head and Table.", "Mazak default description");
        Expect(PostProperties.MachineLabel(" mill ") == "Mill" && PostProperties.UnitLabel("MM") == "Metric", "Mazak machine and output unit");
        Expect(PostProperties.Kinematics("  LATHE ").Label == "2-Axis", "legacy lathe kinematics");
        Expect(PostProperties.Kinematics("3_axis_mill_turn").Label == "3-Axis Mill-Turn (XZC)", "legacy mill-turn kinematics");
        Expect(PostProperties.MachineLabel("wedm") == "Wire EDM" && PostProperties.UnitLabel("in") == "Inch", "EDM machine and inch output");
        Expect(PostProperties.Kinematics("custom_table") == ("custom_table", null), "custom kinematics should have no generated description");
        Expect(PostProperties.Kinematics("") == ("", null) && PostProperties.UnitLabel("") == "", "missing values should stay unspecified");
    }

    static void Case(string name, Action test)
    {
        try
        {
            test();
            Console.WriteLine("PASS  " + name);
        }
        catch (Exception ex)
        {
            failed++;
            Console.WriteLine("FAIL  " + name);
            Console.WriteLine("      " + ex.Message);
        }
    }

    static void DefinitionRoundTrip()
    {
        const string text = "MACHINE  mill\r\n\r\nFORMATTING\r\n{\r\n  WORD_SEPARATOR \" \"\r\n  FORMAT AbsCoord \"&__5.3_\"\r\n  ADDRESS X \r\n  {\r\n      FORMAT      AbsCoord\r\n      LEADER      \"X\"\r\n  }\r\n  BLOCK_TEMPLATE linear_move \r\n  {\r\n       X[$mom_pos(0)]\r\n  }\r\n}\r\n";
        var doc = DefCodec.Parse(text);
        Expect(doc.Compose() == text, "definition compose changed untouched text");
        Expect(doc.Formats.Single().Picture == "&__5.3_", "picture");
        Expect(doc.Addresses.Single().Field("LEADER") == "\"X\"", "leader");
        Expect(doc.Blocks.Single().Name == "linear_move", "block");
    }

    static void HandlerRoundTrip()
    {
        const string text = "# header\r\n\r\nproc MOM_linear_move { } {\r\n  MOM_do_template linear_move\r\n}\r\n\r\nproc PB_CMD_note { } {\r\n  # comment with a brace }\r\n  set mom_sys_rapid_code                        \"0\"\r\n}\r\n";
        var doc = TclCodec.Parse(text);
        Expect(doc.Compose() == text, "handler compose changed untouched text");
        Expect(doc.Procs.Count == 2, "proc count " + doc.Procs.Count);
        Expect(doc.Procs[1].Body.Contains("brace }", StringComparison.Ordinal), "comment brace was consumed");
    }

    static void ProjectRoundTrip()
    {
        const string text = "## POSTBUILDER_VERSION=2012.0.1.0\r\n\r\n## POST EVENT HANDLER START\r\ndef_file  demo.def\r\ntcl_file  demo.tcl\r\n## POST EVENT HANDLER END\r\n\r\n## KINEMATIC VARIABLES START\r\n\"$mom_kin_machine_type\"            \"3_axis_mill\"\r\n## KINEMATIC VARIABLES END\r\n\r\n## MASTER SEQUENCE START\r\nX                 \"$mom_sys_blank_code\"  0  \"X Axis Position\"  0\r\n## MASTER SEQUENCE END\r\n";
        var doc = PuiCodec.Parse(text);
        Expect(doc.Compose() == text, "project compose changed untouched text");
        Expect(doc.Version == "2012.0.1.0", "version");
        var links = PuiCodec.ReadLinks(doc.Find("POST EVENT HANDLER")!.Body);
        Expect(links.DefFile == "demo.def" && links.TclFile == "demo.tcl", "links");
        Expect(PuiCodec.ReadPairs(doc.Find("KINEMATIC VARIABLES")!.Body)[0].Value == "3_axis_mill", "kinematic");
        Expect(PuiCodec.ReadMaster(doc.Find("MASTER SEQUENCE")!.Body)[0].Address == "X", "master");
    }

    static void EditStructures()
    {
        var set = PostFactory.Create(PostFactory.Kind.Mill3, "demo", "MM", "Generic", "A mill.");
        var format = set.Def.Formats.First();
        format.Picture = "&__5.4_";
        format.Dirty = true;
        var address = set.Def.Addresses.First(item => item.Name == "X");
        address.SetField("LEADER", "\"U\"");
        var block = set.Def.Blocks.First(item => item.Name == "linear_move");
        block.Body = "       X[$mom_pos(0)]\r\n";
        block.Dirty = true;
        var proc = set.Tcl.Procs.First(item => item.Name == "MOM_linear_move");
        proc.SetBody(proc.Body.Replace("linear_move", "rapid_move", StringComparison.Ordinal));
        var again = DefCodec.Parse(set.Def.Compose());
        Expect(again.Formats.First().Picture == "&__5.4_", "format edit");
        Expect(again.Addresses.First(item => item.Name == "X").Field("LEADER") == "\"U\"", "leader edit");
        Expect(again.Blocks.First(item => item.Name == "linear_move").Body.Contains("mom_pos(0)", StringComparison.Ordinal), "block edit");
        var tcl = TclCodec.Parse(set.Tcl.Compose());
        Expect(tcl.Procs.First(item => item.Name == "MOM_linear_move").Body.Contains("rapid_move", StringComparison.Ordinal), "proc edit");
    }

    static void CodeSyncUpdates()
    {
        var set = PostFactory.Create(PostFactory.Kind.Mill3, "demo", "MM", "Generic", "A mill.");
        Expect(CodeSync.Apply(set, "mom_sys_rapid_code", "00"), "sync");
        Expect(set.Tcl.Compose().Contains("mom_sys_rapid_code                        \"00\"", StringComparison.Ordinal) || set.Tcl.Compose().Contains("\"00\"", StringComparison.Ordinal), "tcl code");
        var mom = set.Pui.Find("MOM SYS VARIABLES")!.Body;
        Expect(mom.Contains("\"00\"", StringComparison.Ordinal), "word value");
        var rows = CodeSync.Read(set);
        Expect(rows.Any(row => row.Variable == "mom_sys_rapid_code" && row.Value == "00"), "read back");
    }

    static void KinematicSyncUpdatesTcl()
    {
        var set = PostFactory.Create(PostFactory.Kind.Mill5HeadTable, "demo", "MM", "Generic", "A mill.");
        var section = set.Pui.Find("KINEMATIC VARIABLES")!;
        var pairs = PuiCodec.ReadPairs(section.Body);
        var target = pairs.First(pair => pair.Key == "$mom_kin_4th_axis_min_limit");
        target.Value = "-37";
        target.Structural = true;
        section.Body = PuiCodec.WritePairs(section.Body, pairs, set.Pui.Newline);
        section.BodyDirty = true;
        Expect(CodeSync.SyncLinkedFiles(set), "sync kin");
        var tcl = set.Tcl.Compose();
        Expect(Regex.IsMatch(tcl, @"set\s+mom_kin_4th_axis_min_limit\s+""-37"""), "quoted kin value");

        var sample = Path.Combine(Directory.GetParent(RepoRoot())?.FullName ?? "", "POST_PROCESSOR_SAMPLES", "Mazak_Integrex_i630V_Upeca___ori", "Mazak_Integrex_i630V_Upeca.pui");
        if (!File.Exists(sample))
            return;
        var root = Path.Combine(Path.GetTempPath(), "ppe-kin-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            foreach (var file in Directory.GetFiles(Path.GetDirectoryName(sample)!))
                File.Copy(file, Path.Combine(root, Path.GetFileName(file)));
            var path = Path.Combine(root, "Mazak_Integrex_i630V_Upeca.pui");
            var loaded = PostRepository.Load(path);
            var kin = loaded.Pui.Find("KINEMATIC VARIABLES")!;
            var rows = PuiCodec.ReadPairs(kin.Body);
            var limit = rows.First(pair => pair.Key == "$mom_kin_4th_axis_min_limit");
            Expect(limit.Value == "-30", "sample start");
            limit.Value = "-37";
            limit.Structural = true;
            kin.Body = PuiCodec.WritePairs(kin.Body, rows, loaded.Pui.Newline);
            kin.BodyDirty = true;
            var originalTcl = File.ReadAllText(Path.Combine(root, "Mazak_Integrex_i630V_Upeca.tcl"));
            PostRepository.Save(loaded, "tester", "1.1.5");
            var savedTcl = File.ReadAllText(Path.Combine(root, "Mazak_Integrex_i630V_Upeca.tcl"));
            Expect(savedTcl.Contains("  set mom_kin_4th_axis_min_limit                \"-37\"", StringComparison.Ordinal), "sample quoted sync keeps indent");
            Expect(Regex.IsMatch(savedTcl, @"set\s+mom_kin_4th_axis_min_limit\s+-30\.0"), "custom unquoted left alone");
            Expect(savedTcl.Contains("set mom_kin_4th_axis_min_limit $mom_b_axis_limit_custom_min", StringComparison.Ordinal), "expression left alone");
            Expect(savedTcl.Contains("set mom_kin_arc_output_mode \"LINEAR\"", StringComparison.Ordinal), "later arc override left alone");
            Expect(savedTcl.Contains("# set mom_kin_4th_axis_leader                   \"A\"", StringComparison.Ordinal), "commented kin left alone");
            Expect(savedTcl.Contains("set mom_sys_rewind_stop_code                  \"\\#\"", StringComparison.Ordinal), "escaped mom_sys left alone");
            Expect(savedTcl.Contains("set mom_sys_leader(N) \":\"", StringComparison.Ordinal), "later mom_sys override left alone");
            Expect(savedTcl.Contains("set mom_kin_machine_type \"5_axis_dual_table\"", StringComparison.Ordinal), "local machine type left alone");
            Expect(CountDiffLines(originalTcl, savedTcl) == 1, "only the declaration line should change");
            var savedPui = File.ReadAllText(path);
            Expect(savedPui.Contains("\"$mom_kin_4th_axis_min_limit\"             \"-37\"", StringComparison.Ordinal), "pui spacing kept");
            Expect(File.ReadAllText(Path.Combine(root, "Mazak_Integrex_i630V_Upeca.cdl")).Contains("DEFVAL \"-30.0\"", StringComparison.Ordinal), "cdl default left alone");
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    static void NewPostSaves()
    {
        var root = Path.Combine(Path.GetTempPath(), "ppe-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var set = PostFactory.Create(PostFactory.Kind.Lathe, "lathe_demo", "IN", "Generic", "Lathe post.");
            PostRepository.SaveAs(set, root, "lathe_demo", "tester", "1.0.0");
            var loaded = PostRepository.Load(Path.Combine(root, "lathe_demo.pui"));
            Expect(loaded.Def.Machine == "lathe", "machine");
            Expect(loaded.Tcl.Procs.Any(proc => proc.Name == "MOM_linear_move"), "proc");
            Expect(loaded.Pui.Find("POST INFORMATION")!.Body.Contains("PostProcessorEditor Version 1.0.0", StringComparison.Ordinal), "history");
            Expect(File.Exists(Path.Combine(root, "lathe_demo.def")), "def file");
            Expect(File.Exists(Path.Combine(root, "lathe_demo.tcl")), "tcl file");
            Expect(File.Exists(Path.Combine(root, "lathe_demo.pb")), "pb file");
            var issues = PostValidator.Check(loaded);
            Expect(issues.Count == 0, string.Join("; ", issues));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    static void DmgRotaryNormalRoundTrip()
    {
        var sample = Path.Combine(RepoRoot(), "POST_PROCESSOR_SAMPLES", "DMG_DMC80U_PDC", "DMG_DMC80U_PDC.pui");
        if (!File.Exists(sample))
            return;

        var post = PostRepository.Load(sample);
        var section = post.Pui.Find("KINEMATIC VARIABLES")!;
        var pairs = PuiCodec.ReadPairs(section.Body);
        var fourth = RotaryAxisPlane.Read(pairs, post.Tcl, 4);
        var fifth = RotaryAxisPlane.Read(pairs, post.Tcl, 5);
        Expect(fourth.IsOther && fourth.Normal == new RotaryAxisPlane.Vector("0", "0.70710678118654813", "0.70710678118654702"), "DMG fourth vector");
        Expect(fifth.Plane == "XY" && fifth.Normal == new RotaryAxisPlane.Vector("0", "0", "1"), "DMG fifth vector");

        RotaryAxisPlane.Apply(pairs, post.Tcl, 4, fourth, fourth);
        RotaryAxisPlane.Apply(pairs, post.Tcl, 5, fifth, fifth);
        Expect(PuiCodec.WritePairs(section.Body, pairs, post.Pui.Newline) == section.Body, "accepting unchanged planes rewrote the PUI");
        var edited = fourth with { Normal = fourth.Normal with { J = "0.75" } };
        RotaryAxisPlane.Apply(pairs, post.Tcl, 4, fourth, edited);
        section.Body = PuiCodec.WritePairs(section.Body, pairs, post.Pui.Newline);
        section.BodyDirty = true;

        var directory = Path.Combine(Path.GetTempPath(), "ppe-dmg-vector-" + Guid.NewGuid().ToString("N"));
        try
        {
            PostRepository.SaveAs(post, directory, "DMG_DMC80U_PDC", "tester", "1.3.1");
            var reloaded = PostRepository.Load(Path.Combine(directory, "DMG_DMC80U_PDC.pui"));
            var savedPairs = PuiCodec.ReadPairs(reloaded.Pui.Find("KINEMATIC VARIABLES")!.Body);
            Expect(RotaryAxisPlane.Read(savedPairs, reloaded.Tcl, 4) == edited, "reloaded fourth-axis normal");
            Expect(RotaryAxisPlane.Read(savedPairs, reloaded.Tcl, 5) == fifth, "fourth-axis edit touched the fifth");
            Expect(reloaded.Tcl.Compose().Contains("  set mom_kin_4th_axis_vector(1)                \"0.75\"", StringComparison.Ordinal), "Tcl vector or declaration spacing was not saved");
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    static void RotaryNormalDeclarations()
    {
        var post = PostFactory.Create(PostFactory.Kind.Mill5HeadTable, "normal", "MM", "Generic", "");
        var section = post.Pui.Find("KINEMATIC VARIABLES")!;
        var pairs = PuiCodec.ReadPairs(section.Body);
        var before = RotaryAxisPlane.Read(pairs, post.Tcl, 5);
        Expect(before.Plane == "ZX" && before.Normal == new RotaryAxisPlane.Vector("0", "1", "0"), "seed from current principal plane");

        var edited = new RotaryAxisPlane(RotaryAxisPlane.Other, new("0", "-2.50", "1e-1"));
        RotaryAxisPlane.Apply(pairs, post.Tcl, 5, before, edited);
        section.Body = PuiCodec.WritePairs(section.Body, pairs, post.Pui.Newline);
        CodeSync.SyncLinkedFiles(post);
        var tcl = post.Tcl.Compose();
        Expect(Regex.IsMatch(tcl, """
            set mom_kin_5th_axis_plane\s+"Other"\r?\n[ \t]*set mom_kin_5th_axis_vector\(0\)\s+"0"\r?\n[ \t]*set mom_kin_5th_axis_vector\(1\)\s+"-2\.50"\r?\n[ \t]*set mom_kin_5th_axis_vector\(2\)\s+"1e-1"
            """), "missing declarations were not inserted beside the plane");
        RotaryAxisPlane.Apply(pairs, post.Tcl, 5, edited, edited);
        Expect(post.Tcl.Compose() == tcl, "retry duplicated a Tcl declaration");

        post.Tcl.Add("PB_CMD_override", "", "  # set mom_kin_5th_axis_vector(0) \"9\"\r\n  set mom_kin_5th_axis_vector(1) \"10\"\r\n");
        var preset = new RotaryAxisPlane("XY", edited.Normal);
        RotaryAxisPlane.Apply(pairs, post.Tcl, 5, edited, preset);
        section.Body = PuiCodec.WritePairs(section.Body, pairs, post.Pui.Newline);
        CodeSync.SyncLinkedFiles(post);
        Expect(RotaryAxisPlane.Read(pairs, post.Tcl, 5).Normal == new RotaryAxisPlane.Vector("0", "0", "1"), "standard plane should have its canonical normal");
        Expect(post.Tcl.Compose().Contains("# set mom_kin_5th_axis_vector(0) \"9\"") &&
            post.Tcl.Compose().Contains("set mom_kin_5th_axis_vector(1) \"10\""), "overrides or comments changed");

        var tclOnly = TclCodec.Parse("""
            set mom_kin_4th_axis_vector(0) "0"
            set mom_kin_4th_axis_vector(1) "0.25"
            set mom_kin_4th_axis_vector(2) "0.9"
            """);
        Expect(RotaryAxisPlane.Read([], tclOnly, 4) == new RotaryAxisPlane("Other", new("0", "0.25", "0.9")), "missing plane should recover an oblique Tcl vector");
        Expect(!new RotaryAxisPlane.Vector("0", "0", "-0").IsValid, "zero vector");
        Expect(!new RotaryAxisPlane.Vector("NaN", "1", "0").IsValid, "non-finite vector");
        Expect(!new RotaryAxisPlane.Vector("", "1", "0").IsValid, "missing component");
        Expect(edited.Normal.IsValid, "finite, non-unit oblique vector");
    }

    static void BackupFoldersKeepNames()
    {
        var root = Path.Combine(Path.GetTempPath(), "ppe-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var set = PostFactory.Create(PostFactory.Kind.Mill3, "Mazak_3Axis_V2", "MM", "Generic", "First.");
            set.CdlFiles["Mazak_3Axis_V2.cdl"] = "# events\r\n";
            PostRepository.SaveAs(set, root, "Mazak_3Axis_V2", "tester", "1.1.0");
            Expect(!Directory.Exists(Path.Combine(root, "Mazak_3Axis_V2_backup001")), "first create has no earlier copy");
            var original = File.ReadAllText(Path.Combine(root, "Mazak_3Axis_V2.def"));
            set.Def.Machine = "lathe";
            PostRepository.Save(set, "tester", "1.1.0");
            var first = Path.Combine(root, "Mazak_3Axis_V2_backup001");
            Expect(File.ReadAllText(Path.Combine(first, "Mazak_3Axis_V2.def")) == original, "first snapshot");
            Expect(File.Exists(Path.Combine(first, "Mazak_3Axis_V2.pui")), "pui name");
            Expect(File.Exists(Path.Combine(first, "Mazak_3Axis_V2.tcl")), "tcl name");
            Expect(File.Exists(Path.Combine(first, "Mazak_3Axis_V2.cdl")), "cdl name");
            Expect(!File.Exists(Path.Combine(root, "Mazak_3Axis_V2_org.def")), "def was not renamed");
            set.Def.Machine = "wedm";
            PostRepository.Save(set, "tester", "1.1.0");
            var second = Path.Combine(root, "Mazak_3Axis_V2_backup002");
            Expect(DefCodec.Parse(File.ReadAllText(Path.Combine(second, "Mazak_3Axis_V2.def"))).Machine == "lathe", "second snapshot");
            Expect(DefCodec.Parse(File.ReadAllText(Path.Combine(root, "Mazak_3Axis_V2.def"))).Machine == "wedm", "latest save");
            Directory.CreateDirectory(Path.Combine(root, "Mazak_3Axis_V2_backup004"));
            set.Def.Machine = "mill";
            PostRepository.Save(set, "tester", "1.1.0");
            Expect(Directory.Exists(Path.Combine(root, "Mazak_3Axis_V2_backup005")), "number keeps increasing");
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    static void ValidatorCatchesDuplicates()
    {
        var set = PostFactory.Create(PostFactory.Kind.Mill3, "demo", "MM", "Generic", "A mill.");
        set.Def.AddFormat("AbsCoord", "%s");
        var issues = PostValidator.Check(set);
        Expect(issues.Any(issue => issue.Contains("Duplicate format", StringComparison.Ordinal)), "duplicate");
    }

    static void EmptyWordGroup()
    {
        const string body = "{Codes} \\\r\n      {\"$mom_sys_rapid_code\" \"0\" \"Rapid\"}\r\n";
        var groups = PuiCodec.ReadMom(body);
        Expect(groups.Count == 1 && groups[0].Rows.Count == 1, "read");
        Expect(PuiCodec.WriteMom(groups, "\r\n") == body, "untouched group");
        groups[0].Rows.Clear();
        groups[0].Dirty = true;
        Expect(PuiCodec.WriteMom(groups, "\r\n").Length == 0, "removed");
        groups[0].Rows.Add(new PuiCodec.MomRow { Expression = "$mom_sys_rapid_code", Value = "1", Description = "Rapid" });
        Expect(PuiCodec.WriteMom(groups, "\r\n").Contains("\"1\"", StringComparison.Ordinal), "rewritten");
    }

    static void SequenceGroupsStayInPlace()
    {
        const string body = "#Program Start Sequence Start\n{Start of Program}         {PB_CMD_header}  {$gPB(event,start_prog,name)}\n#Program Start Sequence End\n\n#Operation Start Sequence Start\n{Start of Path}            {comment_blk}  {$gPB(event,opr_start,start_path,name)}\n#Operation Start Sequence End\n\n#Operation End Sequence Start\n{End of Path}              {coolant_off}  {$gPB(event,opr_end,end_path,name)}\n#Operation End Sequence End\n";
        var parsed = PuiCodec.ReadSequence(body).Where(row => row.Parsed).ToList();
        Expect(PuiCodec.WriteSequence(body, parsed, "\n") == body, "saving an unchanged sequence moved the group markers");
        parsed[0].Blocks = "PB_CMD_header PB_CMD_note";
        var written = PuiCodec.WriteSequence(body, parsed, "\n");
        Expect(written.Contains("#Program Start Sequence End\n\n#Operation Start Sequence Start\n{Start of Path}            {comment_blk}", StringComparison.Ordinal), "operation start group moved");
        Expect(written.Contains("#Operation End Sequence Start\n{End of Path}              {coolant_off}", StringComparison.Ordinal), "operation end group moved");
        Expect(written.Contains("{Start of Program} {PB_CMD_header PB_CMD_note} {$gPB(event,start_prog,name)}", StringComparison.Ordinal), "edited event");

        var sample = Path.Combine(Directory.GetParent(RepoRoot())?.FullName ?? "", "POST_PROCESSOR_SAMPLES", "Mazak_3Axis_V2___ori", "Mazak_3Axis_V2.pui");
        if (!File.Exists(sample))
            return;
        var section = PuiCodec.Parse(File.ReadAllText(sample)).Find("SEQUENCE");
        Expect(section != null, "sample sequence");
        var events = PuiCodec.ReadSequence(section!.Body).Where(row => row.Parsed).ToList();
        Expect(PuiCodec.WriteSequence(section.Body, events, "\n") == section.Body, "Mazak sequence was rewritten");
    }

    static void CatalogReadsCsv()
    {
        const string csv = "Mom Variable,Class,Description,Possible Values,Data Type,Default\r\nmom_tool_number,Tool,Current tool,Any,Integer,0\r\n";
        var rows = MomCatalog.ReadCsv(csv);
        Expect(rows.Count == 1 && rows[0].Name == "mom_tool_number" && rows[0].Group == "Tool", "csv");
        Expect(MomCatalog.BuiltIns.Count > 10, "builtin");
    }

    static void ScopedProgramEdits()
    {
        const string prefix = "#Program Start Sequence Start\r\n{Start of Program} {header} {start}\r\n#Program Start Sequence End\r\n##Tool Path Start\r\n#Control Functions Start\r\n{Coolant On} {coolant} {coolant}\r\n#Control Functions End\r\n#Motions Start\r\n";
        const string motion = "\t{Linear Move}    {linear}  {linear}  {UNCHANGEABLE_TAIL}  \r\n# A comment\r\n{Rapid Move} {rapid} {rapid}\r\n";
        const string suffix = "#Motions End\r\n#Cycles Start\r\n{Drill} {drill} {drill} {CYCLE_EVENT}\r\n#Cycles End\r\n#Misc Start\r\n#Misc End\r\n##Tool Path End\r\n";
        var body = prefix + motion + suffix;
        var (rows, canInsert) = PuiCodec.ReadSequenceGroup(body, PuiCodec.SequenceGroup.Motion);
        Expect(canInsert && rows.Select(row => row.Event).SequenceEqual(["Linear Move", "Rapid Move"]), "wrong Motion rows");
        Expect(PuiCodec.WriteSequenceGroup(body, PuiCodec.SequenceGroup.Motion, rows, "\r\n") == body, "unchanged sequence was rewritten");
        rows[0].Blocks = "linear PB_CMD_note";
        rows.RemoveAt(1);
        rows.Add(new PuiCodec.SequenceLine { Event = "Helix Move", Blocks = "helix", Label = "helix", Parsed = true });
        rows.Add(new PuiCodec.SequenceLine { Event = "NURBS Move", Blocks = "nurbs", Label = "nurbs", Parsed = true });
        var edited = PuiCodec.WriteSequenceGroup(body, PuiCodec.SequenceGroup.Motion, rows, "\r\n");
        var expected = prefix + "\t{Linear Move}    {linear PB_CMD_note}  {linear}  {UNCHANGEABLE_TAIL}  \r\n"
            + "# A comment\r\n{Helix Move} {helix} {helix}\r\n{NURBS Move} {nurbs} {nurbs}\r\n" + suffix;
        Expect(edited == expected, "edit changed a neighbor, marker, comment, or original spacing");
        var reversed = rows.AsEnumerable().Reverse().ToList();
        var reordered = PuiCodec.WriteSequenceGroup(edited, PuiCodec.SequenceGroup.Motion, reversed, "\r\n");
        Expect(PuiCodec.ReadSequenceGroup(reordered, PuiCodec.SequenceGroup.Motion).Rows.Select(row => row.Event)
            .SequenceEqual(["NURBS Move", "Helix Move", "Linear Move"]), "reorder crossed a group boundary");
        var empty = PuiCodec.ReadSequenceGroup(body, PuiCodec.SequenceGroup.Miscellaneous);
        Expect(empty.CanInsert && empty.Rows.Count == 0, "empty marked group should allow new events");
        var misc = PuiCodec.WriteSequenceGroup(body, PuiCodec.SequenceGroup.Miscellaneous, [rows[1]], "\r\n");
        Expect(misc.Contains("#Misc Start\r\n{Helix Move} {helix} {helix}\r\n#Misc End", StringComparison.Ordinal), "empty group insertion");
    }

    static void LegacyProgramGroups()
    {
        var post = PostFactory.Create(PostFactory.Kind.Mill3, "legacy", "MM", "Generic", "");
        var body = string.Concat(post.Pui.Find("SEQUENCE")!.Body.Split(post.Pui.Newline)
            .Where(line => line.StartsWith('{')).Select(line => line + post.Pui.Newline));
        var (motion, canInsert) = PuiCodec.ReadSequenceGroup(body, PuiCodec.SequenceGroup.Motion);
        Expect(!canInsert && motion.Select(row => row.Event).SequenceEqual(["Linear Move", "Circular Move", "Rapid Move"]), "legacy Motion");
        var start = PuiCodec.ReadSequenceGroup(body, PuiCodec.SequenceGroup.OperationStart);
        Expect(start.Rows.Select(row => row.Event).SequenceEqual(["Start of Path", "Initial Move"]), "legacy operation start");
        motion[1].Blocks = "PB_CMD_testing";
        Expect(PuiCodec.WriteSequenceGroup(body, PuiCodec.SequenceGroup.Motion, motion, post.Pui.Newline)
            == body.Replace("{Circular Move} {circular_move}", "{Circular Move} {PB_CMD_testing}", StringComparison.Ordinal), "legacy edit changed unrelated rows");
    }

    static void SequenceBlockLines()
    {
        const string blocks = """PB_CMD_customize_output_mode   begin_program  "named block" escaped\ block begin_program""";
        const string shown = "PB_CMD_customize_output_mode\nbegin_program\n\"named block\"\nescaped\\ block\nbegin_program";
        var editorText = SequenceBlockList.ToEditorLines(blocks);
        Expect(editorText == shown, "separate logical blocks without splitting quoted or escaped names");
        Expect(SequenceBlockList.ToPostValue(editorText.ReplaceLineEndings("\r\n"), blocks) == blocks, "unchanged list lost its original separators");
        Expect(SequenceBlockList.ToEditorLines("") == "" && SequenceBlockList.ToPostValue("\r\n\t") == "", "empty block list");

        const string prefix = "#Operation Start Sequence Start\r\n{Start of Path}    {";
        const string suffix = "}    {$gPB(event,opr_start,start_path,name)}\r\n#Operation Start Sequence End\r\n";
        var content = prefix + blocks + suffix;
        var group = PuiCodec.SequenceGroup.OperationStart;
        var (rows, _) = PuiCodec.ReadSequenceGroup(content, group);
        var row = rows.Single();
        row.Blocks = SequenceBlockList.ToPostValue("  begin_program\r\n\r\nPB_CMD_added\tMOM_set_seq_on\r\n", row.Blocks);
        var updated = PuiCodec.WriteSequenceGroup(content, group, rows, "\r\n");
        Expect(updated == prefix + "begin_program PB_CMD_added MOM_set_seq_on" + suffix, "multiline editing must write one PUI event line");
        Expect(SequenceBlockList.ToEditorLines(PuiCodec.ReadSequenceGroup(updated, group).Rows.Single().Blocks) ==
            "begin_program\nPB_CMD_added\nMOM_set_seq_on", "reopening the edited post must recreate the list");
    }

    static void NewPostProgramGroups()
    {
        var post = PostFactory.Create(PostFactory.Kind.Mill3, "new", "MM", "Generic", "");
        var project = PuiCodec.Parse(post.Pui.Compose());
        var body = project.Find("SEQUENCE")!.Body;
        foreach (var group in Enum.GetValues<PuiCodec.SequenceGroup>())
            Expect(PuiCodec.ReadSequenceGroup(body, group).CanInsert, "new post group is missing: " + group);
        Expect(PuiCodec.ReadSequenceGroup(body, PuiCodec.SequenceGroup.MachineControl).Rows.Any(row => row.Event == "Tool Change"), "tool change");
        Expect(PuiCodec.ReadSequenceGroup(body, PuiCodec.SequenceGroup.OperationStart).Rows.Any(row => row.Event == "Initial Move"), "initial move");
    }

    static void LinkedPostMappings()
    {
        var doc = new PuiDocument();
        var section = doc.Add("MOM SYS VARIABLES", """
            {PB_Dummy} \
                {"$is_linked_post" "1" ""} \
                {"$linked_posts_list" "\{\{mill_left\} \{this_post\}\} \{\{turn left\} \{i630V_turn_L\}\}" ""}
            """);
        var info = LinkedPostInfo.Read(doc);
        Expect(info.EnabledFlag == "1" && info.Entries.SequenceEqual([("mill_left", "this_post"), ("turn left", "i630V_turn_L")]),
            "linked head mappings are not decoded");
        section.Body = section.Body.Replace(@" \{\{turn left\} \{i630V_turn_L\}\}", " invalid tail", StringComparison.Ordinal);
        info = LinkedPostInfo.Read(doc);
        Expect(info.Entries.Count == 0 && info.UnparsedValue?.EndsWith("invalid tail", StringComparison.Ordinal) == true, "malformed list silently accepted");
        var absent = LinkedPostInfo.Read(new PuiDocument());
        Expect(absent.EnabledFlag == null && absent.Entries.Count == 0 && absent.UnparsedValue == null, "absent list");
    }

    static void FileRoundTrip(string? path)
    {
        if (path == null || !File.Exists(path))
        {
            Console.WriteLine("      skip missing " + path);
            return;
        }

        var set = PostRepository.Load(path);
        Expect(set.Def.Compose() == TextFiles.Read(DefPath(set)).Text, "def changed: " + path);
        Expect(set.Tcl.Compose() == TextFiles.Read(TclPath(set)).Text, "tcl changed: " + path + " procs " + set.Tcl.Procs.Count);
        Expect(set.Pui.Compose() == TextFiles.Read(path).Text, "pui changed: " + path);
        Expect(set.Def.Addresses.Any(), "addresses");
        Expect(set.Tcl.Procs.Any(), "procs");
    }

    static string DefPath(PostSet set)
    {
        var links = PuiCodec.ReadLinks(set.Pui.Find("POST EVENT HANDLER")!.Body);
        return PostRepository.Resolve(set.Directory, links.DefFile);
    }

    static string TclPath(PostSet set)
    {
        var links = PuiCodec.ReadLinks(set.Pui.Find("POST EVENT HANDLER")!.Body);
        return PostRepository.Resolve(set.Directory, links.TclFile);
    }

    static string? MillBase(string name)
    {
        var path = Path.Combine(RepoRoot(), "reference_app", "POSTBUILD", "pblib", name + ".pui");
        return File.Exists(path) ? path : null;
    }

    static string? Sample(string file)
    {
        var path = Path.Combine(RepoRoot(), "POST_PROCESSOR_SAMPLES", "Mazak_Integrex_i630V_Upeca_Turnmill", file);
        return File.Exists(path) ? path : null;
    }

    static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "PostProcessorEditor.slnx")))
                return dir.FullName;
            dir = dir.Parent;
        }

        return Directory.GetCurrentDirectory();
    }

    static int CountDiffLines(string left, string right)
    {
        var a = left.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        var b = right.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        if (a.Length != b.Length)
            return Math.Abs(a.Length - b.Length) + a.Zip(b, (x, y) => x == y ? 0 : 1).Sum();
        return a.Zip(b, (x, y) => x == y ? 0 : 1).Sum();
    }

    static void Expect(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
