using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("Audio Sources")]
    public AudioSource bgmSource; // 拖入第一个AudioSource
    public AudioSource sfxSource; // 拖入第二个AudioSource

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
    }

    // 播放背景音乐
    public void PlayBGM(AudioClip bgmClip)
    {
        if (bgmSource.clip == bgmClip) return; // 如果已经在放这首歌了，就跳过

        bgmSource.clip = bgmClip;
        bgmSource.Play();
    }

    // 播放UI音效或全局音效 (核心方法：PlayOneShot)
    public void PlaySFX(AudioClip sfxClip)
    {
        // PlayOneShot 的好处是：同一个AudioSource可以重叠播放多个不同的音效，不会互相打断
        sfxSource.PlayOneShot(sfxClip);
    }
}