using PpQuest.Core.Content;
using PpQuest.Core.Game;
using PpQuest.Core.Sim;

namespace PpQuest.App.Engine;

/// <summary>画面 1 枚分 (タイトル・マップ・ステージ・クイズ・ラボ…)。</summary>
public abstract class Scene
{
    protected Scene(Game game) => Game = game;

    protected Game Game { get; }

    /// <summary>この画面に来てからの経過秒。</summary>
    public double Time { get; set; }

    public virtual void Update(double dt) => Time += dt;

    public abstract void Draw(PixelCanvas c);

    public virtual void Key(Keys key)
    {
    }

    /// <summary>クリック位置はキャンバス座標 (384×216)。</summary>
    public virtual void Click(int x, int y, MouseButtons button)
    {
    }

    public virtual void Leave()
    {
    }
}

/// <summary>ゲーム全体で共有するもの。</summary>
public sealed class Game : IDisposable
{
    public GameProgress Progress { get; }
    public string ProgressPath { get; }
    public Sfx Sfx { get; }

    /// <summary>題材のサンプルデータ (SharePoint リストの模型)。</summary>
    public SampleData Data { get; }

    /// <summary>台詞の差し込み値 (シミュレーターで計算)。</summary>
    public SimFacts Facts { get; }

    /// <summary>構築キットを書き出す先。</summary>
    public string KitDir { get; }

    public Scene Current { get; private set; }
    private Scene? _next;

    public double Fade { get; private set; }
    private int _fadeDir;

    /// <summary>自動撮影・テスト中は音を鳴らさず、保存もしない。</summary>
    public bool Headless { get; init; }

    public event Action? ExitRequested;

    public Game(GameProgress progress, string progressPath, SampleData data, string kitDir, bool headless = false)
    {
        Progress = progress;
        ProgressPath = progressPath;
        Data = data;
        Facts = new SimFacts(data);
        KitDir = kitDir;
        Headless = headless;
        Sfx = new Sfx { Muted = progress.Muted || headless };
        Current = new Scenes.TitleScene(this);
    }

    public void Go(Scene next, bool fade = true)
    {
        if (!fade || Headless)
        {
            Current.Leave();
            Current = next;
            return;
        }
        _next = next;
        _fadeDir = 1;
    }

    public void Update(double dt)
    {
        if (_fadeDir != 0)
        {
            Fade += _fadeDir * dt * 4;
            if (_fadeDir > 0 && Fade >= 1)
            {
                Fade = 1;
                Current.Leave();
                Current = _next!;
                _next = null;
                _fadeDir = -1;
            }
            else if (_fadeDir < 0 && Fade <= 0)
            {
                Fade = 0;
                _fadeDir = 0;
            }
        }
        Current.Update(dt);
    }

    public bool Fading => _fadeDir != 0;

    public void Draw(PixelCanvas c)
    {
        Current.Draw(c);
        if (Fade > 0) c.Dither(0, 0, PixelCanvas.W, PixelCanvas.H, 0, (int)Math.Ceiling(Fade * 4));
    }

    public void ToggleMute()
    {
        Progress.Muted = !Progress.Muted;
        Sfx.Muted = Progress.Muted || Headless;
        Save();
    }

    public void Save()
    {
        if (!Headless) Progress.Save(ProgressPath);
    }

    public void Exit() => ExitRequested?.Invoke();

    public void Dispose() => Sfx.Dispose();
}
