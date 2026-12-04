using UnityEngine;

namespace TankTown
{
    // BGM と効果音（SE）の大きさ。タイトルの「せってい」で0〜10段階に変え、PlayerPrefs に保存する。
    // 10段階が、これまで調整してきた音量そのもの（倍率1）。
    internal sealed class TankTownVolume
    {
        internal const int Steps = 10;
        internal const string DefaultKey = "TankTown.Volume";
        // 1段階ごとに約2.5dB下げる。耳には、段階がほぼ同じ間隔で小さくなって聞こえる。0は無音。
        private const float DecibelsPerStep = 2.5f;
        // 保存先。null のときは保存も読み込みもしない（テストとスモーク）。
        private readonly string key;
        internal int Music { get; private set; } = Steps;
        internal int Sound { get; private set; } = Steps;
        internal float MusicGain => Gain(Music);
        internal float SoundGain => Gain(Sound);

        internal TankTownVolume(string storageKey)
        {
            key = storageKey;
            if (key == null) return;
            Music = Clamp(PlayerPrefs.GetInt(key + ".Music", Steps));
            Sound = Clamp(PlayerPrefs.GetInt(key + ".Sound", Steps));
        }

        internal static int Clamp(int level) => Mathf.Clamp(level, 0, Steps);

        internal static float Gain(int level)
        {
            level = Clamp(level);
            return level == 0 ? 0 : Mathf.Pow(10, -(Steps - level) * DecibelsPerStep / 20);
        }

        // 値が変わったときだけ true を返す（端でハンドルを回し続けても、音を鳴らし直さない）。
        internal bool SetMusic(int level)
        {
            level = Clamp(level);
            if (level == Music) return false;
            Music = level; Store(); return true;
        }

        internal bool SetSound(int level)
        {
            level = Clamp(level);
            if (level == Sound) return false;
            Sound = level; Store(); return true;
        }

        private void Store()
        {
            if (key == null) return;
            PlayerPrefs.SetInt(key + ".Music", Music);
            PlayerPrefs.SetInt(key + ".Sound", Sound);
        }

        // 設定を閉じたときに、ディスク（レジストリ）へ書き出す。
        internal void Save() { if (key != null) PlayerPrefs.Save(); }
    }
}
