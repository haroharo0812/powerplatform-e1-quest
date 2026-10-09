using System.Globalization;
using System.Text;

namespace PpQuest.Core.Fx;

/// <summary>
/// Power Fx のごく一部 (このゲームの題材の式が書ける範囲) の構文。
/// 数・文字列・真偽・識別子 ('引用' も可)・レコード {a: 1}・テーブル [1, 2]・演算子・関数呼び出し・ドット参照。
/// 本物の Power Fx の完全な実装ではない (委任の考え方を確かめるための模型)。
/// </summary>
public abstract record FxNode
{
    /// <summary>元の式の中の位置 (エラー表示用)。</summary>
    public int Pos { get; init; }
}

public sealed record NumNode(double Value) : FxNode;
public sealed record StrNode(string Value) : FxNode;
public sealed record BoolNode(bool Value) : FxNode;
public sealed record IdentNode(string Name) : FxNode;
public sealed record DotNode(FxNode Target, string Field) : FxNode;
public sealed record CallNode(string Name, IReadOnlyList<FxNode> Args) : FxNode;
public sealed record BinaryNode(string Op, FxNode Left, FxNode Right) : FxNode;
public sealed record UnaryNode(string Op, FxNode Operand) : FxNode;
public sealed record RecordNode(IReadOnlyList<(string Name, FxNode Value)> Fields) : FxNode;
public sealed record TableNode(IReadOnlyList<FxNode> Items) : FxNode;

/// <summary>名前付き数式 (App.Formulas の 1 行) や「コントロール.プロパティ: 式」。</summary>
public sealed record FxBinding(string Name, FxNode Body, string Source);

public sealed class FxSyntaxException(string message, int pos) : Exception(message)
{
    public int Pos { get; } = pos;
}

internal enum TokKind { Num, Str, Ident, Op, End }

internal sealed record Tok(TokKind Kind, string Text, int Pos);

public static class FxParser
{
    private static readonly string[] Ops = ["<=", ">=", "<>", "&&", "||", "=", "<", ">", "&", "+", "-", "*", "/", "(", ")", "{", "}", "[", "]", ",", ":", ".", "!", ";", "@"];

    private static bool IdentStart(char c) => char.IsLetter(c) || c == '_' || c > 0x2E80;
    private static bool IdentPart(char c) => IdentStart(c) || char.IsDigit(c);

    internal static List<Tok> Lex(string s)
    {
        var list = new List<Tok>();
        var i = 0;
        while (i < s.Length)
        {
            var c = s[i];
            if (char.IsWhiteSpace(c)) { i++; continue; }
            if (c == '/' && i + 1 < s.Length && s[i + 1] == '/') { while (i < s.Length && s[i] != '\n') i++; continue; }
            if (c == '/' && i + 1 < s.Length && s[i + 1] == '*')
            {
                var end = s.IndexOf("*/", i + 2, StringComparison.Ordinal);
                if (end < 0) throw new FxSyntaxException("コメント /* が閉じていません", i);
                i = end + 2;
                continue;
            }
            if (char.IsDigit(c))
            {
                var st = i;
                while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.')) i++;
                list.Add(new Tok(TokKind.Num, s[st..i], st));
                continue;
            }
            if (c == '"')
            {
                var sb = new StringBuilder();
                var st = i++;
                while (true)
                {
                    if (i >= s.Length) throw new FxSyntaxException("文字列の \" が閉じていません", st);
                    if (s[i] == '"')
                    {
                        if (i + 1 < s.Length && s[i + 1] == '"') { sb.Append('"'); i += 2; continue; }
                        i++;
                        break;
                    }
                    sb.Append(s[i++]);
                }
                list.Add(new Tok(TokKind.Str, sb.ToString(), st));
                continue;
            }
            if (c == '\'')
            {
                var st = i++;
                var end = s.IndexOf('\'', i);
                if (end < 0) throw new FxSyntaxException("名前の ' が閉じていません", st);
                list.Add(new Tok(TokKind.Ident, s[i..end], st));
                i = end + 1;
                continue;
            }
            if (IdentStart(c))
            {
                var st = i;
                while (i < s.Length && IdentPart(s[i])) i++;
                list.Add(new Tok(TokKind.Ident, s[st..i], st));
                continue;
            }
            var op = Ops.FirstOrDefault(o => string.CompareOrdinal(s, i, o, 0, o.Length) == 0);
            if (op is null) throw new FxSyntaxException($"使えない文字「{c}」", i);
            list.Add(new Tok(TokKind.Op, op, i));
            i += op.Length;
        }
        list.Add(new Tok(TokKind.End, "", s.Length));
        return list;
    }

    /// <summary>式 1 つを解析する。</summary>
    public static FxNode Parse(string text)
    {
        var p = new Parser(Lex(text));
        var node = p.Expr();
        p.Expect(TokKind.End);
        return node;
    }

    /// <summary>
    /// 「名前 = 式;」の並び (App.Formulas) を解析する。
    /// 「名前(引数: 型): 型 = 式;」の利用者定義関数と「名前 := Type(...);」の型定義は、本体の式だけを解析する。
    /// </summary>
    public static IReadOnlyList<FxBinding> ParseFormulas(string text)
    {
        var list = new List<FxBinding>();
        foreach (var part in SplitStatements(text))
        {
            // 行頭の // コメントは名前の一部にしない
            var t = string.Join("\n", part.Split('\n').Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal))).Trim();
            if (t.Length == 0) continue;
            var colonEq = t.IndexOf(":=", StringComparison.Ordinal);
            if (colonEq > 0)
            {
                list.Add(new FxBinding(t[..colonEq].Trim(), Parse(t[(colonEq + 2)..]), t));
                continue;
            }
            var eq = FindTopLevelEquals(t);
            if (eq < 0) throw new FxSyntaxException($"「名前 = 式」の形ではありません: {Shorten(t)}", 0);
            var head = t[..eq].Trim();
            var body = t[(eq + 1)..].Trim();
            if (body.StartsWith('{') && head.Contains('(') && body.EndsWith('}'))
            {
                // 振る舞いの利用者定義関数: { 式1; 式2 }
                foreach (var stmt in SplitStatements(body[1..^1]))
                    if (stmt.Trim().Length > 0) list.Add(new FxBinding(head, Parse(stmt), stmt));
                continue;
            }
            list.Add(new FxBinding(head, Parse(body), t));
        }
        return list;
    }

    private static string Shorten(string s) => s.Length > 40 ? s[..40] + "…" : s;

    /// <summary>文字列・括弧の外にある ; で区切る。</summary>
    public static IEnumerable<string> SplitStatements(string text)
    {
        var depth = 0;
        var inStr = false;
        var start = 0;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (c == '"') inStr = !inStr;
            if (inStr) continue;
            if (c is '(' or '{' or '[') depth++;
            else if (c is ')' or '}' or ']') depth--;
            else if (c == ';' && depth == 0)
            {
                yield return text[start..i];
                start = i + 1;
            }
        }
        if (start < text.Length) yield return text[start..];
    }

    /// <summary>トップレベルの最初の「=」(比較の = ではなく定義の =)。名前の後ろの最初の = とする。</summary>
    private static int FindTopLevelEquals(string t)
    {
        var depth = 0;
        for (var i = 0; i < t.Length; i++)
        {
            var c = t[i];
            if (c is '(' or '{' or '[') depth++;
            else if (c is ')' or '}' or ']') depth--;
            else if (c == '=' && depth == 0 && (i == 0 || (t[i - 1] != '<' && t[i - 1] != '>' && t[i - 1] != ':'))) return i;
        }
        return -1;
    }

    private sealed class Parser(List<Tok> toks)
    {
        private int _i;

        private Tok Cur => toks[_i];

        private bool IsOp(string op) => Cur.Kind == TokKind.Op && Cur.Text == op;

        private bool IsWord(string w) => Cur.Kind == TokKind.Ident && Cur.Text.Equals(w, StringComparison.OrdinalIgnoreCase);

        public void Expect(TokKind k)
        {
            if (Cur.Kind != k) throw new FxSyntaxException(k == TokKind.End ? $"式の終わりに余分なもの「{Cur.Text}」" : "式が途中で終わっています", Cur.Pos);
        }

        private void ExpectOp(string op)
        {
            if (!IsOp(op)) throw new FxSyntaxException($"「{op}」が必要です (見つかったのは「{Cur.Text}」)", Cur.Pos);
            _i++;
        }

        /// <summary>「式; 式」(振る舞いの式の並び) を含む式。</summary>
        public FxNode Expr()
        {
            var l = Or();
            while (IsOp(";"))
            {
                var pos = Cur.Pos;
                _i++;
                if (IsOp(")") || Cur.Kind == TokKind.End) break;
                l = new BinaryNode(";", l, Or()) { Pos = pos };
            }
            return l;
        }

        private FxNode Or()
        {
            var l = OrCore();
            if (IsWord("As") && toks[_i + 1].Kind == TokKind.Ident)
            {
                // 「表 As 名前」(ForAll などで行に名前を付ける)
                var pos = Cur.Pos;
                _i++;
                var name = Cur.Text;
                _i++;
                l = new BinaryNode("as", l, new IdentNode(name) { Pos = pos }) { Pos = pos };
            }
            return l;
        }

        private FxNode OrCore()
        {
            var l = And();
            while (IsOp("||") || IsWord("Or"))
            {
                var pos = Cur.Pos;
                _i++;
                l = new BinaryNode("||", l, And()) { Pos = pos };
            }
            return l;
        }

        private FxNode And()
        {
            var l = Cmp();
            while (IsOp("&&") || IsWord("And"))
            {
                var pos = Cur.Pos;
                _i++;
                l = new BinaryNode("&&", l, Cmp()) { Pos = pos };
            }
            return l;
        }

        private FxNode Cmp()
        {
            var l = Concat();
            while (Cur.Kind == TokKind.Op && Cur.Text is "=" or "<>" or "<" or ">" or "<=" or ">=" || IsWord("in") || IsWord("exactin"))
            {
                var op = Cur.Kind == TokKind.Ident ? Cur.Text.ToLowerInvariant() : Cur.Text;
                var pos = Cur.Pos;
                _i++;
                l = new BinaryNode(op, l, Concat()) { Pos = pos };
            }
            return l;
        }

        private FxNode Concat()
        {
            var l = Add();
            while (IsOp("&"))
            {
                var pos = Cur.Pos;
                _i++;
                l = new BinaryNode("&", l, Add()) { Pos = pos };
            }
            return l;
        }

        private FxNode Add()
        {
            var l = Mul();
            while (IsOp("+") || IsOp("-"))
            {
                var op = Cur.Text;
                var pos = Cur.Pos;
                _i++;
                l = new BinaryNode(op, l, Mul()) { Pos = pos };
            }
            return l;
        }

        private FxNode Mul()
        {
            var l = Unary();
            while (IsOp("*") || IsOp("/"))
            {
                var op = Cur.Text;
                var pos = Cur.Pos;
                _i++;
                l = new BinaryNode(op, l, Unary()) { Pos = pos };
            }
            return l;
        }

        private FxNode Unary()
        {
            if (IsOp("!") || IsWord("Not") && toks[_i + 1].Text != "(")
            {
                var pos = Cur.Pos;
                _i++;
                return new UnaryNode("!", Unary()) { Pos = pos };
            }
            if (IsOp("-"))
            {
                var pos = Cur.Pos;
                _i++;
                return new UnaryNode("-", Unary()) { Pos = pos };
            }
            return Postfix();
        }

        private FxNode Postfix()
        {
            var n = Primary();
            while (IsOp("."))
            {
                _i++;
                if (Cur.Kind != TokKind.Ident) throw new FxSyntaxException(". の後に名前が必要です", Cur.Pos);
                var field = Cur;
                _i++;
                if (n is IdentNode owner && IsOp("("))
                {
                    // コネクタの呼び出し (Office365Users.MyProfileV2() など) やフローの .Run()
                    _i++;
                    var args = new List<FxNode>();
                    if (!IsOp(")"))
                    {
                        args.Add(Expr());
                        while (IsOp(",")) { _i++; args.Add(Expr()); }
                    }
                    ExpectOp(")");
                    n = new CallNode(owner.Name + "." + field.Text, args) { Pos = owner.Pos };
                    continue;
                }
                n = new DotNode(n, field.Text) { Pos = field.Pos };
            }
            return n;
        }

        private FxNode Primary()
        {
            var t = Cur;
            switch (t.Kind)
            {
                case TokKind.Num:
                    _i++;
                    return new NumNode(double.Parse(t.Text, CultureInfo.InvariantCulture)) { Pos = t.Pos };
                case TokKind.Str:
                    _i++;
                    return new StrNode(t.Text) { Pos = t.Pos };
                case TokKind.Ident:
                    _i++;
                    if (t.Text.Equals("true", StringComparison.OrdinalIgnoreCase)) return new BoolNode(true) { Pos = t.Pos };
                    if (t.Text.Equals("false", StringComparison.OrdinalIgnoreCase)) return new BoolNode(false) { Pos = t.Pos };
                    if (IsOp("("))
                    {
                        _i++;
                        var args = new List<FxNode>();
                        if (!IsOp(")"))
                        {
                            args.Add(Expr());
                            while (IsOp(",")) { _i++; args.Add(Expr()); }
                        }
                        ExpectOp(")");
                        return new CallNode(t.Text, args) { Pos = t.Pos };
                    }
                    return new IdentNode(t.Text) { Pos = t.Pos };
                case TokKind.Op when t.Text == "(":
                    {
                        _i++;
                        var e = Expr();
                        ExpectOp(")");
                        return e;
                    }
                case TokKind.Op when t.Text == "{":
                    {
                        _i++;
                        var fields = new List<(string, FxNode)>();
                        while (!IsOp("}"))
                        {
                            if (Cur.Kind != TokKind.Ident) throw new FxSyntaxException("レコードの項目名が必要です", Cur.Pos);
                            var name = Cur.Text;
                            _i++;
                            ExpectOp(":");
                            fields.Add((name, Expr()));
                            if (IsOp(",")) _i++;
                            else break;
                        }
                        ExpectOp("}");
                        return new RecordNode(fields) { Pos = t.Pos };
                    }
                case TokKind.Op when t.Text == "[":
                    {
                        _i++;
                        var items = new List<FxNode>();
                        if (!IsOp("]"))
                        {
                            items.Add(Expr());
                            while (IsOp(",")) { _i++; items.Add(Expr()); }
                        }
                        ExpectOp("]");
                        return new TableNode(items) { Pos = t.Pos };
                    }
                default:
                    throw new FxSyntaxException(t.Kind == TokKind.End ? "式が途中で終わっています" : $"ここに「{t.Text}」は置けません", t.Pos);
            }
        }
    }

    /// <summary>式に出てくる識別子 (関数名を除く) を全部。</summary>
    public static IEnumerable<string> Identifiers(FxNode n) => n switch
    {
        IdentNode i => [i.Name],
        DotNode d => Identifiers(d.Target),
        CallNode c => c.Args.SelectMany(Identifiers),
        BinaryNode b => Identifiers(b.Left).Concat(Identifiers(b.Right)),
        UnaryNode u => Identifiers(u.Operand),
        RecordNode r => r.Fields.SelectMany(f => Identifiers(f.Value)),
        TableNode t => t.Items.SelectMany(Identifiers),
        _ => [],
    };

    /// <summary>式に出てくる関数名を全部。</summary>
    public static IEnumerable<string> Functions(FxNode n) => n switch
    {
        CallNode c => new[] { c.Name }.Concat(c.Args.SelectMany(Functions)),
        DotNode d => Functions(d.Target),
        BinaryNode b => Functions(b.Left).Concat(Functions(b.Right)),
        UnaryNode u => Functions(u.Operand),
        RecordNode r => r.Fields.SelectMany(f => Functions(f.Value)),
        TableNode t => t.Items.SelectMany(Functions),
        _ => [],
    };
}
