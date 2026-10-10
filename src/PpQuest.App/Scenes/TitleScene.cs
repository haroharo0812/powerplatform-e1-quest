using PpQuest.App.Engine;
using static PpQuest.Core.Pixel.Palette;

namespace PpQuest.App.Scenes;

/// <summary>タイトル画面。</summary>
public sealed class TitleScene : Scene
{
    private static readonly string[] Items = ["ぼうけんを はじめる", "再雇用支援編 (11〜16)", "工房 (シミュレーター)", "再雇用支援の工房", "用語ずかん", "おわる"];
    private int _cursor;

    private static readonly string[] Rain =
    [
        "Filter", "LookUp", "Patch", "ForAll", "User()", "StartsWith", "Switch", "IfError", "App.Formulas", "ThisItem",
        "SharePoint", "Approvals", "Outlook", "IsMatch", "Forms", "Planner", "OData", "trigger", "Apply to each", "Run()",
        "Delegation", "2,000", "E1", "Visible",
    ];

    public TitleScene(Game game) : base(game)
    {
    }

    public override void Draw(PixelCanvas c)
    {
        c.Clear(Black);
        for (var col = 0; col < 12; col++)
        {
            var y = (int)((Time * (10 + col % 4 * 4) + col * 37) % 260) - 40;
            for (var i = 0; i < 5; i++)
            {
                var s = Rain[(col * 3 + i) % Rain.Length];
                c.Text(s.Length > 12 ? s[..12] : s, 4 + col * 32, y - i * 11, i == 0 ? Forest : Navy, FontSize.Small);
            }
        }
        c.Dither(0, 10, PixelCanvas.W, 56, Black, 3);
        c.Fill(0, 186, PixelCanvas.W, 30, Navy);
        c.Dither(0, 186, PixelCanvas.W, 4, Sky, 2);

        var tw = PixelCanvas.Measure("工房クエスト") * 3;
        var bob = (int)(Math.Sin(Time * 2) * 2);
        c.BigText("工房クエスト", (PixelCanvas.W - tw) / 2, 10 + bob, Yellow, 3, Plum);
        c.TextCenter("Power Platform E1 編 ～ リスト・アプリ・フロー ～", 192, 54, White, FontSize.Normal, true);

        c.Sprite("robot", 24, 120, 4, false, "6c51");
        c.Sprite("app", 304, 128, 4);

        c.Window(110, 74, 164, 100, Navy, White);
        for (var i = 0; i < Items.Length; i++)
        {
            var y = 82 + i * 15;
            c.Text(Items[i], 132, y, i == _cursor ? Yellow : White);
            if (i == _cursor) Ui.Pointer(c, 120, y + 2, Time);
        }

        var src = $"題材: 社内依頼ポータル (依頼 {Game.Data.Requests.Count:N0} 件) と 再雇用支援 (申請 {Game.Facts.Rehire.Applications.Count} 件)";
        c.TextCenter(src, 192, 192, White, FontSize.Small, true);
        c.TextCenter($"F1 操作説明   M 音 {(Game.Progress.Muted ? "OFF" : "ON")}   総得点 {Game.Progress.TotalScore:N0}", 192, 204, Silver, FontSize.Small, true);
    }

    public override void Key(Keys key)
    {
        switch (key)
        {
            case Keys.Up:
                _cursor = (_cursor + Items.Length - 1) % Items.Length;
                Game.Sfx.Play(Sound.Select);
                break;
            case Keys.Down:
                _cursor = (_cursor + 1) % Items.Length;
                Game.Sfx.Play(Sound.Select);
                break;
            case Keys.Enter:
            case Keys.Space:
            case Keys.Z:
                Choose();
                break;
            case Keys.L:
                Game.Go(new WorkshopScene(Game, () => new TitleScene(Game)));
                break;
            case Keys.R:
                Game.Go(new RehireLabScene(Game, () => new TitleScene(Game)));
                break;
            case Keys.Escape:
                Game.Exit();
                break;
        }
    }

    public override void Click(int x, int y, MouseButtons button)
    {
        for (var i = 0; i < Items.Length; i++)
        {
            var iy = 82 + i * 15;
            if (x >= 116 && x <= 270 && y >= iy - 2 && y < iy + 13)
            {
                _cursor = i;
                Choose();
                return;
            }
        }
    }

    private void Choose()
    {
        Game.Sfx.Play(Sound.Confirm);
        switch (_cursor)
        {
            case 0:
                Game.Go(new MapScene(Game));
                break;
            case 1:
                Game.Go(new MapScene(Game, Core.Content.StageCatalog.RehireFirst));
                break;
            case 2:
                Game.Go(new WorkshopScene(Game, () => new TitleScene(Game)));
                break;
            case 3:
                Game.Go(new RehireLabScene(Game, () => new TitleScene(Game)));
                break;
            case 4:
                Game.Go(new GlossaryScene(Game, () => new TitleScene(Game)));
                break;
            default:
                Game.Exit();
                break;
        }
    }
}
