using PpQuest.App;
using PpQuest.App.Art;
using PpQuest.App.Engine;
using PpQuest.App.Scenes;
using PpQuest.Core.Content;
using PpQuest.Core.Fx;
using PpQuest.Core.Game;
using PpQuest.Core.Sim;

namespace PpQuest.Tests;

internal static class TestGame
{
    public static Game Create(GameProgress? progress = null) =>
        new(progress ?? new GameProgress(), Path.Combine(Path.GetTempPath(), "ppq_never.json"),
            Shared.Data, Path.Combine(Path.GetTempPath(), "ppq_kit_never"), headless: true);
}

public static class TextFitTests
{
    [Test]
    public static void すべての台詞が会話窓3行に収まる()
    {
        using var game = TestGame.Create();
        foreach (var s in StageCatalog.All)
            foreach (var b in s.Beats)
            {
                var text = game.Facts.Fill(b.Text);
                var n = PixelCanvas.Wrap(text, Ui.DialogTextWidth).Count;
                Assert.True(n <= Ui.DialogMaxLines, $"STAGE {s.No} {b.Scene}: {n} 行「{text}」");
            }
    }

    [Test]
    public static void すべての台詞が会話窓3行に収まる_小さいデータ()
    {
        var facts = new SimFacts(SampleData.Build(requestCount: 300));
        foreach (var b in StageCatalog.All.SelectMany(s => s.Beats))
        {
            var text = facts.Fill(b.Text);
            Assert.True(PixelCanvas.Wrap(text, Ui.DialogTextWidth).Count <= Ui.DialogMaxLines, text);
        }
    }

    [Test]
    public static void クイズと用語が枠に収まる()
    {
        foreach (var q in StageCatalog.All.SelectMany(s => s.Quiz))
        {
            Assert.True(PixelCanvas.Wrap(q.Question, 320).Count <= 2, q.Question);
            Assert.True(q.Choices.All(c => PixelCanvas.Measure(c) <= 300), q.Question);
            Assert.True(PixelCanvas.Wrap("せいかい!  " + q.Explanation, Ui.DialogTextWidth).Count <= Ui.DialogMaxLines, q.Explanation);
        }
        foreach (var t in StageCatalog.All.SelectMany(s => s.Terms))
        {
            var wl = PixelCanvas.Wrap(t.Word, 184).Count;
            Assert.True(wl <= 2, t.Word);
            Assert.True(PixelCanvas.Wrap(t.Description, 184).Count <= 9 - wl, t.Word);
        }
        foreach (var s in StageCatalog.All)
        {
            Assert.True(PixelCanvas.Measure(s.Goal) <= 350, s.Goal);
            Assert.True(PixelCanvas.Measure($"STAGE {s.No}  {s.Title}") <= 290, s.Title);
        }
    }
}

public static class ArtTests
{
    [Test]
    public static void 台本の場面と描画関数が一対一()
    {
        var used = StageCatalog.All.SelectMany(s => s.Beats).Select(b => b.Scene).ToHashSet();
        foreach (var u in used) Assert.True(StageArt.Has(u), $"描画関数がない: {u}");
        foreach (var n in StageArt.SceneNames) Assert.True(used.Contains(n), $"使われていない: {n}");
    }

    private static void DrawAll(SimFacts facts)
    {
        using var c = new PixelCanvas();
        var ctx = new ArtContext(facts);
        var plain = new List<string>();
        foreach (var name in StageArt.SceneNames)
            foreach (var t in new[] { 0.0, 0.4, 1.9, 3.3, 5.2, 13.7 })
            {
                c.Clear(0);
                StageArt.Draw(name, c, t, ctx);
                var colors = new HashSet<int>();
                for (var y = StageArt.Top; y < StageArt.Bottom; y += 7)
                    for (var x = 0; x < PixelCanvas.W; x += 7)
                        colors.Add(c.Buffer.GetPixel(x, y).ToArgb());
                if (colors.Count < 3) plain.Add($"{name} t={t}");
                for (var y = StageArt.Bottom + 4; y < PixelCanvas.H; y += 3)
                    for (var x = 0; x < PixelCanvas.W; x += 3)
                        Assert.Equal(System.Drawing.Color.Black.ToArgb(), c.Buffer.GetPixel(x, y).ToArgb(), $"{name} t={t} が会話窓 ({x},{y}) に描いた");
            }
        Assert.True(plain.Count == 0, "ほぼ無地: " + string.Join(", ", plain));
    }

    [Test]
    public static void 題材のデータで全場面を描ける() => DrawAll(Shared.Facts);

    [Test]
    public static void 小さいデータでも全場面を描ける() => DrawAll(new SimFacts(SampleData.Build(requestCount: 300)));
}

public static class SceneTests
{
    [Test]
    public static void 台詞は1回目で全文2回目で次へ()
    {
        using var game = TestGame.Create();
        var s = new StageScene(game, StageCatalog.Get(1));
        game.Go(s, fade: false);
        s.Update(0.05);
        Assert.False(s.TextDone);
        s.Next();
        Assert.True(s.TextDone);
        s.Next();
        Assert.Equal(1, s.BeatIndex);
        s.Prev();
        Assert.Equal(0, s.BeatIndex);
    }

    [Test]
    public static void 最後のコマの次はクイズ_クイズの後は結果()
    {
        using var game = TestGame.Create();
        var st = StageCatalog.Get(10);
        var s = new StageScene(game, st, st.Beats.Count - 1);
        game.Go(s, fade: false);
        s.CompleteText();
        s.Next();
        var q = (QuizScene)game.Current;
        for (var i = 0; i < st.Quiz.Count; i++)
        {
            q.Choose(q.CorrectShownIndex);
            q.NextQuestion();
        }
        Assert.True(game.Current is ResultScene);
        Assert.True(game.Progress.Of(10).Cleared);
    }

    [Test]
    public static void マップは2章16ステージで鍵のかかった所には入れない()
    {
        using var game = TestGame.Create();
        Assert.Equal(10, MapScene.Nodes.Length);
        Assert.Equal(StageCatalog.All.Count, MapScene.StageCount);
        var r = new MapScene(game, StageCatalog.RehireFirst);
        game.Go(r, fade: false);
        Assert.Equal(1, r.Chapter);
        r.Key(Keys.PageUp);
        Assert.Equal(0, r.Chapter);
        r.Key(Keys.PageDown);
        Assert.Equal(StageCatalog.RehireFirst, r.Selected);
        r.Key(Keys.Enter);
        Assert.True(game.Current is StageScene, "再雇用支援編の最初は最初から入れる");
        var m = new MapScene(game, 5);
        game.Go(m, fade: false);
        m.Key(Keys.Enter);
        Assert.True(game.Current is MapScene);
        game.Go(new MapScene(game, 1), fade: false);
        game.Current.Key(Keys.Enter);
        Assert.True(game.Current is StageScene);
    }

    [Test]
    public static void タイトルから各画面へ()
    {
        using var game = TestGame.Create();
        void Pick(int index, Type expected)
        {
            var t = new TitleScene(game);
            game.Go(t, fade: false);
            for (var i = 0; i < index; i++) t.Key(Keys.Down);
            t.Key(Keys.Enter);
            Assert.Equal(expected, game.Current.GetType());
        }
        Pick(0, typeof(MapScene));
        Pick(1, typeof(MapScene));
        Pick(2, typeof(WorkshopScene));
        Pick(3, typeof(RehireLabScene));
        Pick(4, typeof(GlossaryScene));
    }

    [Test]
    public static void 図鑑の全項目を描ける()
    {
        using var game = TestGame.Create();
        var g = new GlossaryScene(game, () => new TitleScene(game));
        game.Go(g, fade: false);
        using var c = new PixelCanvas();
        var n = StageCatalog.All.Sum(s => s.Terms.Count);
        for (var i = 0; i < n; i++)
        {
            g.Select(i);
            g.Draw(c);
        }
        g.Key(Keys.Escape);
        Assert.True(game.Current is TitleScene);
    }

    [Test]
    public static void 工房の全タブを描ける()
    {
        using var game = TestGame.Create();
        var w = new WorkshopScene(game, () => new TitleScene(game), offline: true);
        game.Go(w, fade: false);
        using var c = new PixelCanvas();
        for (var tab = 0; tab < WorkshopScene.Tabs.Length; tab++)
        {
            w.Tab = tab;
            for (var i = 0; i < 60; i++)
            {
                w.Select(i);
                w.Draw(c);
            }
        }
        w.Key(Keys.Right);
        w.Key(Keys.Down);
        w.Key(Keys.PageDown);
        w.Key(Keys.Escape);
        Assert.True(game.Current is TitleScene);
    }

    [Test]
    public static void 工房の委任タブで上限と直した式を切り替える()
    {
        using var game = TestGame.Create();
        var w = new WorkshopScene(game, () => new TitleScene(game), offline: true) { Tab = 1 };
        w.Select(QueryLab.Presets.ToList().FindIndex(p => p.Id == "not"));
        var a = w.CurrentQuery();
        Assert.False(a.Report.Delegable);
        Assert.True(a.Wrong);
        w.Key(Keys.D2);
        Assert.Equal(2000, w.RowLimit);
        Assert.True(w.CurrentQuery().RowLimit == 2000);
        w.Key(Keys.F);
        Assert.True(w.ShowFixed);
        var b = w.CurrentQuery();
        Assert.True(b.Report.Delegable);
        Assert.False(b.Wrong);
    }

    [Test]
    public static void 工房はオフラインならファイルを書かない()
    {
        using var game = TestGame.Create();
        var w = new WorkshopScene(game, () => new TitleScene(game), offline: true) { Tab = 4 };
        Assert.Equal(0, w.WriteKit().Count);
        Assert.False(Directory.Exists(game.KitDir));
    }
}

public static class ShotTests
{
    [Test]
    public static void 自動撮影で全画面を保存する()
    {
        var dir = Path.Combine(Path.GetTempPath(), "ppq_shots_" + Guid.NewGuid().ToString("N")[..8]);
        var n = Shots.Run(dir, Shared.Data, 1);
        var beats = StageCatalog.All.Sum(s => s.Beats.Count);
        var lab = RehireLabScene.Tabs.Length + 1 + (RehireLabScene.EstimateViews.Length - 1) + 2;
        Assert.Equal(3 + beats + 4 + WorkshopScene.Tabs.Length + lab, n);
        Assert.Equal(124, n);
        Assert.Equal(n, Directory.GetFiles(dir, "*.png").Length);
        Assert.False(Directory.Exists(Path.Combine(dir, "kit")), "撮影中にキットを書いてはいけない");
        Directory.Delete(dir, true);
    }
}
