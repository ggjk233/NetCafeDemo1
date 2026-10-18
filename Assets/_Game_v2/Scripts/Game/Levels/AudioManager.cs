using DG.Tweening;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("Audio Sources")]
    public AudioSource bgmSource; // 拖入第一个AudioSource
    public AudioSource sfxSource; // 拖入第二个AudioSource

    [Header("BGM 列表")]
    public AudioClip[] bgmList; // 在 Inspector 面板里把你的 3 首歌拖进来
    public float bgmFadeDuration = 1f;

    private int lastBgmIndex = -1;
    private float bgmNormalVolume;
    private Tween bgmFadeTween;

    private void Awake()
    {
        // 设置单例，保证跨场景不销毁
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }

        if (bgmSource != null)
        {
            bgmNormalVolume = bgmSource.volume;
        }
    }

    // 播放背景音乐
    public void PlayBGM(AudioClip bgmClip)
    {
        if (bgmSource == null || bgmClip == null) return;

        // 同一首歌正在播放时不重复切换；若切换动画正在进行，则恢复当前歌曲音量。
        if (bgmSource.clip == bgmClip)
        {
            if (bgmFadeTween == null) return;

            bgmFadeTween.Kill();
            bgmFadeTween = null;

            if (bgmFadeDuration <= 0f)
            {
                bgmSource.volume = bgmNormalVolume;
            }
            else
            {
                bgmFadeTween = DOTween.To(
                        () => bgmSource.volume,
                        volume => bgmSource.volume = volume,
                        bgmNormalVolume,
                        bgmFadeDuration)
                    .SetEase(Ease.Linear)
                    .OnComplete(() => bgmFadeTween = null);
            }

            return;
        }

        bgmFadeTween?.Kill();
        bgmFadeTween = null;

        // 没有正在播放的旧曲，或过渡时间为 0 时，直接以正常音量播放新曲。
        if (!bgmSource.isPlaying || bgmFadeDuration <= 0f)
        {
            bgmSource.clip = bgmClip;
            bgmSource.volume = bgmNormalVolume;
            bgmSource.Play();
            return;
        }

        // 先将旧曲淡出，完成后再切换并播放新曲。
        AudioClip nextClip = bgmClip;
        bgmFadeTween = DOTween.To(
                () => bgmSource.volume,
                volume => bgmSource.volume = volume,
                0f,
                bgmFadeDuration)
            .SetEase(Ease.Linear)
            .OnComplete(() =>
            {
                bgmSource.clip = nextClip;
                bgmSource.volume = bgmNormalVolume;
                bgmSource.Play();
                bgmFadeTween = null;
            });
    }

    // 播放UI音效或全局音效 (核心方法：PlayOneShot)
    public void PlaySFX(AudioClip sfxClip)
    {
        // PlayOneShot 的好处是：同一个AudioSource可以重叠播放多个不同的音效，不会互相打断
        sfxSource.PlayOneShot(sfxClip);
    }

    // ================= 新增：随机播放不重复的 BGM =================
    public void PlayRandomBGM()
    {
        if (bgmList == null || bgmList.Length == 0) return;

        int nextIndex = 0;

        if (lastBgmIndex == -1)
        {
            // 第一次进游戏，完全随机抽一首
            nextIndex = Random.Range(0, bgmList.Length);
        }
        else
        {
            // 核心魔法：随机一个偏移量 (1 到 数组长度-1)，保证无论如何加上去都不会是原来的索引
            int offset = Random.Range(1, bgmList.Length);
            nextIndex = (lastBgmIndex + offset) % bgmList.Length;
        }

        // 记录这次放的是哪首
        lastBgmIndex = nextIndex;

        // 播放！
        PlayBGM(bgmList[nextIndex]);
    }
}