using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace BuildGlue
{
    public enum DateTag { Ok, Good, Bad }

    // One answer the player can pick, the suitor's reply, and what it does to their happiness.
    public class DateChoice
    {
        public string playerLine;
        public string reply;
        public DateTag tag = DateTag.Ok;
        public int delta;
        public List<DateChoice> children = new List<DateChoice>();

        // Good and bad answers always end their branch. A normal answer ends it only when nothing follows.
        public bool EndsBranch { get { return tag != DateTag.Ok || children.Count == 0; } }
    }

    // One date, loaded from a plain text file in Resources/DateScripts (see the README there for the format).
    public class DateScript
    {
        public string id;
        public string suitorName = "Suitor";
        public string hint = "";
        public string portrait = "";
        public string reward = "";
        public string intro = "...";
        public string passText = "They are charmed.";
        public string failText = "They have had enough.";
        public bool isFinal;
        public int start = 5, max = 10, pass = 6;
        public int okGain = 1, goodGain = 3, badLoss = 3;
        public List<DateChoice> roots = new List<DateChoice>();

        public static DateScript Parse(string id, string text, List<string> warnings)
        {
            DateScript s = new DateScript { id = id };
            List<DateChoice> stack = new List<DateChoice>();
            bool inTree = false;
            string[] lines = text.Replace("\r", "").Split('\n');

            for (int n = 0; n < lines.Length; n++)
            {
                string raw = lines[n];
                string t = raw.Trim();
                if (t.Length == 0 || t.StartsWith("#")) continue;

                if (t.StartsWith("-"))
                {
                    inTree = true;
                    int indent = 0;
                    for (int i = 0; i < raw.Length && (raw[i] == ' ' || raw[i] == '\t'); i++) indent += raw[i] == '\t' ? 2 : 1;
                    int depth = indent / 2;
                    if (depth > stack.Count)
                    {
                        warnings.Add(id + " line " + (n + 1) + ": indented too far, treated as the next level down.");
                        depth = stack.Count;
                    }

                    DateChoice choice = ParseChoice(s, t.Substring(1).Trim(), id, n + 1, warnings);
                    List<DateChoice> siblings = depth == 0 ? s.roots : stack[depth - 1].children;
                    if (depth > 0 && stack[depth - 1].tag != DateTag.Ok)
                        warnings.Add(id + " line " + (n + 1) + ": follows a good/bad answer, which ends its branch. It will never be shown.");
                    siblings.Add(choice);
                    while (stack.Count > depth) stack.RemoveAt(stack.Count - 1);
                    stack.Add(choice);
                    continue;
                }

                if (inTree) { warnings.Add(id + " line " + (n + 1) + ": header lines must come before the first '-' answer. Ignored."); continue; }

                int colon = t.IndexOf(':');
                if (colon <= 0) { warnings.Add(id + " line " + (n + 1) + ": not understood. Ignored."); continue; }
                string key = t.Substring(0, colon).Trim().ToLowerInvariant();
                string value = t.Substring(colon + 1).Trim().Replace("\\n", "\n");
                switch (key)
                {
                    case "name": s.suitorName = value; break;
                    case "hint": s.hint = value; break;
                    case "portrait": s.portrait = value; break;
                    case "reward": s.reward = value.ToLowerInvariant(); break;
                    case "intro": s.intro = value; break;
                    case "passtext": s.passText = value; break;
                    case "failtext": s.failText = value; break;
                    case "final": s.isFinal = value.ToLowerInvariant() == "true"; break;
                    case "start": s.start = Int(value, s.start); break;
                    case "max": s.max = Mathf.Max(1, Int(value, s.max)); break;
                    case "pass": s.pass = Int(value, s.pass); break;
                    case "ok": s.okGain = Int(value, s.okGain); break;
                    case "good": s.goodGain = Int(value, s.goodGain); break;
                    case "bad": s.badLoss = Mathf.Abs(Int(value, s.badLoss)); break;
                    default: warnings.Add(id + " line " + (n + 1) + ": unknown setting '" + key + "'. Ignored."); break;
                }
            }

            if (s.roots.Count == 0) warnings.Add(id + ": no answers found.");
            s.start = Mathf.Clamp(s.start, 1, s.max);
            return s;
        }

        // "Player line => Suitor reply | tag [number]"
        private static DateChoice ParseChoice(DateScript s, string body, string id, int lineNo, List<string> warnings)
        {
            DateChoice c = new DateChoice();
            string tagPart = "ok";
            int bar = body.LastIndexOf(" | ");
            if (bar >= 0) { tagPart = body.Substring(bar + 3).Trim(); body = body.Substring(0, bar).Trim(); }

            int arrow = body.IndexOf("=>");
            if (arrow >= 0) { c.playerLine = body.Substring(0, arrow).Trim(); c.reply = body.Substring(arrow + 2).Trim(); }
            else { c.playerLine = body; c.reply = "..."; warnings.Add(id + " line " + lineNo + ": no '=>' reply."); }

            string[] bits = tagPart.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            string word = bits.Length > 0 ? bits[0].ToLowerInvariant() : "ok";
            int amount;
            bool hasAmount = bits.Length > 1 && int.TryParse(bits[1].Replace("+", ""), NumberStyles.Integer, CultureInfo.InvariantCulture, out amount);
            amount = 0;
            if (hasAmount) int.TryParse(bits[1].Replace("+", ""), NumberStyles.Integer, CultureInfo.InvariantCulture, out amount);

            switch (word)
            {
                case "good": c.tag = DateTag.Good; c.delta = hasAmount ? Mathf.Abs(amount) : s.goodGain; break;
                case "bad": c.tag = DateTag.Bad; c.delta = -(hasAmount ? Mathf.Abs(amount) : s.badLoss); break;
                case "ok": c.tag = DateTag.Ok; c.delta = hasAmount ? amount : s.okGain; break;
                default:
                    warnings.Add(id + " line " + lineNo + ": unknown tag '" + word + "' (use ok, good or bad). Treated as ok.");
                    c.delta = s.okGain;
                    break;
            }
            return c;
        }

        private static int Int(string value, int fallback)
        {
            int result;
            return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out result) ? result : fallback;
        }
    }
}
