using PpQuest.App.Engine;
using PpQuest.Core.Game;
using PpQuest.Core.Sim;

namespace PpQuest.App;

internal static class Program
{
    /// <summary>
    /// 起動。引数:
    ///   --shots &lt;フォルダ&gt;   全画面を PNG に書き出して終了 (窓は開かない)
    /// </summary>
    [STAThread]
    private static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        var shots = Array.IndexOf(args, "--shots");
        if (shots >= 0 && shots + 1 < args.Length)
        {
            Shots.Run(Path.GetFullPath(args[shots + 1]), SampleData.Build());
            return 0;
        }

        var progressPath = GameProgress.DefaultPath;
        var kitDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "工房クエスト", "構築キット");
        using var game = new Game(GameProgress.Load(progressPath), progressPath, SampleData.Build(), kitDir);
        Application.Run(new GameForm(game));
        return 0;
    }
}
