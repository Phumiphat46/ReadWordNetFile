#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace WordNetProgram
{
    // ==========================================
    // MERGED FILE -> JSON + INDEX (no window code here)
    // The rules are the same as in ConvertDatatoJSON / modified_ConvertDatatoJSON, so the files are the same too.
    // Two differences in how it works:
    //   - it writes to temporary files first, so a failed run never leaves a broken JSON behind
    //   - it counts the lines it could not read, instead of skipping them silently
    // ==========================================
    public static class MergedToJsonConverter
    {
        public sealed class Result
        {
            public int Synsets;
            public int Pointers;
            public int Skipped;      // lines that could not be read
        }

        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        // ------------------------------------------
        // POINTER FIELDS WORDNET ALLOWS FOR EACH SYNSET TYPE
        // An empty list is written only when the synset type can have that pointer.
        // A list that holds pointers is always written, so no data is lost.
        // ------------------------------------------
        private static readonly HashSet<string> AdjFields = new HashSet<string>(StringComparer.Ordinal)
        {
            "Antonyms", "SimilarTo", "ParticipleOfVerb", "PertainymsOrDerivedFromAdj", "Attributes", "AlsoSee",
            "DerivationallyRelated", "DomainTopic", "DomainRegion", "DomainUsage"
        };

        private static readonly Dictionary<string, HashSet<string>> FieldsByType = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal)
        {
            ["n"] = new HashSet<string>(StringComparer.Ordinal)
            {
                "Antonyms", "Hypernyms", "InstanceHypernyms", "Hyponyms", "InstanceHyponyms",
                "HolonymsMember", "HolonymsSubstance", "HolonymsPart", "MeronymsMember", "MeronymsSubstance", "MeronymsPart",
                "Attributes", "DerivationallyRelated", "DomainTopic", "DomainRegion", "DomainUsage",
                "MemberDomainTopic", "MemberDomainRegion", "MemberDomainUsage"
            },
            ["v"] = new HashSet<string>(StringComparer.Ordinal)
            {
                "Antonyms", "Hypernyms", "Hyponyms", "Entailments", "Causes", "CausedBy", "AlsoSee", "VerbGroups",
                "DerivationallyRelated", "DomainTopic", "DomainRegion", "DomainUsage", "Frames"
            },
            ["a"] = AdjFields,
            ["s"] = AdjFields,
            ["r"] = new HashSet<string>(StringComparer.Ordinal)
            {
                "Antonyms", "PertainymsOrDerivedFromAdj", "DerivationallyRelated", "DomainTopic", "DomainRegion", "DomainUsage"
            }
        };

        private static readonly HashSet<string> AllFields = new HashSet<string>(FieldsByType.Values.SelectMany(f => f), StringComparer.Ordinal);

        /// <param name="progress">Called with (synsets written, all synsets) while the JSON is written. Can be null.</param>
        public static Result Convert(string mergedPath, string jsonPath, string indexPath, Action<int, int> progress)
        {
            var result = new Result();
            List<WordNetJsonEntry> entries = ReadEntries(mergedPath, result);
            if (entries.Count == 0) throw new InvalidDataException("No synsets were found in " + Path.GetFileName(mergedPath) + ".");
            FillCausedBy(entries);

            string jsonTemp = jsonPath + ".tmp", indexTemp = indexPath + ".tmp";
            Directory.CreateDirectory(Path.GetDirectoryName(jsonPath));
            try
            {
                WriteFiles(entries, jsonTemp, indexTemp, progress);
                Replace(jsonTemp, jsonPath);
                Replace(indexTemp, indexPath);
            }
            finally
            {
                if (File.Exists(jsonTemp)) File.Delete(jsonTemp);
                if (File.Exists(indexTemp)) File.Delete(indexTemp);
            }

            result.Synsets = entries.Count;
            result.Pointers = entries.Sum(CountPointers);
            return result;
        }

        private static void Replace(string temp, string target) => File.Move(temp, target, true);

        // ==========================================
        // READ
        // ==========================================
        private static List<WordNetJsonEntry> ReadEntries(string path, Result result)
        {
            var entries = new List<WordNetJsonEntry>();
            foreach (string line in File.ReadLines(path, Encoding.UTF8))
            {
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("  ") || line.StartsWith("(")) continue;
                try
                {
                    WordNetJsonEntry entry = ParseLine(line);
                    if (entry == null) result.Skipped++;
                    else entries.Add(entry);
                }
                catch (Exception ex) when (ex is FormatException || ex is ArgumentException || ex is IndexOutOfRangeException || ex is OverflowException)
                {
                    result.Skipped++;
                }
            }
            return entries;
        }

        private static WordNetJsonEntry ParseLine(string line)
        {
            string[] halves = line.Split(new[] { '|' }, 2);
            if (halves.Length < 2) return null;
            string[] tokens = halves[0].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length < 6) return null;

            var entry = new WordNetJsonEntry { Offset = tokens[0], LexFileNum = tokens[1], SynsetType = tokens[2] };
            int at = 4;
            int wordCount = System.Convert.ToInt32(tokens[3], 16);      // hexadecimal in WordNet
            for (int i = 0; i < wordCount; i++, at += 2) entry.Words.Add(tokens[at]);

            if (at < tokens.Length)
            {
                int pointerCount = int.Parse(tokens[at++]);
                for (int i = 0; i < pointerCount && at + 3 < tokens.Length; i++, at += 4)
                    PointerList(entry, tokens[at])?.Add(new WordNetPointer { Target = tokens[at + 1], POS = tokens[at + 2], SourceTarget = tokens[at + 3] });
            }

            // Verbs end with their sentence frames: f_cnt, then "+ f_num w_num" for each one
            if (at < tokens.Length)
            {
                int frameCount = int.Parse(tokens[at++]);
                for (int i = 0; i < frameCount && at + 2 < tokens.Length; i++)
                {
                    if (tokens[at] != "+") continue;
                    entry.Frames.Add(new WordNetFrame { FrameNumber = tokens[at + 1], WordNumber = tokens[at + 2] });
                    at += 3;
                }
            }

            ReadGlossAndThai(entry, halves[1].Trim());
            return entry;
        }

        // "gloss \tTH: 2\tword, word\tTH_Source: OMW"   or   "gloss \tTH: 0"
        private static void ReadGlossAndThai(WordNetJsonEntry entry, string right)
        {
            int th = right.IndexOf("TH:");
            if (th < 0) { entry.Gloss = right.Trim('"'); return; }

            entry.Gloss = right.Substring(0, th).Trim().Trim('"');
            int source = right.IndexOf("TH_Source:");
            if (source < 0) return;

            entry.ThaiWordsSource = right.Substring(source + 10).Trim();
            string section = right.Substring(th + 3, source - (th + 3)).Trim();
            int space = section.IndexOfAny(new[] { ' ', '\t' });
            if (space < 0) return;
            entry.ThaiWordsCount = section.Substring(0, space).Trim();
            entry.ThaiWords = section.Substring(space).Trim()
                .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(w => w.Trim()).ToList();
        }

        private static List<WordNetPointer> PointerList(WordNetJsonEntry e, string symbol)
        {
            switch (symbol)
            {
                case "!": return e.Antonyms;
                case "@": return e.Hypernyms;
                case "~": return e.Hyponyms;
                case "@i": return e.InstanceHypernyms;
                case "~i": return e.InstanceHyponyms;
                case "#m": return e.HolonymsMember;
                case "#s": return e.HolonymsSubstance;
                case "#p": return e.HolonymsPart;
                case "%m": return e.MeronymsMember;
                case "%s": return e.MeronymsSubstance;
                case "%p": return e.MeronymsPart;
                case "=": return e.Attributes;
                case "+": return e.DerivationallyRelated;
                case ";c": return e.DomainTopic;
                case ";r": return e.DomainRegion;
                case ";u": return e.DomainUsage;
                case "-c": return e.MemberDomainTopic;
                case "-r": return e.MemberDomainRegion;
                case "-u": return e.MemberDomainUsage;
                case ">": return e.Causes;
                case "*": return e.Entailments;
                case "$": return e.VerbGroups;
                case "^": return e.AlsoSee;
                case "&": return e.SimilarTo;
                case "<": return e.ParticipleOfVerb;
                case "\\": return e.PertainymsOrDerivedFromAdj;
                default: return null;
            }
        }

        // Cause (">") has no reverse pointer in WordNet: fill CausedBy on each effect
        private static void FillCausedBy(List<WordNetJsonEntry> entries)
        {
            var byOffset = new Dictionary<string, WordNetJsonEntry>();
            foreach (WordNetJsonEntry e in entries)
                if (!byOffset.ContainsKey(e.Offset)) byOffset[e.Offset] = e;

            foreach (WordNetJsonEntry causer in entries)
                foreach (WordNetPointer cause in causer.Causes)
                {
                    if (cause.Target == null || !byOffset.TryGetValue(cause.Target, out WordNetJsonEntry effect)) continue;
                    string st = cause.SourceTarget ?? "0000";
                    effect.CausedBy.Add(new WordNetPointer
                    {
                        Target = causer.Offset, POS = causer.SynsetType,
                        SourceTarget = st.Length == 4 ? st.Substring(2, 2) + st.Substring(0, 2) : st
                    });
                }
        }

        // ==========================================
        // WRITE: the JSON, and an index with the byte range of every synset in it
        // ==========================================
        private static void WriteFiles(List<WordNetJsonEntry> entries, string jsonPath, string indexPath, Action<int, int> progress)
        {
            using (var json = new FileStream(jsonPath, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16))
            using (var index = new StreamWriter(indexPath, false, Encoding.UTF8))
            {
                index.WriteLine("Synset_offset\tstart_byte_offset_of_the_synset\tend_byte_offset_of_the_synset\tSynsetType\tEnglish_words\tThai_words\tGloss\tThai_sources");
                long position = 0;
                void Write(string text)
                {
                    byte[] bytes = Encoding.UTF8.GetBytes(text);
                    json.Write(bytes, 0, bytes.Length);
                    position += bytes.Length;
                }

                Write("[\r\n");
                for (int i = 0; i < entries.Count; i++)
                {
                    WordNetJsonEntry e = entries[i];
                    long start = position;
                    Write("  " + Serialize(e).Replace("\n", "\n  "));
                    long end = position;
                    Write(i < entries.Count - 1 ? ",\r\n" : "\r\n");

                    string thai = string.Join(", ", e.ThaiWords);
                    if (e.ThaiWords.Count > 1) thai = "\"" + thai + "\"";
                    index.WriteLine(string.Join("\t", e.Offset, start, end, e.SynsetType, string.Join(", ", e.Words), thai, e.Gloss, e.ThaiWordsSource ?? ""));

                    if (progress != null && (i % 1000 == 999 || i == entries.Count - 1)) progress(i + 1, entries.Count);
                }
                Write("]");
            }
        }

        private static string Serialize(WordNetJsonEntry entry)
        {
            string json = JsonSerializer.Serialize(entry, Options);
            if (!FieldsByType.TryGetValue(entry.SynsetType ?? "", out HashSet<string> allowed)) return json;   // unknown type: keep every field

            JsonObject synset = JsonNode.Parse(json).AsObject();
            List<string> drop = synset
                .Where(f => AllFields.Contains(f.Key) && !allowed.Contains(f.Key) && (f.Value == null || (f.Value is JsonArray a && a.Count == 0)))
                .Select(f => f.Key).ToList();
            foreach (string field in drop) synset.Remove(field);
            return synset.ToJsonString(Options);
        }

        private static int CountPointers(WordNetJsonEntry e) => new[]
        {
            e.Antonyms, e.Hypernyms, e.Hyponyms, e.InstanceHypernyms, e.InstanceHyponyms,
            e.HolonymsMember, e.HolonymsSubstance, e.HolonymsPart, e.MeronymsMember, e.MeronymsSubstance, e.MeronymsPart,
            e.Attributes, e.DerivationallyRelated, e.DomainTopic, e.DomainRegion, e.DomainUsage,
            e.MemberDomainTopic, e.MemberDomainRegion, e.MemberDomainUsage,
            e.Causes, e.Entailments, e.VerbGroups, e.AlsoSee, e.SimilarTo, e.ParticipleOfVerb, e.PertainymsOrDerivedFromAdj
        }.Sum(list => list.Count);
    }
}
