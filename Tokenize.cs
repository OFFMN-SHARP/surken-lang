using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Surken
{
    public class Tokenize
    {
        public List<Exception> ErrorList = new();
        static readonly string ExtraIdent = "!@#$%^&*()=+_-,.?`~:;<>|[]{}/'";
        public enum StringType
        {SOF='"',EOF='"'}
        public enum TokenType
        {
            Identifier, Number, String
        }
        public record Token(TokenType Type,int Position,string Text);
        public string Src=string.Empty;
        public Tokenize(string _src) { 
            Src = _src;
        }
        public List<Token> StartTokenize()
        {
            int Index = 0;
            List<Token> tokens = new List<Token>();
            char Current()=> Index<Src.Length ? Src[Index] : '\0';
            char Where(int index) => index < Src.Length ? Src[index] : '\0';
            char Go(int index=1)=> Index+index<Src.Length? Where(Index + index) : '\0';
            char Back(int index = 1) => Index - index < Src.Length && Index - index >= 0 ? Where(Index - index) : '\0';
            char[] BackArry(int index) => Index - index < Src.Length && Index - index >= 0 ? Src.Substring(Index - index, index).ToCharArray() : new[] { '\0' };
            string Slice(int start,int end) => Src.Substring(start,end-start);
            //char Next(int index = 1){ Index = Index + index;return Index<Src.Length? Current() : '\0';}
            bool AtEnd() =>Index >= Src.Length;
            bool AtEndOf() => Current() == '\0';
            static bool IsIdentStart(char c) => char.IsAsciiLetter(c) || ExtraIdent.Contains(c);
            static bool IsIdentChar(char c) => IsIdentStart(c) || char.IsAsciiDigit(c);
            void PushError(Exception _type,string[] _desc,int _pos,string code)
            {
                string Description = string.Empty;
                foreach (var _s in _desc)
                    Description += "    " + _s;
                ErrorList.Add(new Exception($@"Error [{code}]:
    Position-in:{_pos}
    Type:Tokenize.{_type.GetType().Name}
    From-description:
{Description}"));
            }
            while (!AtEnd())
            {
                if (char.IsWhiteSpace(Current()) || Current() == '\0')
                {Index++;continue;}
                if(Current()==(char)StringType.SOF)
                    tokens.Add(new Token(TokenType.String, Index++, ((Func<string>)(() => {
                        int i = Index;
                        while (!AtEndOf() &&(Current() != (char)StringType.EOF ||BackArry(Index).Reverse().TakeWhile(c => c == '\\').Count() % 2 == 1))Index++;
                        if (AtEndOf() && !Current().Equals((char)StringType.EOF))
                            PushError(new KeyNotFoundException(),
                                new[] { "I-parsered:TokenType.String", "Why-miss:[String.EOF]char" }
                                , Index, "Tokenize-001");
                        int _i = Index;
                        Index+=1;
                        if (Slice(i, _i).Contains("\\\""))
                            return Slice(i, _i).Replace("\\\"", "\"");
                        return Slice(i, _i);
                    }))()));
                if (char.IsDigit(Current()))
                    tokens.Add(new Token(TokenType.Number, Index, ((Func<string>)(() => {
                        int i = Index;
                        while (char.IsDigit(Current())) Index++;
                        return Slice(i, Index);
                    }))()));
                if(char.IsDigit(Go())&&Current()=='-')
                    tokens.Add(new Token(TokenType.Number, Index, ((Func<string>)(() => {
                        int i = Index;
                        do { Index++; }while (char.IsDigit(Current())) ;
                        return Slice(i, Index);
                    }))()));
                if (IsIdentChar(Current()))
                    tokens.Add(new Token(TokenType.Identifier, Index, ((Func<string>)(() => {
                        int i = Index;
                        while (IsIdentChar(Current()) && !(Current() == '-' && char.IsDigit(Go()))) Index++;
                        return Slice(i, Index);
                    }))()));
            }
            return tokens;
        }
    }
}
