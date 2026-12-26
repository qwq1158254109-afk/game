using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

// Development-time exporter. The map owns the facts; there is no story singleton and no save write.
internal static class ExportRain
{
    private static readonly string[] Keys = { "Start", "Retry", "Window", "Tap", "Move", "Read", "West", "Agreement" };
    private static readonly UTF8Encoding Utf8 = new(false, true);
    private static void Check(bool pass, string why) { if (!pass) throw new InvalidDataException(why); }
    private static void Write(string path, string value) => File.WriteAllText(path, value.Replace("\r\n","\n"), Utf8);

    public static void Run(string[] args)
    {
        Console.OutputEncoding = Utf8;
        Check(args.Length == 2, "Expected paths: RainCourt.ink and a staging directory.");
        string source = File.ReadAllText(args[0], Utf8);
        Check(!Regex.IsMatch(source, @"(?im)^\s*(?:INCLUDE\b|EXTERNAL\b|~)"), "Line-only input: no includes, external calls or assignments.");
        string dst = args[1];
        Directory.CreateDirectory(dst);
        var diagnostics = new List<string>();
        var compiled = new Ink.Compiler(source, new Ink.Compiler.Options {
            sourceFilename = "RainCourt.ink",
            errorHandler = (text, severity) => diagnostics.Add(severity + ": " + text)
        }).Compile();
        Check(compiled != null && diagnostics.Count == 0, "Ink: " + string.Join("\n", diagnostics));
        string json = compiled.ToJson();
        var textById = new Dictionary<string,string>();
        int tests = 0;

        // Read the exported JSON anew for every cue: no visit counts or text from another playthrough.
        string Probe(int phase = 0, bool retryBeat = false, bool notice = false, bool tapped = false, bool moved = false, bool selfPlay = false)
        {
            var story = new Ink.Runtime.Story(json);
            story.onError += (msg, severity) => throw new InvalidDataException(severity + ": " + msg);
            var facts = new Dictionary<string,object> {
                ["phase"] = phase, ["retry_beat"] = retryBeat, ["notice"] = notice, ["tapped"] = tapped, ["moved"] = moved, ["self_play"] = selfPlay
            };
            foreach (var fact in facts) story.variablesState[fact.Key] = fact.Value;
            string id = "";
            while (story.canContinue)
            {
                var line = story.Continue().Trim();
                if (line.Length == 0) continue;
                Check(id.Length == 0 && story.currentTags.Count == 1, "Expected one tagged bark per event.");
                id = story.currentTags.Single();
                Check(Keys.Contains(id), "Unexpected cue: " + id);
                Check(line.Length <= 22 && line.StartsWith("「") && line.EndsWith("」"), "Check length and punctuation: " + id);
                Check(!line.Any(ch => char.IsControl(ch) || "\"\\{}#".Contains(ch)), "Unsafe literal: " + id);
                Check(!textById.ContainsKey(id) || textById[id] == line, "Multiple definitions: " + id);
                textById[id] = line;
            }
            Check(story.currentChoices.Count == 0, "No forced choice panel on the map.");
            foreach (var fact in facts) Check(fact.Value.Equals(story.variablesState[fact.Key]), "Mutated fact: " + fact.Key);
            tests++;
            return id;
        }

        var routes = new List<string>();
        void Route(string name, string expected, params string[] cues)
        {
            string actual = string.Join(" ", cues.Where(s => s != ""));
            Check(actual == expected, name + " : " + actual);
            routes.Add(actual == "" ? name + " : （静默）" : name + " : " + actual + "\n  " + string.Join(" → ", cues.Where(s => s != "").Select(s => textById[s])));
        }
        Route("不敲窗，等他们自己开始", "Start Retry Window", Probe(), Probe(retryBeat:true), Probe(selfPlay:true));
        Route("只看公告，不代玩家传话", "Read Window", Probe(2), Probe(notice:true, selfPlay:true));
        Route("只敲两拍，不知道换场", "Start Tap Tap", Probe(), Probe(1), Probe(tapped:true));
        Route("先听再看，回来提醒", "Start Read Move West Agreement", Probe(), Probe(2), Probe(1,notice:true),
            Probe(3,notice:true,moved:true), Probe(4,notice:true,moved:true));
        Route("先看到公告，可直接提醒", "Read Move West", Probe(2), Probe(1,notice:true), Probe(3,notice:true,moved:true));
        Route("先帮忙打拍子，仍能折返", "Tap Read Move Agreement", Probe(1), Probe(2,tapped:true), Probe(1,notice:true,tapped:true),
            Probe(4,notice:true,tapped:true,moved:true));
        Route("排练已自行开始，仍可交谈", "Window Tap Read Move West Agreement", Probe(selfPlay:true), Probe(1,selfPlay:true), Probe(2,selfPlay:true,tapped:true),
            Probe(1,notice:true,tapped:true,selfPlay:true), Probe(3,notice:true,tapped:true,moved:true,selfPlay:true), Probe(4,notice:true,tapped:true,moved:true,selfPlay:true));
        Route("空窗不会再说原台词", "", Probe(0,notice:true,moved:true), Probe(1,notice:true,moved:true));
        Route("未换场，西廊不可提前应答", "", Probe(3), Probe(4,notice:true));
        Check(Probe(-1) == "" && Probe(63) == "", "Unrecognized moments must return silence.");
        Check(textById.Count == Keys.Length && textById.Values.Distinct().Count() == Keys.Length, "Missing/duplicate cue.");
        Check(!new[]{"Start","Retry","Window","Tap"}.Any(key => textById[key].Contains("西廊")), "Spoiler before disclosure.");
        Check(new[]{"Move","Read","Agreement"}.All(key => textById[key].Contains("西廊")), "Place reference not consistent.");
        var code = new StringBuilder("// Generated from Tools/RainCourtInk/RainCourt.ink. Edit the source, not these lines.\nnamespace AfterRain\n{\n    public static class RainLines\n    {\n");
        var yarn = new StringBuilder();
        foreach(var k in Keys)
        {
            code.Append("        public const string ").Append(k).Append(" = \"").Append(textById[k]).Append("\";\n");
            yarn.Append("title: RainCourt_").Append(k).Append("\n---\n").Append(textById[k]).Append(" #line:raincourt_").Append(k.ToLowerInvariant()).Append("\n===\n\n");
        }
        code.Append("    }\n}\n");
        Write(Path.Combine(dst, "RainLines.cs"), code.ToString());
        Write(Path.Combine(dst, "RainCourt.json"), json);
        Write(Path.Combine(dst, "RainCourt.yarn"), yarn.ToString());
        string summary = $"Ink 1.2.1: {routes.Count} cue traces, {tests} JSON loads, {textById.Count} unique lines, longest {textById.Values.Max(s=>s.Length)} / 22. PASS";
        Console.WriteLine(summary);
        Write(Path.Combine(dst,"Checks.txt"), summary + "\n\n" + string.Join("\n\n",routes) + "\n");
    }
}
