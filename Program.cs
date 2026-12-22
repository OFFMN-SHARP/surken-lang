using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
namespace Surken
{
    internal class Program
    {
        string FilePath = string.Empty;
        static void Main(string[] args)
        {
            new ActionExecutor(new Tokenize(File.ReadAllText(args[0])).StartTokenize()).Run();
        }
        void InstallBinaryLibray()
        {

        }
    }
}
