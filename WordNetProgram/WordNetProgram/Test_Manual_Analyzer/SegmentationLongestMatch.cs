#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using ThaiNLPTool;   // the professor's segmentation (folder ThaiNLPTool)

// ============================================================================
// STEP 1 OF THE ANALYZER: SEGMENTATION + LONGEST MATCH  (before finding X and Y)
//
//  1.1 Segment the sentence with the professor's segmentation
//      NLPSegmentation::NLPSplitSyllable-AllowDupplicate-Use PatternDB
//      (SplitToSyllable_List with the PatternDB 0010.Th.Helper.v100.json)
//  1.2 We get syllables:  แมว | เป็น | สัตว์ | เลี้ยง | ลูก | ด้วยนม
//  1.3 Search the syllables in every POS (noun, verb, adj, adv) of the
//      Merged_Thai_data.* files. A syllable that is not found is joined with
//      the syllables before it and searched again:
//          ด้วยนม -> ลูกด้วยนม -> เลี้ยงลูกด้วยนม -> สัตว์เลี้ยงลูกด้วยนม (noun)
//      Longest match: keep the LONGEST word that is found
//      (สัตว์เลี้ยงลูกด้วยนม, not สัตว์ or สัตว์เลี้ยง).
//
// STEP 2 (TryFindXY): the query patterns find X and Y, but the first of them may not
// cut through a word found in step 1.3 (กระเป๋าถือ|เป็น, not กระเป๋า|ถือเป็น).
// ============================================================================
namespace WordNetProgram.Test_Manual_Analyzer
{
    /// <summary>One word after longest match, with where it is in the sentence and its POS.</summary>
    public class SegmentedWord
    {
        public string Text;
        public int Start;                              // index in the sentence
        public int End => Start + Length;
        public int Length;
        public List<string> Pos = new List<string>();  // "noun", "verb", "adj", "adv" (empty = not found)
        public bool Found => Pos.Count > 0;
        public List<string> SearchSteps = new List<string>();
    }

    public class SegmentationResult
    {
        public string Sentence = string.Empty;
        public List<string> Syllables = new List<string>();
        public List<SegmentedWord> Words = new List<SegmentedWord>();
        public string Error = string.Empty;
        public bool Ok => string.IsNullOrEmpty(Error) && Words.Count > 0;

        public const string Step1Header = "=== Step 1.1–1.2: Segmentation → Syllables (ตัดพยางค์) ===";

        // The X and Y the analyzer finally sends to Python (set by the analyzer after Step 2)
        public string ChosenX = string.Empty;
        public string ChosenY = string.Empty;
        public string ChosenXPos = string.Empty;
        public string ChosenYPos = string.Empty;
        public string ChosenPattern = string.Empty;
        public bool ChosenBySegmentation = false;
        public bool NoPatternMatched = false;

        /// <summary>Remember the final X and Y, with their POS in the analyzer's data (pos = "noun" or "verb").</summary>
        public void SetChosen(string x, string y, string patternId, bool bySegmentation, SegmentationLongestMatch lookup, string pos)
        {
            ChosenX = x ?? string.Empty;
            ChosenY = y ?? string.Empty;
            ChosenPattern = patternId ?? string.Empty;
            ChosenBySegmentation = bySegmentation;
            NoPatternMatched = false;
            ChosenXPos = PosLabel(lookup, ChosenX, pos);
            ChosenYPos = PosLabel(lookup, ChosenY, pos);
        }

        public void SetNoMatch()
        {
            ChosenX = ChosenY = ChosenPattern = string.Empty;
            NoPatternMatched = true;
        }

        // The analyzer's own POS first (e.g. "verb"), then any other POS the word also has
        private static string PosLabel(SegmentationLongestMatch lookup, string word, string pos)
        {
            if (lookup == null) return string.Empty;
            var all = lookup.Lookup(word);
            if (all.Count == 0) return "not in data";
            return string.Join(", ", all.OrderBy(p => p == pos ? 0 : 1));
        }

        /// <summary>Lines for the trail list ("===" lines are shown as headers).</summary>
        public List<string> ToTrailLines()
        {
            var lines = new List<string>();
            lines.Add(Step1Header);
            if (!string.IsNullOrEmpty(Error))
            {
                lines.Add("ตัดพยางค์ไม่สำเร็จ: " + Error);
                return lines;
            }
            for (int i = 0; i < Syllables.Count; i++)
                lines.Add($"{i + 1}. {Syllables[i]}");

            lines.Add("=== Step 1.3: Search each POS + Longest Match ===");
            foreach (var w in Words)
            {
                lines.AddRange(w.SearchSteps);
                string pos = w.Found ? string.Join(", ", w.Pos) : "not found";
                lines.Add($"   ⇒ {w.Text} [{pos}]");
            }
            lines.Add("Words: " + string.Join(" | ", Words.Select(w => w.Text)));

            // The X and Y that go to Python (after the query pattern, e.g. without "การ" for verbs)
            if (NoPatternMatched)
            {
                lines.Add("⇒ No query pattern matched this sentence");
            }
            else if (!string.IsNullOrEmpty(ChosenX) || !string.IsNullOrEmpty(ChosenY))
            {
                string line = $"⇒ X = {ChosenX} [{ChosenXPos}] · Y = {ChosenY} [{ChosenYPos}]";
                if (!string.IsNullOrEmpty(ChosenPattern)) line += $"  (pattern {ChosenPattern})";
                if (!ChosenBySegmentation) line += " — chosen by the pattern alone, the words fit no pattern";
                lines.Add(line);
            }
            return lines;
        }
    }

    public class SegmentationLongestMatch
    {
        // Folder of the professor's data (bruleDB, dict). Read from ThaiNLPTool's appsetting.json
        // ("HomePath") when that file exists, otherwise this default is used.
        public const string DefaultHomePath = @"C:\Users\phumi\OneDrive\Desktop\Project_Work\v100";
        public const string DefaultPatternDbFile = "0010.Th.Helper.v200.json";

        private static readonly (string Pos, string File)[] PosFiles =
        {
            ("noun", "Merged_Thai_data.noun"),
            ("verb", "Merged_Thai_data.verb"),
            ("adj",  "Merged_Thai_data.adj"),
            ("adv",  "Merged_Thai_data.adv"),
        };

        // Connectors of the query patterns. The segmentation sometimes glues one to the next syllable
        // (e.g. "เป็นกฎ", "เป็นกระ"); such a syllable is split, and longest match may join it back.
        private readonly string[] Connectors;

        /// <param name="connectors">Connector words of this analyzer's patterns that the segmentation may glue
        /// to the next syllable. Default: เป็น, คือ, ใช่ (Is-A Noun).</param>
        public SegmentationLongestMatch(params string[] connectors)
        {
            Connectors = (connectors != null && connectors.Length > 0)
                ? connectors.OrderByDescending(c => c.Length).ToArray()
                : new[] { "เป็น", "คือ", "ใช่" };
        }

        private const int MaxSyllablesPerWord = 15;

        private SegmentationTrainSet stsDB = null;
        private readonly Dictionary<string, List<string>> wordPos = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        private int maxWordLength = 0;

        public bool IsReady { get; private set; }
        public string LoadError { get; private set; } = string.Empty;
        public string PatternDbPath { get; private set; } = string.Empty;
        public int PatternCount { get; private set; }
        public int WordCount => wordPos.Count;

        // ------------------------------------------------------------------
        // LOAD (call once, in the background)
        // ------------------------------------------------------------------
        /// <param name="mergedDataFolder">Folder with Merged_Thai_data.noun/.verb/.adj/.adv</param>
        public void Load(string mergedDataFolder)
        {
            try
            {
                // 1) The professor's PatternDB
                string homePath = DefaultHomePath;
                string subFolder = "bruleDB";
                string dbFile = DefaultPatternDbFile;
                try
                {
                    var cfg = new JsonConfiguration("ThaiNLPTool", "appsetting.json", "ThaiNLPTool", "Json Configuration");
                    if (!string.IsNullOrWhiteSpace(cfg.Get("HomePath"))) homePath = cfg.Get("HomePath");
                    if (!string.IsNullOrWhiteSpace(cfg.Get("BreakPatternSubfolder"))) subFolder = cfg.Get("BreakPatternSubfolder");
                    if (!string.IsNullOrWhiteSpace(cfg.Get("DefaultBreakPatternFile"))) dbFile = cfg.Get("DefaultBreakPatternFile");
                }
                catch (Exception)
                {
                    // no appsetting.json: keep the defaults
                }

                PatternDbPath = Path.Combine(homePath, subFolder, dbFile);
                if (!File.Exists(PatternDbPath))
                    throw new FileNotFoundException("PatternDB not found: " + PatternDbPath);
                if (SegmentationTrainSet.LoadDBFile(PatternDbPath, ref stsDB) != 0 || stsDB == null || stsDB.getNumPattern() <= 0)
                    throw new InvalidDataException("Could not load PatternDB: " + PatternDbPath);
                PatternCount = (int)stsDB.getNumPattern();

                // 2) Thai words of every POS
                foreach (var (pos, file) in PosFiles)
                {
                    string path = Path.Combine(mergedDataFolder, file);
                    if (!File.Exists(path)) continue;
                    foreach (string line in File.ReadLines(path, Encoding.UTF8))
                        AddThaiWordsFromLine(line, pos);
                }
                if (wordPos.Count == 0)
                    throw new FileNotFoundException("No Thai words found in Merged_Thai_data.* in " + mergedDataFolder);

                IsReady = true;
            }
            catch (Exception ex)
            {
                LoadError = ex.Message;
                IsReady = false;
            }
        }

        // Line format: "... | gloss \tTH: 2\tรูปธรรม, สิ่งที่เป็นรูปธรรม\tTH_Source: OMW"
        private void AddThaiWordsFromLine(string line, string pos)
        {
            int th = line.IndexOf("\tTH: ", StringComparison.Ordinal);
            if (th < 0) return;
            string[] parts = line.Substring(th + 1).Split('\t');
            if (parts.Length < 2 || parts[0].Trim() == "TH: 0") return;

            foreach (string raw in parts[1].Split(','))
            {
                string word = raw.Replace('_', ' ').Trim();
                if (word.Length == 0 || word == "-") continue;
                AddWord(word, pos);
                string noSpace = word.Replace(" ", "");
                if (noSpace != word) AddWord(noSpace, pos);
            }
        }

        private void AddWord(string word, string pos)
        {
            if (!wordPos.TryGetValue(word, out var list))
            {
                list = new List<string>();
                wordPos[word] = list;
                if (word.Length > maxWordLength) maxWordLength = word.Length;
            }
            if (!list.Contains(pos)) list.Add(pos);
        }

        /// <summary>POS list of a word, empty when the word is in no POS file.</summary>
        public List<string> Lookup(string text)
        {
            if (string.IsNullOrEmpty(text)) return new List<string>();
            string t = text.Trim();
            if (wordPos.TryGetValue(t, out var pos)) return pos;
            if (wordPos.TryGetValue(t.Replace(" ", ""), out pos)) return pos;
            return new List<string>();
        }

        public bool IsNoun(string text) => Lookup(text).Contains("noun");
        public bool IsPos(string text, string pos) => Lookup(text).Contains(pos);

        // ------------------------------------------------------------------
        // STEP 1.1 + 1.2: the professor's segmentation
        // ------------------------------------------------------------------
        public List<string> SplitToSyllables(string sentence)
        {
            var seg = new NLPSegmentation(sentence);
            return seg.SplitToSyllable_List(ref stsDB).Select(t => t.getPhase()).ToList();
        }

        // ------------------------------------------------------------------
        // STEP 1 (all): segmentation + search each POS + longest match
        // ------------------------------------------------------------------
        public SegmentationResult Analyze(string sentence)
        {
            var result = new SegmentationResult { Sentence = sentence ?? string.Empty };
            if (!IsReady) { result.Error = string.IsNullOrEmpty(LoadError) ? "segmentation not loaded" : LoadError; return result; }
            if (string.IsNullOrWhiteSpace(sentence)) { result.Error = "empty sentence"; return result; }

            try
            {
                result.Syllables = SplitToSyllables(sentence);

                // Where every syllable is in the sentence (joined text keeps the sentence's own spaces)
                var pieces = new List<(string Text, int Start)>();
                int cursor = 0;
                foreach (string syl in result.Syllables)
                {
                    if (string.IsNullOrEmpty(syl)) continue;
                    int at = sentence.IndexOf(syl, cursor, StringComparison.Ordinal);
                    if (at < 0) throw new InvalidOperationException("syllable not found in sentence: " + syl);

                    // Split a connector glued to the next syllable ("เป็นกฎ" -> "เป็น" + "กฎ").
                    // Longest match joins them back when the glued text is part of a longer word.
                    string glued = Connectors.FirstOrDefault(c => syl.Length > c.Length && syl.StartsWith(c, StringComparison.Ordinal));
                    if (glued != null)
                    {
                        pieces.Add((glued, at));
                        pieces.Add((syl.Substring(glued.Length), at + glued.Length));
                    }
                    else
                    {
                        pieces.Add((syl, at));
                    }
                    cursor = at + syl.Length;
                }

                result.Words = LongestMatch(sentence, pieces);
            }
            catch (Exception ex)
            {
                result.Error = ex.Message;
            }
            return result;
        }

        /// <summary>
        /// Longest match, working from the last syllable back to the first (as in the professor's example):
        /// the syllable is searched alone, then joined with 1, 2, 3 ... syllables before it.
        /// The longest text that is found in any POS becomes one word.
        /// </summary>
        private List<SegmentedWord> LongestMatch(string sentence, List<(string Text, int Start)> pieces)
        {
            var words = new List<SegmentedWord>();
            int j = pieces.Count - 1;
            while (j >= 0)
            {
                int end = pieces[j].Start + pieces[j].Text.Length;
                var steps = new List<string>();
                int bestI = j;
                List<string> bestPos = new List<string>();

                if (IsThaiText(pieces[j].Text))
                {
                    for (int i = j; i >= 0 && j - i < MaxSyllablesPerWord; i--)
                    {
                        if (!IsThaiText(pieces[i].Text)) break;          // never join across English / symbols
                        string candidate = sentence.Substring(pieces[i].Start, end - pieces[i].Start);
                        if (candidate.Replace(" ", "").Length > maxWordLength) break;

                        var pos = Lookup(candidate);
                        steps.Add(pos.Count > 0
                            ? $"{candidate} → found in {string.Join(", ", pos)} ✓"
                            : $"{candidate} → not found");
                        if (pos.Count > 0) { bestI = i; bestPos = pos; }  // keep the LONGEST one found
                    }
                }
                else
                {
                    steps.Add($"{pieces[j].Text} → not Thai, kept as it is");
                }

                int start = pieces[bestI].Start;
                words.Insert(0, new SegmentedWord
                {
                    Text = sentence.Substring(start, end - start),
                    Start = start,
                    Length = end - start,
                    Pos = bestPos,
                    SearchSteps = steps,
                });
                j = bestI - 1;
            }
            return words;
        }

        private static bool IsThaiText(string s) => !string.IsNullOrEmpty(s) && s.Any(c => c >= '\u0E00' && c <= '\u0E7F');

        // ------------------------------------------------------------------
        // STEP 2: query patterns find X and Y on word boundaries
        // ------------------------------------------------------------------
        /// <summary>
        /// Tries the query patterns in their order. A pattern is used only if it can match with its FIRST
        /// group (X in "X เป็น Y", Y in "Y มี X เป็นส่วนหนึ่ง") not cutting through a word that longest match
        /// found in the data (e.g. กระเป๋าถือ|เป็น, not กระเป๋า|ถือเป็น). The rest (the connector, the other
        /// group) is still decided by the pattern itself.
        /// Inside that pattern the X/Y pair whose words are in the analyzer's POS (preferredPos) wins;
        /// on a tie, the X/Y the pattern finds on its own wins, so results only change where the words say so.
        /// Returns false when no pattern fits the words (the caller then uses the old regex-only way).
        /// </summary>
        public bool TryFindXY<TRule>(
            string sentence,
            SegmentationResult seg,
            IEnumerable<TRule> rules,
            Func<TRule, string> expandedRegexOf,
            out string x,
            out string y,
            out TRule matchedRule,
            string preferredPos = "noun")
        {
            x = string.Empty;
            y = string.Empty;
            matchedRule = default;
            if (seg == null || !seg.Ok || rules == null || seg.Sentence != sentence) return false;

            // Where the first group may end: anywhere except inside a word that was FOUND in the data.
            // (กระเป๋า|ถือ is not allowed because กระเป๋าถือ is a word; a glued piece the segmentation made,
            //  like "บายๆจัด", is not a word, so it doesn't block anything.)
            var allowedEnds = Enumerable.Range(1, sentence.Length)
                .Where(p => !seg.Words.Any(w => w.Found && w.Start < p && p < w.End))
                .ToList();

            foreach (TRule rule in rules)
            {
                string pattern = expandedRegexOf(rule);
                if (string.IsNullOrEmpty(pattern)) continue;

                Match plain;
                try { plain = Regex.Match(sentence, pattern, RegexOptions.IgnoreCase); }
                catch (ArgumentException) { continue; }
                if (!plain.Success) continue;
                string plainX = plain.Groups["x"].Value.Trim();
                string plainY = plain.Groups["y"].Value.Trim();

                // Where the first group (x or y) closes; the word-end check goes right after it.
                // A pattern the check can't be added to: stop here and let the old way decide.
                int closeAt = FirstGroupClose(pattern);
                if (closeAt < 0) return false;

                int bestScore = -1;
                string bestX = null, bestY = null;

                foreach (int end in allowedEnds)
                {
                    string fixedPattern = pattern.Substring(0, closeAt + 1)
                                        + "(?<=^.{" + end + "})"
                                        + pattern.Substring(closeAt + 1);
                    Match m;
                    try { m = Regex.Match(sentence, fixedPattern, RegexOptions.IgnoreCase | RegexOptions.Singleline); }
                    catch (ArgumentException) { continue; }
                    if (!m.Success) continue;

                    string xTrim = m.Groups["x"].Value.Trim();
                    string yTrim = m.Groups["y"].Value.Trim();
                    if (xTrim.Length == 0 || yTrim.Length == 0) continue;

                    int score = ((IsPos(xTrim, preferredPos) ? 1 : 0) + (IsPos(yTrim, preferredPos) ? 1 : 0)) * 2
                              + (xTrim == plainX && yTrim == plainY ? 1 : 0);
                    if (score > bestScore)   // other ties keep the first (shortest group)
                    {
                        bestScore = score;
                        bestX = xTrim;
                        bestY = yTrim;
                    }
                }

                if (bestX != null)
                {
                    x = bestX;
                    y = bestY;
                    matchedRule = rule;
                    return true;
                }
            }
            return false;
        }

        /// <summary>Index of the ")" that closes the first "(?&lt;x&gt;" or "(?&lt;y&gt;" group, or -1.</summary>
        private static int FirstGroupClose(string pattern)
        {
            int ix = pattern.IndexOf("(?<x>", StringComparison.Ordinal);
            int iy = pattern.IndexOf("(?<y>", StringComparison.Ordinal);
            int start = (ix < 0) ? iy : (iy < 0 ? ix : Math.Min(ix, iy));
            if (start < 0) return -1;

            int depth = 0;
            bool inClass = false;
            for (int i = start; i < pattern.Length; i++)
            {
                char c = pattern[i];
                if (c == '\\') { i++; continue; }                 // escaped character
                if (inClass) { if (c == ']') inClass = false; continue; }
                if (c == '[')
                {
                    inClass = true;
                    if (i + 1 < pattern.Length && pattern[i + 1] == '^') i++;
                    if (i + 1 < pattern.Length && pattern[i + 1] == ']') i++;   // "]" first in a class is literal
                    continue;
                }
                if (c == '(') depth++;
                else if (c == ')') { depth--; if (depth == 0) return i; }
            }
            return -1;
        }
    }
}
