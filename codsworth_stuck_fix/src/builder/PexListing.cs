// Writes out everything in a compiled script (.pex) that decides what it does, as lines of text, so that two scripts
// can be held against each other: the script's name and parent, its variables and properties with types, defaults and
// flags, and every function of every state with its parameters, locals and instructions, literals included.
//
// Left out, because it does nothing: the header (names and a time), the debug information (line numbers) and the
// documentation texts. Made alike, because the compiler or the writer chooses it and nothing outside can see it:
//   - the order of variables, properties, states and functions (sorted) and letter case (Papyrus ignores it);
//   - the names of parameters (by position) and of the compiler's own ::temp variables (by first use).
// Everything else that differs shows as a differing line. Anything not known stops the reading.
using System.Globalization;
using System.Text;

namespace CodsworthStuckFix;

public sealed class PexListing
{
    // The number of arguments of each instruction, by its number; 23 to 25 are the calls, which carry a count and
    // that many arguments more.
    static readonly int[] Arguments = [0, 3, 3, 3, 3, 3, 3, 3, 3, 3, 2, 2, 2, 2, 2, 3, 3, 3, 3, 3, 1, 2, 2, 3, 2, 3, 1, 3, 3, 3,
        2, 2, 3, 3, 4, 4, 3, 1, 3, 3, 5, 5, 3, 3, 1, 3, 1];

    readonly byte[] pex;
    string[] strings = [];
    int at;

    PexListing(byte[] pex) => this.pex = pex;

    // The lines of a script
    public static List<string> Of(byte[] pex) => new PexListing(pex).Read();

    // The lines only one of the two holds, or an empty list when the two are alike.
    public static List<string> Differences(List<string> ours, List<string> theirs)
    {
        if (ours.SequenceEqual(theirs)) return [];
        var found = new List<string>();
        for (int i = 0; i < Math.Max(ours.Count, theirs.Count); i++)
        {
            string? a = i < ours.Count ? ours[i] : null, b = i < theirs.Count ? theirs[i] : null;
            if (a != b) found.Add($"line {i + 1}: ours '{a}', theirs '{b}'");
        }
        return found;
    }

    byte U8() => pex[at++];
    ushort U16() { at += 2; return BitConverter.ToUInt16(pex, at - 2); }
    uint U32() { at += 4; return BitConverter.ToUInt32(pex, at - 4); }
    string Text() => strings[U16()];
    string Name() => Text().ToLowerInvariant();

    string Value(Func<string, string>? rename = null)
    {
        byte type = U8();
        return type switch
        {
            0 => "none",
            1 => rename is null ? Name() : rename(Name()),
            2 => $"\"{Text()}\"",
            3 => "int " + unchecked((int)U32()).ToString(CultureInfo.InvariantCulture),
            4 => "float bits " + U32().ToString("X8", CultureInfo.InvariantCulture),
            5 => U8() != 0 ? "true" : "false",
            _ => throw new InvalidDataException($"Value type {type} is not known."),
        };
    }

    List<string> Read()
    {
        at = PexHeader.Read(pex).RestStart;
        string version = $"format {pex[4]}.{pex[5]}, game {BitConverter.ToUInt16(pex, 6)}";
        strings = new string[U16()];
        for (int i = 0; i < strings.Length; i++)
        {
            int length = U16();
            strings[i] = Encoding.Latin1.GetString(pex, at, length);
            at += length;
        }
        if (U8() != 0) SkipDebug();
        var flags = new Dictionary<int, string>();
        for (int n = U16(); n > 0; n--) { string name = Name(); flags[U8()] = name; }
        string Flags(uint bits) => string.Join("+", Enumerable.Range(0, 32).Where(b => (bits >> b & 1) != 0)
            .Select(b => flags.GetValueOrDefault(b) ?? throw new InvalidDataException($"User flag {b} has no name.")).Order());

        if (U16() != 1) throw new InvalidDataException("Not exactly one script in the file.");
        var lines = new List<string> { version };
        string script = Name();
        int end = at + (int)U32();
        string parent = Name();
        U16(); // documentation
        lines.Add($"script {script} extends {parent} const {U8()} flags [{Flags(U32())}] starts in state '{Name()}'");
        if (U16() != 0) throw new InvalidDataException("The script defines a struct, which this reader does not read.");
        var found = new List<string>();
        for (int n = U16(); n > 0; n--)
        {
            string name = Name(), type = Name();
            found.Add($"variable {name}: {type} flags [{Flags(U32())}] = {Value()} const {U8()}");
        }
        lines.AddRange(found.Order(StringComparer.Ordinal));
        found.Clear();
        for (int n = U16(); n > 0; n--)
        {
            string name = Name(), type = Name();
            U16(); // documentation
            string user = Flags(U32());
            byte kind = U8();
            if ((kind & 4) == 0) throw new InvalidDataException($"Property {name} is not an auto property.");
            found.Add($"property {name}: {type} flags [{user}] kind {kind} kept in {Name()}");
        }
        lines.AddRange(found.Order(StringComparer.Ordinal));
        var functions = new List<(string Key, List<string> Lines)>();
        for (int states = U16(); states > 0; states--)
        {
            string state = Name();
            int count = U16();
            functions.Add(($"{state}.", [$"state '{state}': {count} functions"]));
            for (; count > 0; count--)
            {
                string name = Name();
                functions.Add(($"{state}.{name}", Function(state, name, Flags)));
            }
        }
        lines.AddRange(functions.OrderBy(f => f.Key, StringComparer.Ordinal).SelectMany(f => f.Lines));
        if (at != pex.Length || at != end) throw new InvalidDataException($"The script ends at {at}, its size says {end} and the file ends at {pex.Length}.");
        return lines;
    }

    List<string> Function(string state, string name, Func<uint, string> flagNames)
    {
        string returns = Name();
        U16(); // documentation
        string user = flagNames(U32());
        byte kind = U8();
        var renamed = new Dictionary<string, string>();
        var types = new List<string>();
        for (int n = U16(), i = 1; i <= n; i++) { renamed[Name()] = $"<parameter {i}>"; types.Add(Name()); }
        var locals = new Dictionary<string, string>();
        for (int n = U16(); n > 0; n--) { string local = Name(); locals[local] = Name(); }
        var lines = new List<string> { $"function {state}.{name}({string.Join(", ", types)}) returns {returns} flags [{user}] kind {kind}" };
        int temps = 0;
        // A local is written with its type at its first use, so that a change of type shows too
        string Rename(string text)
        {
            if (renamed.TryGetValue(text, out var known)) return known;
            if (locals.TryGetValue(text, out var type))
            {
                string shown = text.StartsWith("::temp") ? $"<temp {++temps}>" : text;
                renamed[text] = shown;
                return $"{shown}:{type}";
            }
            return text;
        }
        for (int n = U16(), i = 0; i < n; i++)
        {
            byte code = U8();
            if (code >= Arguments.Length) throw new InvalidDataException($"Instruction {code} is not known.");
            var parts = new List<string>();
            for (int a = 0; a < Arguments[code]; a++) parts.Add(Value(Rename));
            if (code is 23 or 24 or 25)
            {
                if (U8() != 3) throw new InvalidDataException("A call's argument count is not a number.");
                uint extra = U32();
                for (uint a = 0; a < extra; a++) parts.Add(Value(Rename));
            }
            lines.Add($"  {i}: {code} {string.Join(", ", parts)}");
        }
        return lines;
    }

    void SkipDebug()
    {
        at += 8;
        for (int n = U16(); n > 0; n--) { at += 7; int lines = U16(); at += 2 * lines; }
        for (int n = U16(); n > 0; n--) { at += 10; int members = U16(); at += 2 * members; }
        for (int n = U16(); n > 0; n--) { at += 4; int members = U16(); at += 2 * members; }
    }
}
