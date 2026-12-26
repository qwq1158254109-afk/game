using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Reflection;
using AfterRain;
using Yarn.Compiler;

internal static class CheckYarn
{
    public static string Run(string path)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        var job = CompilationJob.CreateFromString("RainCourt.yarn", File.ReadAllText(path));
        var result = Compiler.Compile(job);
        foreach (var d in result.Diagnostics) Console.WriteLine(d.ToString());
        if (result.Program == null || result.Diagnostics.Any(d => d.Severity == Diagnostic.DiagnosticSeverity.Error))
            throw new InvalidDataException("Yarn did not compile");
        var keys = typeof(RainLines).GetFields(BindingFlags.Public | BindingFlags.Static);
        if (keys.Length != 8 || result.StringTable.Count != 8 || result.Program.Nodes.Count != 8)
            throw new InvalidDataException("Need exactly 8 lines in the C# and Yarn tables");
        foreach (var key in keys)
        {
            string id = "line:raincourt_" + key.Name.ToLowerInvariant();
            var info = result.StringTable[id];
            if (!key.IsLiteral || info.text != (string)key.GetRawConstantValue() || info.nodeName != "RainCourt_" + key.Name)
                throw new InvalidDataException("Unexpected line: " + id);
        }
        return "Yarn Spinner 3.2.8: 8 compiled nodes match all 8 C# constants by stable line ID and text. PASS";
    }
}