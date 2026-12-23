using UnityEngine;

/// <summary>
/// Savaş müziği ve mermi ses efektlerini yöneten merkezi ses yöneticisi (Audio Manager).
/// Savaş müziği döngüsel çalar, ses seviyesi ayarlanabilir ve PlayerPrefs ile kaydedilir.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Ses Kaynakları")]
    private AudioSource _musicSource;
    private AudioSource _sfxSource;
    private AudioSource _gunfireSource;
    private AudioSource _missileSource;
    private AudioSource _missileImpactSource;

    [Header("Ses Klipleri")]
    public AudioClip battleThemeClip;
    public AudioClip gunfireClip;
    private AudioClip[] _aircraftCustomGunClips;
    private AudioClip _missileFxClip;
    private Coroutine _missileLaunchCutCoroutine;
    private const float MISSILE_IMPACT_OFFSET_SEC = 1.72f;

    [Header("Ayarlar")]
    public float musicVolume = 0.70f;
    public float sfxVolume = 0.85f;
    public bool isMuted = false;

    private const string PREF_MUSIC_VOL = "AirBattle_MusicVol";
    private const string PREF_SFX_VOL = "AirBattle_SFXVol";
    private const string PREF_MUTED = "AirBattle_IsMuted";

    // Prosedürel sentezlenen ek SFX klipleri (Resources klibi yoksa veya özel efektler için)
    private AudioClip _shieldHitClip;
    private AudioClip _lootPickupClip;
    private AudioClip _keyPickupClip;
    private AudioClip _warningAlarmClip;
    private AudioClip _missileLaunchClip;
    private AudioClip _synthExplosionClip;
    private AudioClip _synthFanfareClip;
    private AudioClip _grazeClip;
    private AudioClip _comboTierClip;
    private AudioClip _thunderClip;
    private AudioClip _buttonClickClip;
    private AudioClip[] _enemyGunClips;
    private AudioClip[,] _aircraftGunClips;
    private int[] _aircraftGunCursor;
    private int _enemyGunCursor;
    private const int GUN_VARIATIONS = 3;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        LoadSavedSettings();
        InitializeAudioSources();
        LoadClipsIfNull();
    }

    private void Start()
    {
        PlayBattleTheme();
    }

    public static AudioManager EnsureInstance()
    {
        if (Instance != null) return Instance;

        GameObject go = GameObject.Find("AudioManager");
        if (go == null)
        {
            go = new GameObject("AudioManager");
        }

        Instance = go.GetComponent<AudioManager>();
        if (Instance == null)
        {
            Instance = go.AddComponent<AudioManager>();
        }
        return Instance;
    }

    private void LoadSavedSettings()
    {
        musicVolume = PlayerPrefs.GetFloat(PREF_MUSIC_VOL, 0.70f);
        sfxVolume = PlayerPrefs.GetFloat(PREF_SFX_VOL, 0.85f);
        isMuted = PlayerPrefs.GetInt(PREF_MUTED, 0) == 1;
    }

    private void InitializeAudioSources()
    {
        if (_musicSource == null)
        {
            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.loop = true;
            _musicSource.playOnAwake = false;
            _musicSource.volume = isMuted ? 0f : musicVolume;
            _musicSource.spatialBlend = 0f; // 2D Ses
        }

        if (_sfxSource == null)
        {
            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.loop = false;
            _sfxSource.playOnAwake = false;
            // PlayOneShot zaten sfxVolume ile ölçeklediği için kaynak hacmi 1.0 tutulur (çift kısılma sfxVolume^2 engellenir)
            _sfxSource.volume = isMuted ? 0f : 1f;
            _sfxSource.spatialBlend = 0f; // 2D Ses
        }

        if (_gunfireSource == null)
        {
            _gunfireSource = gameObject.AddComponent<AudioSource>();
            _gunfireSource.loop = false;
            _gunfireSource.playOnAwake = false;
            _gunfireSource.volume = isMuted ? 0f : 1f;
            _gunfireSource.spatialBlend = 0f; // 2D Ses
        }

        if (_missileSource == null)
        {
            _missileSource = gameObject.AddComponent<AudioSource>();
            _missileSource.loop = false;
            _missileSource.playOnAwake = false;
            _missileSource.volume = isMuted ? 0f : sfxVolume;
            _missileSource.spatialBlend = 0f;
        }

        if (_missileImpactSource == null)
        {
            _missileImpactSource = gameObject.AddComponent<AudioSource>();
            _missileImpactSource.loop = false;
            _missileImpactSource.playOnAwake = false;
            _missileImpactSource.volume = isMuted ? 0f : sfxVolume;
            _missileImpactSource.spatialBlend = 0f;
        }
    }

    private void LoadClipsIfNull()
    {
        if (battleThemeClip == null)
        {
            battleThemeClip = Resources.Load<AudioClip>("battle_theme");
        }

        if (gunfireClip == null)
        {
            gunfireClip = Resources.Load<AudioClip>("gunfire");
        }

        if (_aircraftCustomGunClips == null || _aircraftCustomGunClips.Length < 6)
        {
            AudioClip t1 = Resources.Load<AudioClip>("gun_tier_1");
            AudioClip t2 = Resources.Load<AudioClip>("gun_tier_2");
            AudioClip t3 = Resources.Load<AudioClip>("gun_tier_3");

            _aircraftCustomGunClips = new AudioClip[6];
            _aircraftCustomGunClips[(int)HangarManager.AircraftType.F16Viper] = t1;
            _aircraftCustomGunClips[(int)HangarManager.AircraftType.A10TankBuster] = Resources.Load<AudioClip>("gun_a10") ?? t1;
            _aircraftCustomGunClips[(int)HangarManager.AircraftType.F22Raptor] = t2;
            _aircraftCustomGunClips[(int)HangarManager.AircraftType.Su57Felon] = Resources.Load<AudioClip>("gun_su57") ?? t2;
            _aircraftCustomGunClips[(int)HangarManager.AircraftType.F35Lightning] = t3;
            _aircraftCustomGunClips[(int)HangarManager.AircraftType.KaanApex] = Resources.Load<AudioClip>("gun_kaan") ?? t3;
        }

        if (_missileFxClip == null)
        {
            _missileFxClip = Resources.Load<AudioClip>("missile_fx");
        }
    }

    /// <summary>
    /// Savaş arka plan müziğini kesintisiz döngü olarak başlatır.
    /// </summary>
    public void PlayBattleTheme()
    {
        LoadClipsIfNull();

        if (battleThemeClip != null && _musicSource != null)
        {
            if (_musicSource.clip != battleThemeClip || !_musicSource.isPlaying)
            {
                _musicSource.clip = battleThemeClip;
                _musicSource.volume = isMuted ? 0f : musicVolume;
                _musicSource.Play();
            }
        }
    }

    /// <summary>
    /// Düşman uçakları veya genel atışlar için makineli top sesi oynatır.
    /// </summary>
    public void PlayGunfire(bool isHeavy = false)
    {
        if (isMuted) return;
        InitializeAudioSources();
        EnsureAircraftGunClips();
        if (_gunfireSource == null) return;

        AudioClip clip = null;
        if (_enemyGunClips != null && _enemyGunClips.Length > 0)
        {
            _enemyGunCursor = (_enemyGunCursor + 1) % _enemyGunClips.Length;
            clip = _enemyGunClips[_enemyGunCursor];
        }
        if (clip == null) clip = gunfireClip;
        if (clip == null) return;

        _gunfireSource.pitch = Random.Range(0.94f, 1.06f);
        float vol = Mathf.Clamp01(sfxVolume * (isHeavy ? 0.56f : 0.42f));
        _gunfireSource.PlayOneShot(clip, vol);
    }

    /// <summary>
    /// Her uçağa özel mermi atış sesini oynatır:
    /// - F-16 Viper        -> gun_tier_1.mp3 (1. ses)
    /// - A-10 Tank Buster  -> gun_a10.wav    (1. sesten üretilmiş ağır 30mm tonu)
    /// - F-22 Raptor       -> gun_tier_2.mp3 (2. ses)
    /// - Su-57 Felon       -> gun_su57.wav   (2. sesten üretilmiş derin/tok ton)
    /// - F-35 Lightning II -> gun_tier_3.mp3 (3. ses)
    /// - KAAN TF-X         -> gun_kaan.wav   (3. sesten üretilmiş heybetli/güçlü ton)
    /// Klipler bulunamazsa prosedürel çok katmanlı balistik sesler yedek olarak çalar.
    /// </summary>
    public void PlayGunfireForAircraft(HangarManager.AircraftType type, bool isSalvo = false)
    {
        if (isMuted) return;
        InitializeAudioSources();
        LoadClipsIfNull();
        if (_gunfireSource == null) return;

        int idx = Mathf.Clamp((int)type, 0, 5);
        AudioClip clip = (_aircraftCustomGunClips != null && idx < _aircraftCustomGunClips.Length)
            ? _aircraftCustomGunClips[idx]
            : null;
        if (clip == null)
        {
            EnsureAircraftGunClips();
            if (_aircraftGunClips != null && _aircraftGunCursor != null)
            {
                int varIdx = _aircraftGunCursor[idx];
                _aircraftGunCursor[idx] = (varIdx + 1) % GUN_VARIATIONS;
                clip = _aircraftGunClips[idx, varIdx];
            }
            if (clip == null) clip = gunfireClip;
        }
        if (clip == null) return;

        _gunfireSource.pitch = Random.Range(0.97f, 1.03f);
        float gain = (type == HangarManager.AircraftType.A10TankBuster || type == HangarManager.AircraftType.KaanApex)
            ? 0.94f
            : (isSalvo ? 0.88f : 0.84f);
        float vol = Mathf.Clamp01(sfxVolume * gain);
        _gunfireSource.PlayOneShot(clip, vol);
    }

    private struct RealisticGunSpec
    {
        public float duration;
        public int burstCount;
        public float burstInterval;
        public float punchStartHz;
        public float punchEndHz;
        public float punchDecay;
        public float punchGain;
        public float blastDecay;
        public float blastGain;
        public float blastCutoffHz;
        public float crackDecay;
        public float crackGain;
        public float mechFreqHz;
        public float mechGain;
        public float ringFreqHz;
        public float ringGain;
        public float tailGain;
        public float tailCutoffHz;
        public float drive;
    }

    private void EnsureAircraftGunClips()
    {
        if (_aircraftGunClips != null && _aircraftGunClips.GetLength(0) == 6 && _aircraftGunClips[0, 0] != null)
            return;

        const int sr = 44100;
        _aircraftGunClips = new AudioClip[6, GUN_VARIATIONS];
        _aircraftGunCursor = new int[6];
        _enemyGunClips = new AudioClip[GUN_VARIATIONS];

        // 0: F-16 VIPER — 20mm M61A1 Vulcan (Keskin mekanik kama, kuru güçlü barut patlaması ve net süpersonik crack)
        var f16Spec = new RealisticGunSpec
        {
            duration = 0.165f, burstCount = 1, burstInterval = 0f,
            punchStartHz = 165f, punchEndHz = 56f, punchDecay = 42f, punchGain = 0.85f,
            blastDecay = 32f, blastGain = 1.05f, blastCutoffHz = 2900f,
            crackDecay = 95f, crackGain = 0.72f,
            mechFreqHz = 3400f, mechGain = 0.42f,
            ringFreqHz = 620f, ringGain = 0.14f,
            tailGain = 0.34f, tailCutoffHz = 1350f, drive = 1.85f
        };

        // 1: A-10 TANK BUSTER — 30mm GAU-8 Avenger (3 hızlı üst üste binen 30mm namlu patlaması = gerçekçi "BRRRRT" gürlemesi)
        var a10Spec = new RealisticGunSpec
        {
            duration = 0.235f, burstCount = 3, burstInterval = 0.0175f,
            punchStartHz = 112f, punchEndHz = 38f, punchDecay = 26f, punchGain = 1.15f,
            blastDecay = 22f, blastGain = 1.18f, blastCutoffHz = 1650f,
            crackDecay = 70f, crackGain = 0.48f,
            mechFreqHz = 1950f, mechGain = 0.34f,
            ringFreqHz = 290f, ringGain = 0.22f,
            tailGain = 0.44f, tailCutoffHz = 880f, drive = 2.15f
        };

        // 2: F-22 RAPTOR — Çift 20mm M61A2 Süpersonik (11ms fazlı ikiz yüksek basınçlı süpersonik kamçı patlaması)
        var f22Spec = new RealisticGunSpec
        {
            duration = 0.175f, burstCount = 2, burstInterval = 0.0115f,
            punchStartHz = 190f, punchEndHz = 62f, punchDecay = 46f, punchGain = 0.82f,
            blastDecay = 36f, blastGain = 0.98f, blastCutoffHz = 3600f,
            crackDecay = 110f, crackGain = 0.88f,
            mechFreqHz = 4100f, mechGain = 0.48f,
            ringFreqHz = 880f, ringGain = 0.16f,
            tailGain = 0.32f, tailCutoffHz = 1650f, drive = 1.90f
        };

        // 3: SU-57 FELON — Çift 30mm GSh-30-1 Ağır Oto-Top (Derin, tok, ağır Rus 30mm çift barut darbesi)
        var su57Spec = new RealisticGunSpec
        {
            duration = 0.215f, burstCount = 2, burstInterval = 0.019f,
            punchStartHz = 132f, punchEndHz = 42f, punchDecay = 30f, punchGain = 1.08f,
            blastDecay = 25f, blastGain = 1.12f, blastCutoffHz = 2050f,
            crackDecay = 78f, crackGain = 0.56f,
            mechFreqHz = 2400f, mechGain = 0.38f,
            ringFreqHz = 410f, ringGain = 0.24f,
            tailGain = 0.42f, tailCutoffHz = 1050f, drive = 2.05f
        };

        // 4: F-35 LIGHTNING II — 25mm GAU-22/A Dahili Top (3'lü sıkı modern 25mm salvo + gizli bölme rezonansı)
        var f35Spec = new RealisticGunSpec
        {
            duration = 0.195f, burstCount = 3, burstInterval = 0.0135f,
            punchStartHz = 152f, punchEndHz = 50f, punchDecay = 38f, punchGain = 0.88f,
            blastDecay = 30f, blastGain = 1.00f, blastCutoffHz = 2750f,
            crackDecay = 92f, crackGain = 0.68f,
            mechFreqHz = 3100f, mechGain = 0.45f,
            ringFreqHz = 520f, ringGain = 0.19f,
            tailGain = 0.36f, tailCutoffHz = 1300f, drive = 1.88f
        };

        // 5: KAAN TF-X — Milli Ağır Kinetik Top (Çok derin 50Hz şok dalgası + keskin hipersonik çatlama + metalik rezonans)
        var kaanSpec = new RealisticGunSpec
        {
            duration = 0.220f, burstCount = 2, burstInterval = 0.014f,
            punchStartHz = 140f, punchEndHz = 40f, punchDecay = 28f, punchGain = 1.12f,
            blastDecay = 26f, blastGain = 1.10f, blastCutoffHz = 3100f,
            crackDecay = 88f, crackGain = 0.82f,
            mechFreqHz = 3700f, mechGain = 0.44f,
            ringFreqHz = 690f, ringGain = 0.21f,
            tailGain = 0.40f, tailCutoffHz = 1450f, drive = 2.00f
        };

        // Düşman Uçağı — Uzaktan gelen, daha yumuşak cutoff'lu klasik makineli top sesi
        var enemySpec = new RealisticGunSpec
        {
            duration = 0.135f, burstCount = 1, burstInterval = 0f,
            punchStartHz = 148f, punchEndHz = 58f, punchDecay = 48f, punchGain = 0.68f,
            blastDecay = 38f, blastGain = 0.85f, blastCutoffHz = 1650f,
            crackDecay = 105f, crackGain = 0.38f,
            mechFreqHz = 2200f, mechGain = 0.22f,
            ringFreqHz = 480f, ringGain = 0.08f,
            tailGain = 0.26f, tailCutoffHz = 920f, drive = 1.55f
        };

        RealisticGunSpec[] specs = { f16Spec, a10Spec, f22Spec, su57Spec, f35Spec, kaanSpec };
        string[] names = { "Gun_F16", "Gun_A10", "Gun_F22", "Gun_Su57", "Gun_F35", "Gun_KAAN" };

        for (int a = 0; a < 6; a++)
        {
            for (int v = 0; v < GUN_VARIATIONS; v++)
            {
                uint seed = (uint)((a + 1) * 73856093 ^ (v + 1) * 19349663 ^ 0x5A3C9E17);
                _aircraftGunClips[a, v] = BuildRealisticWeaponClip($"{names[a]}_v{v}", sr, specs[a], seed, v);
            }
        }

        for (int v = 0; v < GUN_VARIATIONS; v++)
        {
            uint seed = (uint)((v + 7) * 83492791 ^ 0x2F1B7C43);
            _enemyGunClips[v] = BuildRealisticWeaponClip($"Gun_Enemy_v{v}", sr, enemySpec, seed, v);
        }
    }

    private AudioClip BuildRealisticWeaponClip(string clipName, int sampleRate, RealisticGunSpec spec, uint seed, int variationIndex)
    {
        int totalSamples = Mathf.Max(64, Mathf.RoundToInt(sampleRate * spec.duration));
        float[] dry = new float[totalSamples];
        float dt = 1f / sampleRate;

        // Her varyasyonda mikro-karakter farkı (seri ateşte robotik tekrarı tamamen yok eder)
        float varScale = 1f + (variationIndex - 1) * 0.032f;

        // 1. Ham çok katmanlı balistik darbeleri (burst'leri) oluştur
        int bursts = Mathf.Max(1, spec.burstCount);
        float blastAlpha = dt / ((1f / (2f * Mathf.PI * Mathf.Max(200f, spec.blastCutoffHz))) + dt);
        float hpCrackAlpha = (1f / (2f * Mathf.PI * 2600f)) / ((1f / (2f * Mathf.PI * 2600f)) + dt);

        // Pink-benzeri barut gürültüsü için 3-kademeli filtre durumu
        float p0 = 0f, p1 = 0f, p2 = 0f;
        float blastLp = 0f;
        float crackHp = 0f;
        float prevWhite = 0f;

        for (int b = 0; b < bursts; b++)
        {
            float jitter = (b == 0) ? 0f : ((variationIndex - 1) * 0.0009f);
            float startSec = Mathf.Max(0f, b * spec.burstInterval + jitter);
            int startSample = Mathf.RoundToInt(startSec * sampleRate);
            float burstGain = (b == 0) ? 1.0f : Mathf.Pow(0.88f, b);

            // Faz biriktirici (frekans kaymasında pürüzsüz faz için)
            float punchPhase = 0f;
            float mechPhase = 0f;
            float ringPhase = 0f;

            for (int i = startSample; i < totalSamples; i++)
            {
                float lt = (i - startSample) * dt;
                if (lt > 0.14f) break;

                // Xorshift32 beyaz gürültü
                seed ^= seed << 13;
                seed ^= seed >> 17;
                seed ^= seed << 5;
                float white = ((seed & 0xFFFF) / 32767.5f) - 1f;

                // Pink/Kahverengi ağırlıklı barut gazı gürültüsü
                p0 = 0.997f * p0 + white * 0.029f;
                p1 = 0.965f * p1 + white * 0.085f;
                p2 = 0.780f * p2 + white * 0.240f;
                float powderNoise = (p0 + p1 + p2 + white * 0.22f) * 1.45f;

                // Low-pass filtrelenmiş namlu patlaması
                blastLp += blastAlpha * (powderNoise - blastLp);

                // High-pass filtrelenmiş süpersonik mermi çatlaması (crack)
                crackHp = hpCrackAlpha * (crackHp + white - prevWhite);
                prevWhite = white;

                // 0.3ms çok hızlı saldırı (gerçek barut patlaması anlıktır, yumuşak sinüs gibi değil)
                float attack = Mathf.Clamp01(lt / 0.00035f);

                // Katman 1: Göğüs vuran alt-bas şok dalgası (çok hızlı frekans düşüşü)
                float punchFreq = Mathf.Lerp(spec.punchEndHz, spec.punchStartHz * varScale, Mathf.Exp(-lt * 65f));
                punchPhase += 2f * Mathf.PI * punchFreq * dt;
                float punchEnv = Mathf.Exp(-lt * spec.punchDecay) * attack;
                float punch = Mathf.Sin(punchPhase) * punchEnv * spec.punchGain;

                // Katman 2: Barut / namlu gaz patlaması
                float blastEnv = Mathf.Exp(-lt * spec.blastDecay) * attack;
                float blast = blastLp * blastEnv * spec.blastGain;

                // Katman 3: Süpersonik balistik çatlama (ilk 1-14ms)
                float crackEnv = Mathf.Exp(-lt * spec.crackDecay) * Mathf.Clamp01(lt / 0.0002f);
                float crack = crackHp * crackEnv * spec.crackGain;

                // Katman 4: Mekanik kama / döner namlu metalik klik (ilk 0-5ms)
                mechPhase += 2f * Mathf.PI * (spec.mechFreqHz * varScale) * dt;
                float mechEnv = Mathf.Exp(-lt * 320f) * attack;
                float mech = (Mathf.Sin(mechPhase) * 0.65f + Mathf.Sin(mechPhase * 1.73f) * 0.35f) * mechEnv * spec.mechGain;

                // Katman 5: Kısa metalik namlu/gövde rezonansı
                ringPhase += 2f * Mathf.PI * (spec.ringFreqHz * varScale) * dt;
                float ringEnv = Mathf.Exp(-lt * 52f) * attack;
                float ring = (Mathf.Sin(ringPhase) * 0.7f + Mathf.Sin(ringPhase * 2.31f) * 0.3f) * ringEnv * spec.ringGain;

                dry[i] += (punch + blast + crack + mech + ring) * burstGain;
            }
        }

        // 2. Gökyüzü / Kokpit Çoklu Erken Yansıma (Early Reflections + Low-Pass Tail)
        // Kuru sentetik sesi gerçekçi açık hava savaş uçağı kaydına dönüştürür
        int[] tapDelays =
        {
            Mathf.RoundToInt(0.0068f * sampleRate),
            Mathf.RoundToInt(0.0137f * sampleRate),
            Mathf.RoundToInt(0.0231f * sampleRate),
            Mathf.RoundToInt(0.0365f * sampleRate),
            Mathf.RoundToInt(0.0520f * sampleRate)
        };
        float[] tapGains = { 0.42f, 0.30f, 0.21f, 0.14f, 0.08f };

        float[] wet = new float[totalSamples];
        float tailAlpha = dt / ((1f / (2f * Mathf.PI * Mathf.Max(200f, spec.tailCutoffHz))) + dt);
        float tailLp = 0f;

        for (int i = 0; i < totalSamples; i++)
        {
            float refl = 0f;
            for (int tIdx = 0; tIdx < tapDelays.Length; tIdx++)
            {
                int src = i - tapDelays[tIdx];
                if (src >= 0) refl += dry[src] * tapGains[tIdx];
            }
            tailLp += tailAlpha * (refl - tailLp);
            wet[i] = dry[i] + tailLp * spec.tailGain;
        }

        // 3. Asimetrik Doygunluk (Basınç dalgası sıcaklığı) + DC Blocker + Tepe Normalizasyonu
        float dcPrevIn = 0f;
        float dcPrevOut = 0f;
        float maxAbs = 0.001f;
        float[] output = new float[totalSamples];

        for (int i = 0; i < totalSamples; i++)
        {
            float x = wet[i] * spec.drive;
            // Asimetrik soft-clip: pozitif basınç şoku biraz daha sert, negatif taraf sıcak yuvarlak
            float shaped = x >= 0f
                ? (float)System.Math.Tanh(x * 1.12)
                : (float)System.Math.Tanh(x * 0.92);

            // DC blocker (~28Hz high-pass)
            float dcOut = shaped - dcPrevIn + 0.996f * dcPrevOut;
            dcPrevIn = shaped;
            dcPrevOut = dcOut;

            // Son 10ms yumuşak sönümleme (tıklama önleyici)
            float fadeOut = Mathf.Clamp01((totalSamples - 1 - i) / (sampleRate * 0.010f));
            output[i] = dcOut * fadeOut;

            float absVal = Mathf.Abs(output[i]);
            if (absVal > maxAbs) maxAbs = absVal;
        }

        float norm = 0.92f / maxAbs;
        for (int i = 0; i < totalSamples; i++)
            output[i] *= norm;

        AudioClip clip = AudioClip.Create(clipName, totalSamples, 1, sampleRate, false);
        clip.SetData(output, 0);
        return clip;
    }

    /// <summary>
    /// Uçak veya Boss patladığında tok bir patlama sesi oynatır.
    /// </summary>
    public void PlayExplosion(bool isBoss = false)
    {
        if (isMuted || _sfxSource == null) return;

        AudioClip clip = Resources.Load<AudioClip>("explosion");
        if (clip == null)
        {
            EnsureSynthClips();
            clip = _synthExplosionClip != null ? _synthExplosionClip : gunfireClip;
        }

        if (clip != null)
        {
            _sfxSource.pitch = isBoss ? Random.Range(0.55f, 0.70f) : Random.Range(0.85f, 1.05f);
            float vol = sfxVolume * (isBoss ? 1.0f : 0.88f);
            _sfxSource.PlayOneShot(clip, vol);
        }
    }

    /// <summary>
    /// Seviye atlandığında veya büyük ödül kazanıldığında zafer fanfarı sesi oynatır.
    /// </summary>
    public void PlayRewardFanfare()
    {
        if (isMuted || _sfxSource == null) return;

        AudioClip clip = Resources.Load<AudioClip>("reward_fanfare");
        if (clip == null) clip = Resources.Load<AudioClip>("fanfare");
        if (clip == null)
        {
            EnsureSynthClips();
            clip = _synthFanfareClip;
        }

        if (clip != null)
        {
            _sfxSource.pitch = 1.0f;
            _sfxSource.PlayOneShot(clip, sfxVolume);
        }
        else if (gunfireClip != null)
        {
            _sfxSource.pitch = 1.85f;
            _sfxSource.PlayOneShot(gunfireClip, sfxVolume * 0.75f);
        }
    }

    public void PlayShieldHit()
    {
        PlaySynthEffect(ref _shieldHitClip, 0.92f, 1.08f, 0.65f);
    }

    public void PlayLootPickup(bool isKey = false)
    {
        EnsureSynthClips();
        AudioClip clip = isKey ? _keyPickupClip : _lootPickupClip;
        if (isMuted || _sfxSource == null || clip == null) return;
        _sfxSource.pitch = 1.0f;
        _sfxSource.PlayOneShot(clip, sfxVolume * 0.85f);
    }

    public void PlayWarningAlarm()
    {
        PlaySynthEffect(ref _warningAlarmClip, 0.98f, 1.02f, 0.78f);
    }

    public void PlayMissileLaunch()
    {
        if (isMuted) return;
        InitializeAudioSources();
        LoadClipsIfNull();

        if (_missileFxClip != null && _missileSource != null)
        {
            if (_missileLaunchCutCoroutine != null)
            {
                StopCoroutine(_missileLaunchCutCoroutine);
                _missileLaunchCutCoroutine = null;
            }
            _missileSource.Stop();
            _missileSource.clip = _missileFxClip;
            _missileSource.pitch = Random.Range(0.96f, 1.04f);
            _missileSource.volume = Mathf.Clamp01(sfxVolume * 0.92f);
            _missileSource.time = 0f;
            _missileSource.Play();

            // Füze hedefe çarpana kadar yalnızca atılış/uçuş vınlamasını çal (boşa giderse patlama kısmına geçmesin)
            if (_missileFxClip.length > MISSILE_IMPACT_OFFSET_SEC && gameObject.activeInHierarchy)
            {
                _missileLaunchCutCoroutine = StartCoroutine(StopMissileLaunchBeforeImpactRoutine(MISSILE_IMPACT_OFFSET_SEC - 0.04f));
            }
            return;
        }

        PlaySynthEffect(ref _missileLaunchClip, 0.92f, 1.08f, 0.75f);
    }

    private System.Collections.IEnumerator StopMissileLaunchBeforeImpactRoutine(float maxSeconds)
    {
        yield return new WaitForSeconds(maxSeconds);
        if (_missileSource != null && _missileSource.isPlaying)
        {
            _missileSource.Stop();
        }
        _missileLaunchCutCoroutine = null;
    }

    /// <summary>
    /// Güdümlü füze düşman uçağına çarptığında missile_fx klibinin çarpma ve patlama bölümünü oynatır.
    /// </summary>
    public void PlayMissileImpact()
    {
        if (isMuted) return;
        InitializeAudioSources();
        LoadClipsIfNull();

        if (_missileLaunchCutCoroutine != null)
        {
            StopCoroutine(_missileLaunchCutCoroutine);
            _missileLaunchCutCoroutine = null;
        }
        if (_missileSource != null && _missileSource.isPlaying)
        {
            _missileSource.Stop();
        }

        if (_missileFxClip != null && _missileImpactSource != null)
        {
            _missileImpactSource.Stop();
            _missileImpactSource.clip = _missileFxClip;
            _missileImpactSource.pitch = Random.Range(0.95f, 1.05f);
            _missileImpactSource.volume = Mathf.Clamp01(sfxVolume * 1.0f);
            float startOffset = (_missileFxClip.length > MISSILE_IMPACT_OFFSET_SEC + 0.25f) ? MISSILE_IMPACT_OFFSET_SEC : 0f;
            _missileImpactSource.time = startOffset;
            _missileImpactSource.Play();
            return;
        }

        PlayExplosion(isBoss: false);
    }

    public void PlayGraze(int comboCount = 1)
    {
        float pitchStep = Mathf.Clamp(0.85f + (comboCount * 0.015f), 0.85f, 1.08f);
        PlaySynthEffect(ref _grazeClip, pitchStep - 0.02f, pitchStep + 0.02f, 0.48f);
    }

    public void PlayComboTierUp(float multiplier)
    {
        float pitch = Mathf.Clamp(0.85f + (multiplier - 1f) * 0.08f, 0.85f, 1.08f);
        PlaySynthEffect(ref _comboTierClip, pitch, pitch + 0.02f, 0.65f);
    }

    public void PlayThunder()
    {
        PlaySynthEffect(ref _thunderClip, 0.82f, 0.96f, 0.78f);
    }

    public void PlayButtonClick()
    {
        PlaySynthEffect(ref _buttonClickClip, 0.94f, 1.04f, 0.55f);
    }

    private void PlaySynthEffect(ref AudioClip clipField, float minPitch, float maxPitch, float volumeScale)
    {
        if (isMuted || _sfxSource == null) return;
        EnsureSynthClips();
        if (clipField == null) return;
        _sfxSource.pitch = Random.Range(minPitch, maxPitch);
        _sfxSource.PlayOneShot(clipField, sfxVolume * volumeScale);
    }

    private void EnsureSynthClips()
    {
        if (_shieldHitClip != null) return;

        const int sr = 22050;

        // 1. Tok Mekanik Kokpit Anahtarı Sesi (Buton Tıklaması - Kesinlikle tiz/cızırtısız)
        _buttonClickClip = BuildSynthClip("SynthButtonClick", sr, 0.055f, (t, n) =>
        {
            float freq = Mathf.Lerp(175f, 58f, n);
            float env = Mathf.Exp(-n * 7.5f) * (1f - Mathf.Exp(-n * 90f));
            return (Mathf.Sin(2f * Mathf.PI * freq * t) + 0.45f * Mathf.Sin(4f * Mathf.PI * freq * t)) * env * 0.65f;
        }, cutoffHz: 420f);

        // 2. Ağır Zırh / Kalkan Darbe Sesi (Derin metalik bas vuruşu)
        _shieldHitClip = BuildSynthClip("SynthShieldHit", sr, 0.16f, (t, n) =>
        {
            float freq = Mathf.Lerp(210f, 64f, n);
            float env = (1f - n) * (1f - n);
            return (Mathf.Sin(2f * Mathf.PI * freq * t) + 0.4f * Mathf.Sin(3f * Mathf.PI * freq * t)) * env * 0.70f;
        }, cutoffHz: 380f);

        // 3. İkmal / Ganimet Toplama (Tok hidrolik kilit sesi)
        _lootPickupClip = BuildSynthClip("SynthLoot", sr, 0.16f, (t, n) =>
        {
            float freq = n < 0.45f ? 146.83f : 220.0f; // D3 -> A3 derin bas aralığı
            float env = Mathf.Sin(Mathf.PI * n);
            return (Mathf.Sin(2f * Mathf.PI * freq * t) + 0.35f * Mathf.Sin(4f * Mathf.PI * freq * t)) * env * 0.60f;
        }, cutoffHz: 460f);

        // 4. Sandık Anahtarı Toplama (Derin askeri akor kilidi)
        _keyPickupClip = BuildSynthClip("SynthKeyLoot", sr, 0.28f, (t, n) =>
        {
            float freq = (n < 0.33f) ? 130.81f : (n < 0.66f ? 164.81f : 196.00f); // C3 -> E3 -> G3 tok bas akor
            float env = Mathf.Clamp01(1f - n * 0.75f);
            return (Mathf.Sin(2f * Mathf.PI * freq * t) + 0.4f * Mathf.Sin(2f * Mathf.PI * (freq * 0.5f) * t)) * env * 0.65f;
        }, cutoffHz: 480f);

        // 5. Boss / Tehlike Alarmı (Kaba, sert denizaltı / savaş jeti bas kornası - 135Hz -> 92Hz)
        _warningAlarmClip = BuildSynthClip("SynthWarning", sr, 0.42f, (t, n) =>
        {
            float half = (n < 0.5f) ? n * 2f : (n - 0.5f) * 2f;
            float freq = Mathf.Lerp(148f, 96f, half);
            float env = Mathf.Sin(Mathf.PI * half);
            float raw = Mathf.Sin(2f * Mathf.PI * freq * t) + 0.55f * Mathf.Sin(4f * Mathf.PI * freq * t) + 0.30f * Mathf.Sin(6f * Mathf.PI * freq * t);
            return (float)System.Math.Tanh(raw * 1.6f) * env * 0.72f;
        }, cutoffHz: 360f);

        // 6. Füze Ateşleme (Derin roket motoru ateşleme gümbürtüsü)
        _missileLaunchClip = BuildSynthClip("SynthMissile", sr, 0.26f, (t, n) =>
        {
            float freq = Mathf.Lerp(145f, 48f, n);
            float rumble = Mathf.Sin(2f * Mathf.PI * freq * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * (freq * 1.45f) * t);
            float env = Mathf.Pow(1f - n, 1.3f);
            return (float)System.Math.Tanh(rumble * 1.8f) * env * 0.75f;
        }, cutoffHz: 340f);

        // 7. Patlama Sesi (Derin sub-bass şok dalgası)
        _synthExplosionClip = BuildSynthClip("SynthExplosion", sr, 0.40f, (t, n) =>
        {
            float thump = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(105f, 30f, n) * t);
            float sub = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(65f, 24f, n) * t);
            float env = Mathf.Pow(1f - n, 1.6f);
            return (float)System.Math.Tanh((thump * 0.85f + sub * 0.75f) * 2.0f) * env * 0.82f;
        }, cutoffHz: 280f);

        // 8. Zafer / Ödül Sesi (Derin sinematik pirinç/bas güç akoru)
        _synthFanfareClip = BuildSynthClip("SynthFanfare", sr, 0.44f, (t, n) =>
        {
            float freq = (n < 0.30f) ? 110.0f : 146.83f; // A2 -> D3 ağır bas fanfar
            float env = Mathf.Clamp01(1f - n * 0.7f);
            float chord = Mathf.Sin(2f * Mathf.PI * freq * t)
                        + 0.65f * Mathf.Sin(2f * Mathf.PI * (freq * 0.5f) * t)
                        + 0.45f * Mathf.Sin(2f * Mathf.PI * (freq * 1.5f) * t);
            return (float)System.Math.Tanh(chord * 1.3f) * env * 0.68f;
        }, cutoffHz: 440f);

        // 9. Mermi Sıyrılma / Graze (Tok rüzgar/türbin bas geçişi)
        _grazeClip = BuildSynthClip("SynthGraze", sr, 0.10f, (t, n) =>
        {
            float freq = Mathf.Lerp(180f, 110f, n);
            float env = Mathf.Sin(Mathf.PI * n);
            return Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.52f;
        }, cutoffHz: 360f);

        // 10. Kombo Kademe Yükselişi (Ağır türbin güçlenme sesi)
        _comboTierClip = BuildSynthClip("SynthComboTier", sr, 0.22f, (t, n) =>
        {
            float freq = n < 0.45f ? 130.81f : 174.61f; // C3 -> F3
            float env = Mathf.Clamp01(1f - n * 0.65f);
            return (Mathf.Sin(2f * Mathf.PI * freq * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * (freq * 0.5f) * t)) * env * 0.62f;
        }, cutoffHz: 420f);

        // 11. Gök Gürültüsü (Derin atmosferik sub-bass gürleme)
        _thunderClip = BuildSynthClip("SynthThunder", sr, 0.50f, (t, n) =>
        {
            float rumble = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(82f, 28f, n) * t)
                         + 0.6f * Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(54f, 22f, n) * t);
            float env = Mathf.Pow(1f - n, 1.4f);
            return (float)System.Math.Tanh(rumble * 1.7f) * env * 0.80f;
        }, cutoffHz: 240f);
    }

    private AudioClip BuildSynthClip(string clipName, int sampleRate, float duration, System.Func<float, float, float> sampleFunc, float cutoffHz = 450f)
    {
        int totalSamples = Mathf.Max(64, Mathf.RoundToInt(sampleRate * duration));
        float[] data = new float[totalSamples];
        for (int i = 0; i < totalSamples; i++)
        {
            float n = (float)i / totalSamples;
            float t = (float)i / sampleRate;
            // Yumuşak fade-in / fade-out zarfı ile tıklama/cızırtı artefaktlarını tamamen önle
            float edgeFade = Mathf.Clamp01(i / 48f) * Mathf.Clamp01((totalSamples - 1 - i) / 96f);
            data[i] = Mathf.Clamp(sampleFunc(t, n) * edgeFade, -0.92f, 0.92f);
        }

        // 3 kademeli Low-Pass filtre ile tüm tiz cızırtıları sil, tok ve sert bas karakteri koru
        float rc = 1.0f / (2.0f * Mathf.PI * Mathf.Max(80f, cutoffHz));
        float dt = 1.0f / sampleRate;
        float alpha = dt / (rc + dt);
        for (int pass = 0; pass < 3; pass++)
        {
            float val = 0f;
            for (int i = 0; i < totalSamples; i++)
            {
                val += alpha * (data[i] - val);
                data[i] = val;
            }
        }

        AudioClip clip = AudioClip.Create(clipName, totalSamples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private bool _prefsDirty = false;
    private float _nextPrefsSaveTime = 0f;

    private void MarkPrefsDirty()
    {
        _prefsDirty = true;
        _nextPrefsSaveTime = Time.unscaledTime + 0.6f;
    }

    private void Update()
    {
        if (_prefsDirty && Time.unscaledTime >= _nextPrefsSaveTime)
        {
            _prefsDirty = false;
            PlayerPrefs.Save();
        }
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus && _prefsDirty)
        {
            _prefsDirty = false;
            PlayerPrefs.Save();
        }
    }

    private void OnApplicationQuit()
    {
        if (_prefsDirty)
        {
            _prefsDirty = false;
            PlayerPrefs.Save();
        }
    }

    /// <summary>
    /// Arka plan savaş müziğinin ses düzeyini ayarlar (0.0 - 1.0).
    /// </summary>
    public void SetMusicVolume(float volume)
    {
        musicVolume = Mathf.Clamp01(volume);
        if (musicVolume > 0f && isMuted)
        {
            isMuted = false;
            PlayerPrefs.SetInt(PREF_MUTED, 0);
        }
        PlayerPrefs.SetFloat(PREF_MUSIC_VOL, musicVolume);
        MarkPrefsDirty();

        if (_musicSource != null)
        {
            _musicSource.volume = isMuted ? 0f : musicVolume;
            if (musicVolume > 0f && !_musicSource.isPlaying && !isMuted)
            {
                _musicSource.Play();
            }
        }
    }

    /// <summary>
    /// Mermi ve patlama ses efektlerinin düzeyini ayarlar (0.0 - 1.0).
    /// </summary>
    public void SetSFXVolume(float volume)
    {
        sfxVolume = Mathf.Clamp01(volume);
        if (sfxVolume > 0f && isMuted)
        {
            isMuted = false;
            PlayerPrefs.SetInt(PREF_MUTED, 0);
        }
        PlayerPrefs.SetFloat(PREF_SFX_VOL, sfxVolume);
        MarkPrefsDirty();

        if (_sfxSource != null)
            _sfxSource.volume = isMuted ? 0f : 1f;
        if (_gunfireSource != null)
            _gunfireSource.volume = isMuted ? 0f : 1f;
        if (_missileSource != null)
            _missileSource.volume = isMuted ? 0f : Mathf.Clamp01(sfxVolume * 0.92f);
        if (_missileImpactSource != null)
            _missileImpactSource.volume = isMuted ? 0f : sfxVolume;
    }

    private Coroutine _duckCoroutine;

    /// <summary>
    /// Askeri telsiz konuşması başladığında arka plan savaş müziğini yumuşakça kısar (Audio Ducking).
    /// </summary>
    public void DuckMusic(float targetFactor = 0.35f, float duration = 0.18f)
    {
        if (isMuted || _musicSource == null) return;
        if (_duckCoroutine != null) StopCoroutine(_duckCoroutine);
        _duckCoroutine = StartCoroutine(FadeMusicVolumeRoutine(musicVolume * targetFactor, duration));
    }

    /// <summary>
    /// Telsiz konuşması bittiğinde savaş müziğini eski seviyesine geri getirir.
    /// </summary>
    public void RestoreMusic(float duration = 0.35f)
    {
        if (isMuted || _musicSource == null) return;
        if (_duckCoroutine != null) StopCoroutine(_duckCoroutine);
        _duckCoroutine = StartCoroutine(FadeMusicVolumeRoutine(musicVolume, duration));
    }

    private System.Collections.IEnumerator FadeMusicVolumeRoutine(float targetVol, float duration)
    {
        if (_musicSource == null) yield break;
        float startVol = _musicSource.volume;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            _musicSource.volume = Mathf.Lerp(startVol, targetVol, elapsed / duration);
            yield return null;
        }
        _musicSource.volume = targetVol;
    }

    /// <summary>
    /// Tüm sesleri tek tuşla açar/kapatır (Mute).
    /// </summary>
    public void ToggleMute()
    {
        isMuted = !isMuted;
        PlayerPrefs.SetInt(PREF_MUTED, isMuted ? 1 : 0);
        MarkPrefsDirty();

        if (_musicSource != null)
            _musicSource.volume = isMuted ? 0f : musicVolume;

        if (_sfxSource != null)
            _sfxSource.volume = isMuted ? 0f : 1f;
        if (_gunfireSource != null)
            _gunfireSource.volume = isMuted ? 0f : 1f;
        if (_missileSource != null)
            _missileSource.volume = isMuted ? 0f : Mathf.Clamp01(sfxVolume * 0.92f);
        if (_missileImpactSource != null)
            _missileImpactSource.volume = isMuted ? 0f : sfxVolume;
    }
}

