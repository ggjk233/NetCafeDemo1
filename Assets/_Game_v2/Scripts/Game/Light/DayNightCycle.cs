using System;
using UnityEngine;
using UnityEngine.Rendering;

public class DayNightCycle : MonoBehaviour
{
    [Header("光照物体")]
    [Tooltip("太阳平行光")]
    public Light sunLight;
    [Tooltip("月亮平行光（方向与太阳相反）")]
    public Light moonLight;

    [Header("循环设定")]
    public bool start;
    [Tooltip("完整昼夜一天持续的秒数")]
    public float dayDurationInSeconds = 60f;
    [Range(0f, 1f)]
    [Tooltip("当前时间进度：0为正午，0.25为黄昏，0.5为深夜，0.75为凌晨")]
    public float timeOfDay = 0.0f;

    [Header("光照设置")]
    public float maxSunIntensity = 1.0f;
    public float maxMoonIntensity = 0.3f; // 卡通夜晚月光不宜过亮
    public float maxShadowStrength = 1.0f; // 【新增】控制影子的最大浓度
    [Tooltip("在交接点前后淡出/淡入的时间窗口宽度（0.05 代表交接点前后各占约 5% 的时间渐变）")]
    [Range(0.01f, 0.1f)]
    public float fadeWindow = 0.05f;
    public float lightYAngle = 0f; // 太阳与月亮的仰角，决定了光照方向

    [Header("环境光颜色 - 白天渐变")]
    public Color daySkyColor = new Color(0.7f, 0.85f, 1f);       // 亮浅蓝
    public Color dayEquatorColor = new Color(0.8f, 0.8f, 0.8f);  // 暖灰
    public Color dayGroundColor = new Color(0.5f, 0.5f, 0.5f);   // 亮地底反光（杜绝死黑）

    [Header("环境光颜色 - 夜晚渐变")]
    public Color nightSkyColor = new Color(0.08f, 0.12f, 0.25f); // 幽深蓝紫
    public Color nightEquatorColor = new Color(0.05f, 0.08f, 0.15f);
    public Color nightGroundColor = new Color(0.03f, 0.05f, 0.1f); // 夜间依旧给微弱底色，保底可见

    [Header("太阳轨迹设置 (天穹弧线)")]
    [Tooltip("正午时太阳的最高仰角，决定中午影子的最短长度（90度影子垂直脚下，通常设为 50~70度）")]
    public float maxAltitude = 60f;
    [Tooltip("太阳的方位角偏移，决定日出日落的整体方向是在X轴还是Z轴方向，用来对齐你场景里的建筑物")]
    public float azimuthOffset = 0f;

    [Header("环境反射强度 (控制夜晚是纯黑还是浅黑)")]
    [Tooltip("白天的反射强度（正常情况为1）")]
    public float dayReflectionIntensity = 1.0f;
    [Tooltip("夜晚的反射强度（设为0即为字面意义的纯黑，大于0则为浅黑微光）")]
    public float nightReflectionIntensity = 0.4f;

    public static Action OnDay;
    public static Action OnNight;

    void Start()
    {
        // 确保环境光模式为 Gradient（在 API 中对应 Trilight）
        RenderSettings.ambientMode = AmbientMode.Trilight;
    }

    private void Awake()
    {
        start = false;

        LevelManager.OnLevelFailed += TimeStop;
        LevelManager.OnOperatingStarted += TimeStart;
    }

    public void TimeStart()
    {
        start = true;
    }
    public void TimeStop()
    {
        start = false;
    }

    void Update()
    {
        if (!start) return;

        float previousTimeOfDay = timeOfDay;
        // 1. 时间流逝计算
        timeOfDay += Time.deltaTime / dayDurationInSeconds;
        if (timeOfDay >= 1f) timeOfDay -= 1f;

        // 2. 【3D天穹轨道算法】
        // 太阳高度角 (Pitch, X轴)：使用 Cos 曲线。
        // 0时刻(正午) Cos值为1，高度角达到最高的 maxAltitude；
        // 0.25(黄昏) 和 0.75(黎明) 时 Cos值为0，高度角刚好归零降到地平线。
        float sunPitch = Mathf.Cos(timeOfDay * Mathf.PI * 2f) * maxAltitude;

        // 太阳方位角 (Yaw, Y轴)：随时间推移旋转360度（决定影子的左右偏移）。
        // 0时刻(正午) Yaw=0；0.25(黄昏) Yaw=90；0.75(黎明) Yaw=-90(或270)
        float sunYaw = timeOfDay * 360f + azimuthOffset;

        if (sunLight != null)
        {
            // 同时应用 X轴(高度) 和 Y轴(方向) 的变化，Z轴保持0防止光照自旋
            sunLight.transform.rotation = Quaternion.Euler(sunPitch, sunYaw, 0f);
        }
        if (moonLight != null)
        {
            // 月亮在太阳的绝对反面（高度角相反，方位角差180度）
            moonLight.transform.rotation = Quaternion.Euler(-sunPitch, sunYaw + 180f, 0f);
        }

        // 3. 计算太阳光强系数（只在 0.75 ~ 1.0 和 0.0 ~ 0.25 出现）
        float sunWeight = 0f;
        if (timeOfDay < 0.25f)
        {
            // 上午到黄昏：在 (0.25 - fadeWindow) 到 0.25 之间淡出至 0
            sunWeight = Mathf.InverseLerp(0.25f, 0.25f - fadeWindow, timeOfDay);
        }
        else if (timeOfDay > 0.75f)
        {
            // 凌晨到正午：在 0.75 到 (0.75 + fadeWindow) 之间淡入至 1
            sunWeight = Mathf.InverseLerp(0.75f, 0.75f + fadeWindow, timeOfDay);
        }

        // 4. 计算月光强系数（只在 0.25 ~ 0.75 之间出现）
        float moonWeight = 0f;
        if (timeOfDay >= 0.25f && timeOfDay <= 0.75f)
        {
            if (timeOfDay < 0.5f)
            {
                // 入夜淡入：在 0.25 到 (0.25 + fadeWindow) 之间淡入至 1
                moonWeight = Mathf.InverseLerp(0.25f, 0.25f + fadeWindow, timeOfDay);
            }
            else
            {
                // 拂晓淡出：在 (0.75 - fadeWindow) 到 0.75 之间淡出至 0
                moonWeight = Mathf.InverseLerp(0.75f, 0.75f - fadeWindow, timeOfDay);
            }
        }

        // 使用 SmoothStep 将线性的权重转换为 S 型平滑曲线
        // 这样光线在开始出现和即将消失的两端，变化速度都会变慢，极其柔和
        sunWeight = Mathf.SmoothStep(0f, 1f, sunWeight);
        moonWeight = Mathf.SmoothStep(0f, 1f, moonWeight);

        // 5. 应用光照与阴影状态
        ApplyLight(sunLight, sunWeight, maxSunIntensity);
        ApplyLight(moonLight, moonWeight, maxMoonIntensity);

        // 6. 环境光与反射的独立权重计算
        // 涵盖了从 日光开始消失 到 月光完全出现 的双倍窗口期
        float ambientWeight = 0f;
        if (timeOfDay < 0.5f) // 上午到深夜
        {
            // 从 0.25-fadeWindow(白天1) 平滑过渡到 0.25+fadeWindow(夜晚0)
            ambientWeight = Mathf.InverseLerp(0.25f + fadeWindow, 0.25f - fadeWindow, timeOfDay);
        }
        else // 深夜到上午
        {
            // 从 0.75-fadeWindow(夜晚0) 平滑过渡到 0.75+fadeWindow(白天1)
            ambientWeight = Mathf.InverseLerp(0.75f - fadeWindow, 0.75f + fadeWindow, timeOfDay);
        }

        if (previousTimeOfDay < 0.25f && timeOfDay >= 0.25f)
        {
            OnNight?.Invoke();
        }

        if (previousTimeOfDay < 0.75f && timeOfDay >= 0.75f)
        {
            OnDay?.Invoke();
        }

        // 同样应用S型曲线平滑处理
        ambientWeight = Mathf.SmoothStep(0f, 1f, ambientWeight);

        // 7. 环境光色彩与反射强度平滑过渡
        RenderSettings.ambientSkyColor = Color.Lerp(nightSkyColor, daySkyColor, ambientWeight);
        RenderSettings.ambientEquatorColor = Color.Lerp(nightEquatorColor, dayEquatorColor, ambientWeight);
        RenderSettings.ambientGroundColor = Color.Lerp(nightGroundColor, dayGroundColor, ambientWeight);
        RenderSettings.reflectionIntensity = Mathf.Lerp(nightReflectionIntensity, dayReflectionIntensity, ambientWeight);
    }

    private void ApplyLight(Light lightSource, float weight, float maxIntensity)
    {
        if (lightSource == null) return;

        if (weight <= 0f)
        {
            // 完全不可见时停用阴影和强度
            lightSource.intensity = 0f;
            lightSource.shadows = LightShadows.None;
            lightSource.shadowStrength = 0f; // 清零影子浓度
        }
        else
        {
            lightSource.intensity = weight * maxIntensity;
            lightSource.shadows = LightShadows.Soft;

            // 【解决影子瞬移与抽搐的核心机制】
            // 让影子的浓度跟着时间系数一起淡入淡出，而不是固定为 1
            lightSource.shadowStrength = weight * maxShadowStrength;
        }
    }

    private void OnDestroy()
    {
        LevelManager.OnLevelFailed -= TimeStop;
        LevelManager.OnOperatingStarted -= TimeStart;
    }
}