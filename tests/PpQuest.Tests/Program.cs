using System.Text;
using PpQuest.Core.Kit;
using PpQuest.Core.Sim;

namespace PpQuest.Tests;

internal static class Program
{
    /// <summary>
    /// dotnet run                       … 全テストを実行
    /// dotnet run -- --filter Fx        … 名前に Fx を含むものだけ
    /// dotnet run -- --kit &lt;フォルダ&gt;   … 構築キットを書き出す
    /// dotnet run -- --make-icon &lt;パス&gt;
    /// </summary>
    [STAThread]
    private static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        var kit = Array.IndexOf(args, "--kit");
        if (kit >= 0 && kit + 1 < args.Length)
        {
            foreach (var f in KitWriter.Write(args[kit + 1], SampleData.Build())) Console.WriteLine(f);
            return 0;
        }

        var icon = Array.IndexOf(args, "--make-icon");
        if (icon >= 0 && icon + 1 < args.Length)
        {
            IconMaker.Write(args[icon + 1]);
            Console.WriteLine($"アイコンを書き出しました: {args[icon + 1]}");
            return 0;
        }

        var fi = Array.IndexOf(args, "--filter");
        return TestRunner.Run(fi >= 0 && fi + 1 < args.Length ? args[fi + 1] : null);
    }
}
