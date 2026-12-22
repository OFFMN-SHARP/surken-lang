using System;
using System.Collections.Generic;
using System.IO;

namespace Surken
{
    public class ActionExecutor
    {
        public List<Tokenize.Token> Tokens;
        private int _ip;

        // 运行状态（按指令名猜的最小模型，语义不对就改这几个方法）
        private readonly Dictionary<string, string?> _vars = new();
        private readonly Dictionary<string, Point> _points = new();
        private string? _file;
        private string _fileText = "";
        private bool _fileDirty;
        private bool _autoCreateFile;
        private string? _doPointer;   // do <ptr> 的上下文

        private sealed class Point
        {
            public int X;          // 先当 offset 用
            public int Y;          // 预留
            public string? Value;
        }

        public ActionExecutor(List<Tokenize.Token> tokens)
        {
            Tokens = tokens;
        }

        public void Run()
        {
            _ip = 0;
            while (_ip < Tokens.Count)
            {
                var t = Tokens[_ip++];
                if (t.Type != Tokenize.TokenType.Identifier)
                    throw Err(t, $"这里应该是助记符，实际是 {t.Type}: {t.Text}");
                Execute(t);
            }
            Flush();
        }

        private void Execute(Tokenize.Token token)
        {
            var op = token.Text;
            if (op.StartsWith('.')) { Directive(token); return; }

            switch (op)
            {
                case "make-var":
                    _vars[ArgIdent()] = null;
                    break;

                case "clear-value":
                    {
                        var name = ArgIdent();
                        if (!_vars.ContainsKey(name)) throw Err(token, $"变量未定义: {name}");
                        _vars[name] = null;
                        break;
                    }

                case "make-point":
                    foreach (var n in ArgList()) _points[n] = new Point();
                    break;

                case "in-file":
                    OpenFile(ArgString());
                    break;

                case "move-pointer":
                    {
                        var names = ArgList();
                        int x = ArgNumber(), y = ArgNumber();
                        foreach (var n in names)
                        {
                            if (!_points.TryGetValue(n, out var p)) throw Err(token, $"指针未定义: {n}");
                            p.X = x;
                            p.Y = y;
                        }
                        break;
                    }

                case "do":
                    {
                        var ptr = ArgIdent();
                        var next = Next();
                        if (next.Type != Tokenize.TokenType.Identifier)
                            throw Err(next, "do 后面必须跟一条指令");

                        var saved = _doPointer;
                        _doPointer = ptr;
                        Execute(next);            // do 只包一条指令
                        _doPointer = saved;
                        break;
                    }

                case "write-value":
                    {
                        var text = ArgString();
                        var ptr = _doPointer ?? throw Err(token, "write-value 需要 do <pointer> 上下文");
                        if (!_points.TryGetValue(ptr, out var p)) throw Err(token, $"指针未定义: {ptr}");

                        p.Value = text;
                        if (_file is not null)
                        {
                            var off = Math.Clamp(p.X, 0, _fileText.Length);
                            _fileText = _fileText.Insert(off, text);
                            p.X = off + text.Length;
                            _fileDirty = true;
                        }
                        break;
                    }

                default:
                    throw Err(token, $"未知指令: {op}");
            }
        }

        private void Directive(Tokenize.Token token)
        {
            var text = token.Text;
            var eq = text.IndexOf('=');
            if (eq <= 1) throw Err(token, $"指令格式应为 .name=value: {text}");

            var name = text.Substring(1, eq - 1);
            var value = text.Substring(eq + 1);

            // 兼容 tokenizer 把值切成独立 Number 的情况：.auto_createfile= 0
            if (value.Length == 0 && _ip < Tokens.Count &&
                Tokens[_ip].Type == Tokenize.TokenType.Number)
                value = Tokens[_ip++].Text;

            switch (name)
            {
                case "auto_createfile":
                    _autoCreateFile = value != "0";
                    break;
                default:
                    throw Err(token, $"未知指令: .{name}");
            }
        }

        private void OpenFile(string path)
        {
            _file = path;
            if (File.Exists(path))
                _fileText = File.ReadAllText(path);
            else if (_autoCreateFile)
                _fileText = "";
            else
                throw new Exception($"in-file: 文件不存在 {path}（.auto_createfile=0）");

            _fileDirty = false;
        }

        private void Flush()
        {
            if (_file is not null && _fileDirty)
                File.WriteAllText(_file, _fileText);
        }

        // ---------- 取操作数 ----------

        private Tokenize.Token Next()
        {
            if (_ip >= Tokens.Count) throw new Exception("意外的 token 结尾");
            return Tokens[_ip++];
        }

        private string ArgIdent()
        {
            var t = Next();
            if (t.Type != Tokenize.TokenType.Identifier)
                throw Err(t, $"期望 Identifier，得到 {t.Type}: {t.Text}");
            return t.Text;
        }

        private string ArgString()
        {
            var t = Next();
            if (t.Type != Tokenize.TokenType.String)
                throw Err(t, $"期望 String，得到 {t.Type}: {t.Text}");
            return t.Text;
        }

        private int ArgNumber()
        {
            var t = Next();
            if (t.Type != Tokenize.TokenType.Number || !int.TryParse(t.Text, out var v))
                throw Err(t, $"期望 Number，得到 {t.Type}: {t.Text}");
            return v;
        }

        private string[] ArgList()
        {
            // ptr1,ptr2,ptr3 是一个 Identifier（ExtraIdent 里含 ','）
            var s = ArgIdent();
            var parts = s.Split(',', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) throw new Exception($"空列表: {s}");
            return parts;
        }

        private static Exception Err(Tokenize.Token t, string msg) =>
            new($"[{t.Position}] {msg}");
    }
}
