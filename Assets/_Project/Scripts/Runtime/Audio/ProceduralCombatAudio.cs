using UnityEngine;

/// <summary>
/// 现代动作战斗程序化音频合成引擎（44.1 kHz 纯 DSP 实时生成，零外部音频依赖）：
/// 为重制版新增核心机制提供高辨识度、清脆厚重的音效反馈：
/// - 极限闪避（子弹时间低频下潜 + 晶莹刀鸣）
/// - Boss 破防 BREAK（重型青铜战锣 + 碎甲爆裂 + 胜利泛音）
/// - 战中切武器（凌厉拔刀清越金属颤音）
/// - 援护切将弹反（锋利格挡交锋 + 破风瞬切）
/// - 战魂赐福弹窗与三档稀有度选卡（五声音阶古筝/编钟泛音）
/// - 战魂双重神力觉醒与四系爆发冲击波（雷/震/血/魂）
/// - 连击段位突破 S/SS/SSS 金属升调提示音
/// 自动遵从全局 AudioListener.volume（vol_master），支持慢动作与暂停界面正常发声。
/// </summary>
public static class ProceduralCombatAudio
{
	public enum SfxId
	{
		PerfectDodge = 0,
		BossBreak = 1,
		WeaponSwap = 2,
		AssistCounter = 3,
		BoonOpen = 4,
		BoonPickCommon = 5,
		BoonPickRare = 6,
		BoonPickLegendary = 7,
		DuoAwaken = 8,
		DuoNovaStorm = 9,
		DuoNovaShatter = 10,
		DuoNovaCrimson = 11,
		DuoNovaSoul = 12,
		ComboRankUp = 13,
		GoldenWarning = 14,
		GoldenCounter = 15
	}

	public const int SampleRate = 44100;

	public const int SfxCount = 16;

	private static readonly AudioClip[] clipCache = new AudioClip[SfxCount];

	private static AudioSource sharedSource;

	private static readonly float[] lastPlayedAt = new float[SfxCount];

	private static bool subscribed;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStaticState()
	{
		UnsubscribeFromCombatEvents();
		sharedSource = null;
		for (int i = 0; i < SfxCount; i++)
		{
			clipCache[i] = null;
			lastPlayedAt[i] = 0f;
		}
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	public static void EnsureEventSubscriptions()
	{
		if (subscribed)
		{
			return;
		}
		subscribed = true;
		CombatEvents.PerfectDodgeTriggered += PlayPerfectDodge;
		CombatEvents.BossBroken += PlayBossBreak;
		CombatEvents.WeaponSwapped += PlayWeaponSwap;
		CombatEvents.AssistCounterTriggered += PlayAssistCounter;
		CombatEvents.ComboRankCrossed += HandleComboRankCrossed;
		CombatEvents.BoonDraftOpened += PlayBoonOpen;
		CombatEvents.BoonSelected += PlayBoonSelect;
		CombatEvents.DuoUnlocked += HandleDuoUnlocked;
		CombatEvents.DuoTriggered += PlayDuoNova;
		CombatEvents.GoldenCounterWarning += PlayGoldenWarning;
		CombatEvents.GoldenCounterTriggered += PlayGoldenCounter;
	}

	private static void UnsubscribeFromCombatEvents()
	{
		if (!subscribed)
		{
			return;
		}
		subscribed = false;
		CombatEvents.PerfectDodgeTriggered -= PlayPerfectDodge;
		CombatEvents.BossBroken -= PlayBossBreak;
		CombatEvents.WeaponSwapped -= PlayWeaponSwap;
		CombatEvents.AssistCounterTriggered -= PlayAssistCounter;
		CombatEvents.ComboRankCrossed -= HandleComboRankCrossed;
		CombatEvents.BoonDraftOpened -= PlayBoonOpen;
		CombatEvents.BoonSelected -= PlayBoonSelect;
		CombatEvents.DuoUnlocked -= HandleDuoUnlocked;
		CombatEvents.DuoTriggered -= PlayDuoNova;
		CombatEvents.GoldenCounterWarning -= PlayGoldenWarning;
		CombatEvents.GoldenCounterTriggered -= PlayGoldenCounter;
	}

	private static void HandleComboRankCrossed(int comboCount)
	{
		PlayComboRankUp();
	}

	private static void HandleDuoUnlocked(RogueliteBoons.DuoId duoId)
	{
		PlayDuoAwaken();
	}

	private static void EnsureSource()
	{
		if (sharedSource != null)
		{
			return;
		}
		GameObject go = new GameObject("__ProceduralCombatAudio");
		Object.DontDestroyOnLoad(go);
		sharedSource = go.AddComponent<AudioSource>();
		sharedSource.playOnAwake = false;
		sharedSource.loop = false;
		sharedSource.spatialBlend = 0f;
		sharedSource.ignoreListenerPause = true;
		sharedSource.priority = 64;
	}

	public static void Play(SfxId id, float volumeScale = 1f)
	{
		if (!Application.isPlaying)
		{
			return;
		}
		int idx = (int)id;
		if (idx < 0 || idx >= SfxCount)
		{
			return;
		}
		float now = Time.unscaledTime;
		if (now - lastPlayedAt[idx] < 0.045f)
		{
			return;
		}
		lastPlayedAt[idx] = now;

		AudioClip clip = GetOrCreateClip(id);
		if (clip == null)
		{
			return;
		}
		EnsureSource();
		float master = PlayerPrefs.GetFloat("vol_master", 1f);
		if (master <= 0.001f)
		{
			return;
		}
		float cfgGain = RemasterGameConfig.Current.proceduralAudioMasterGain;
		sharedSource.PlayOneShot(clip, Mathf.Clamp(volumeScale * cfgGain, 0.05f, 1.35f));
	}

	public static void PlayPerfectDodge()
	{
		Play(SfxId.PerfectDodge, 0.78f);
	}

	public static void PlayBossBreak()
	{
		Play(SfxId.BossBreak, 0.88f);
	}

	public static void PlayWeaponSwap()
	{
		Play(SfxId.WeaponSwap, 0.72f);
	}

	public static void PlayAssistCounter()
	{
		Play(SfxId.AssistCounter, 0.78f);
	}

	public static void PlayBoonOpen()
	{
		Play(SfxId.BoonOpen, 0.62f);
	}

	public static void PlayBoonSelect(RogueliteBoons.Rarity rarity)
	{
		switch (rarity)
		{
			case RogueliteBoons.Rarity.Legendary:
				Play(SfxId.BoonPickLegendary, 0.80f);
				break;
			case RogueliteBoons.Rarity.Rare:
				Play(SfxId.BoonPickRare, 0.72f);
				break;
			default:
				Play(SfxId.BoonPickCommon, 0.65f);
				break;
		}
	}

	public static void PlayDuoAwaken()
	{
		Play(SfxId.DuoAwaken, 0.90f);
	}

	public static void PlayDuoNova(RogueliteBoons.DuoId duoId)
	{
		switch (duoId)
		{
			case RogueliteBoons.DuoId.StormArsenal:
				Play(SfxId.DuoNovaStorm, 0.76f);
				break;
			case RogueliteBoons.DuoId.PhantomShatter:
				Play(SfxId.DuoNovaShatter, 0.82f);
				break;
			case RogueliteBoons.DuoId.CrimsonRampage:
				Play(SfxId.DuoNovaCrimson, 0.56f);
				break;
			default:
				Play(SfxId.DuoNovaSoul, 0.74f);
				break;
		}
	}

	public static void PlayComboRankUp()
	{
		Play(SfxId.ComboRankUp, 0.66f);
	}

	public static void PlayGoldenWarning()
	{
		Play(SfxId.GoldenWarning, 0.76f);
	}

	public static void PlayGoldenCounter()
	{
		Play(SfxId.GoldenCounter, 0.92f);
	}

	public static AudioClip GetOrCreateClip(SfxId id)
	{
		int idx = (int)id;
		if (idx < 0 || idx >= SfxCount)
		{
			return null;
		}
		if (clipCache[idx] != null)
		{
			return clipCache[idx];
		}
		float[] samples = SynthesizeSamples(id);
		AudioClip clip = AudioClip.Create("SFX_" + id.ToString(), samples.Length, 1, SampleRate, false);
		clip.SetData(samples, 0);
		clipCache[idx] = clip;
		return clip;
	}

	/// <summary>纯数学确定性 PCM 波形合成，可供 EditMode 单元测试直接校验幅值与完整性。</summary>
	public static float[] SynthesizeSamples(SfxId id)
	{
		switch (id)
		{
			case SfxId.PerfectDodge:
				return SynthPerfectDodge();
			case SfxId.BossBreak:
				return SynthBossBreak();
			case SfxId.WeaponSwap:
				return SynthWeaponSwap();
			case SfxId.AssistCounter:
				return SynthAssistCounter();
			case SfxId.BoonOpen:
				return SynthChimeArpeggio(new float[] { 587.33f, 880.0f, 1174.66f }, 0.055f, 0.42f, 0.52f);
			case SfxId.BoonPickCommon:
				return SynthChimeArpeggio(new float[] { 659.25f, 987.77f }, 0.045f, 0.34f, 0.52f);
			case SfxId.BoonPickRare:
				return SynthChimeArpeggio(new float[] { 587.33f, 880.0f, 1318.51f }, 0.048f, 0.44f, 0.58f);
			case SfxId.BoonPickLegendary:
				return SynthChimeArpeggio(new float[] { 587.33f, 739.99f, 880.0f, 1174.66f, 1479.98f }, 0.042f, 0.62f, 0.65f);
			case SfxId.DuoAwaken:
				return SynthDuoAwaken();
			case SfxId.DuoNovaStorm:
				return SynthStormNova();
			case SfxId.DuoNovaShatter:
				return SynthShatterNova();
			case SfxId.DuoNovaCrimson:
				return SynthCrimsonPulse();
			case SfxId.DuoNovaSoul:
				return SynthSoulNova();
			case SfxId.ComboRankUp:
				return SynthChimeArpeggio(new float[] { 880.0f, 1318.51f }, 0.04f, 0.28f, 0.56f);
			case SfxId.GoldenWarning:
				return SynthGoldenWarning();
			case SfxId.GoldenCounter:
				return SynthGoldenCounter();
			default:
				return SynthChimeArpeggio(new float[] { 660.0f }, 0.04f, 0.2f, 0.4f);
		}
	}

	private static float[] SynthGoldenWarning()
	{
		float dur = 0.34f;
		int len = Mathf.RoundToInt(dur * SampleRate);
		float[] buf = new float[len];
		for (int i = 0; i < len; i++)
		{
			float t = (float)i / SampleRate;
			float attack = Mathf.Clamp01(t / 0.008f);
			float env = attack * Mathf.Exp(-t * 8.5f);
			// 清脆鎏金铃音双泛音警示（提醒玩家破招反制窗口）
			float tone = Mathf.Sin(2f * Mathf.PI * 1046.5f * t) * 0.55f
				+ Mathf.Sin(2f * Mathf.PI * 1567.98f * t) * 0.35f
				+ Mathf.Sin(2f * Mathf.PI * 2637.02f * t) * 0.20f * Mathf.Exp(-t * 14f);
			buf[i] = SoftClip(tone * env * 0.85f);
		}
		return buf;
	}

	private static float[] SynthGoldenCounter()
	{
		float dur = 0.52f;
		int len = Mathf.RoundToInt(dur * SampleRate);
		float[] buf = new float[len];
		uint rng = 0xC0FFEE99u;
		float subPhase = 0f;
		for (int i = 0; i < len; i++)
		{
			float t = (float)i / SampleRate;
			float subFreq = Mathf.Lerp(175f, 44f, Mathf.Clamp01(t / 0.26f));
			subPhase += 2f * Mathf.PI * subFreq / SampleRate;
			float sub = Mathf.Sin(subPhase) * Mathf.Exp(-t * 7.5f) * 0.72f;
			float clash = (Mathf.Sin(2f * Mathf.PI * 1174.66f * t) * 0.45f
				+ Mathf.Sin(2f * Mathf.PI * 1760.0f * t) * 0.35f
				+ Mathf.Sin(2f * Mathf.PI * 2349.32f * t) * 0.22f) * Mathf.Exp(-t * 6.0f);
			float spark = PseudoNoise(ref rng) * Mathf.Exp(-t * 42f) * 0.48f;
			buf[i] = SoftClip((sub + clash + spark) * 0.92f);
		}
		return buf;
	}

	private static float PseudoNoise(ref uint state)
	{
		state ^= state << 13;
		state ^= state >> 17;
		state ^= state << 5;
		return ((state & 0xFFFFu) / 32768.0f) - 1.0f;
	}

	private static float SoftClip(float x)
	{
		return x / (1.0f + Mathf.Abs(x) * 0.65f);
	}

	private static float[] SynthPerfectDodge()
	{
		float dur = 0.44f;
		int len = Mathf.RoundToInt(dur * SampleRate);
		float[] buf = new float[len];
		uint rng = 0x51A7BEEFu;
		float phaseSub = 0f;
		float phaseHi = 0f;
		float lp = 0f;

		for (int i = 0; i < len; i++)
		{
			float t = i / (float)SampleRate;
			// Sub-bass time-dilation pitch drop (175 Hz -> 48 Hz)
			float fSub = 48f + 127f * Mathf.Exp(-t * 9.5f);
			phaseSub += 2f * Mathf.PI * fSub / SampleRate;
			float subEnv = Mathf.Clamp01(t / 0.012f) * Mathf.Exp(-t * 6.0f);
			float sub = Mathf.Sin(phaseSub) * subEnv * 0.62f;

			// Crystalline silver chime overtone
			float fHi = 1480f + 140f * Mathf.Exp(-t * 14f);
			phaseHi += 2f * Mathf.PI * fHi / SampleRate;
			float hiEnv = Mathf.Clamp01(t / 0.004f) * Mathf.Exp(-t * 8.5f);
			float chime = (Mathf.Sin(phaseHi) * 0.55f + Mathf.Sin(phaseHi * 1.503f) * 0.35f) * hiEnv * 0.34f;

			// Brief airy whoosh
			float n = PseudoNoise(ref rng);
			lp += (n - lp) * 0.14f;
			float whoosh = lp * Mathf.Clamp01(t / 0.02f) * Mathf.Exp(-t * 12f) * 0.30f;

			buf[i] = SoftClip(sub + chime + whoosh);
		}
		return buf;
	}

	private static float[] SynthBossBreak()
	{
		float dur = 0.78f;
		int len = Mathf.RoundToInt(dur * SampleRate);
		float[] buf = new float[len];
		uint rng = 0xB055CAFEu;
		float hp = 0f;
		float prevN = 0f;

		for (int i = 0; i < len; i++)
		{
			float t = i / (float)SampleRate;
			float att = Mathf.Clamp01(t / 0.004f);

			// Heavy bronze war-gong with authentic inharmonic partials
			float gongEnv = att * Mathf.Exp(-t * 3.1f);
			float gong = (
				Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.52f +
				Mathf.Sin(2f * Mathf.PI * 220f * t) * 0.26f +
				Mathf.Sin(2f * Mathf.PI * 303.6f * t) * 0.18f +
				Mathf.Sin(2f * Mathf.PI * 448.0f * t) * 0.14f +
				Mathf.Sin(2f * Mathf.PI * 660.0f * t) * 0.10f * Mathf.Exp(-t * 4.0f)
			) * gongEnv * 0.65f;

			// Sub-impact punch
			float punch = Mathf.Sin(2f * Mathf.PI * (52f + 110f * Mathf.Exp(-t * 28f)) * t) * att * Mathf.Exp(-t * 14f) * 0.55f;

			// High-pass metallic armor shatter crunch
			float n = PseudoNoise(ref rng);
			hp = 0.78f * (hp + n - prevN);
			prevN = n;
			float shatter = hp * Mathf.Exp(-t * 16f) * 0.42f;

			buf[i] = SoftClip(gong + punch + shatter);
		}
		return buf;
	}

	private static float[] SynthWeaponSwap()
	{
		float dur = 0.28f;
		int len = Mathf.RoundToInt(dur * SampleRate);
		float[] buf = new float[len];
		uint rng = 0x50A91234u;
		float prev = 0f;
		float hp = 0f;

		for (int i = 0; i < len; i++)
		{
			float t = i / (float)SampleRate;
			float att = Mathf.Clamp01(t / 0.003f);
			// Razor metallic blade unsheathe ring ("shing!")
			float ringEnv = att * Mathf.Exp(-t * 11.5f);
			float sweep = 1.0f + 0.04f * Mathf.Exp(-t * 35f);
			float steel = (
				Mathf.Sin(2f * Mathf.PI * 2180f * sweep * t) * 0.45f +
				Mathf.Sin(2f * Mathf.PI * 3290f * sweep * t) * 0.35f +
				Mathf.Sin(2f * Mathf.PI * 4820f * t) * 0.20f
			) * ringEnv * 0.46f;

			float n = PseudoNoise(ref rng);
			hp = 0.85f * (hp + n - prev);
			prev = n;
			float scrape = hp * Mathf.Clamp01(t / 0.008f) * Mathf.Exp(-t * 26f) * 0.34f;

			buf[i] = SoftClip(steel + scrape);
		}
		return buf;
	}

	private static float[] SynthAssistCounter()
	{
		float dur = 0.34f;
		int len = Mathf.RoundToInt(dur * SampleRate);
		float[] buf = new float[len];
		uint rng = 0xA5515701u;
		float prev = 0f;
		float hp = 0f;

		for (int i = 0; i < len; i++)
		{
			float t = i / (float)SampleRate;
			float att = Mathf.Clamp01(t / 0.002f);
			float clangEnv = att * Mathf.Exp(-t * 9.0f);
			float clang = (
				Mathf.Sin(2f * Mathf.PI * 1640f * t) * 0.48f +
				Mathf.Sin(2f * Mathf.PI * 2680f * t) * 0.36f +
				Mathf.Sin(2f * Mathf.PI * 3920f * t) * 0.22f
			) * clangEnv * 0.56f;

			float thump = Mathf.Sin(2f * Mathf.PI * (70f + 160f * Mathf.Exp(-t * 32f)) * t) * att * Mathf.Exp(-t * 18f) * 0.45f;

			float n = PseudoNoise(ref rng);
			hp = 0.82f * (hp + n - prev);
			prev = n;
			float spark = hp * Mathf.Exp(-t * 24f) * 0.36f;

			buf[i] = SoftClip(clang + thump + spark);
		}
		return buf;
	}

	private static float[] SynthChimeArpeggio(float[] freqs, float stepSec, float totalDur, float gain)
	{
		int len = Mathf.RoundToInt(totalDur * SampleRate);
		float[] buf = new float[len];
		for (int n = 0; n < freqs.Length; n++)
		{
			float startT = n * stepSec;
			int startIdx = Mathf.RoundToInt(startT * SampleRate);
			float f = freqs[n];
			for (int i = startIdx; i < len; i++)
			{
				float dt = (i - startIdx) / (float)SampleRate;
				float env = Mathf.Clamp01(dt / 0.004f) * Mathf.Exp(-dt * 6.8f);
				float tone = (
					Mathf.Sin(2f * Mathf.PI * f * dt) * 0.65f +
					Mathf.Sin(2f * Mathf.PI * f * 2.0f * dt) * 0.24f * Mathf.Exp(-dt * 5.0f) +
					Mathf.Sin(2f * Mathf.PI * f * 3.01f * dt) * 0.11f * Mathf.Exp(-dt * 11.0f)
				) * env;
				buf[i] += tone * gain / Mathf.Sqrt(freqs.Length);
			}
		}
		for (int i = 0; i < len; i++)
		{
			buf[i] = SoftClip(buf[i]);
		}
		return buf;
	}

	private static float[] SynthDuoAwaken()
	{
		float dur = 0.86f;
		int len = Mathf.RoundToInt(dur * SampleRate);
		float[] buf = new float[len];
		float[] chord = new float[] { 293.66f, 440.0f, 587.33f, 739.99f, 880.0f, 1174.66f };
		for (int c = 0; c < chord.Length; c++)
		{
			int startIdx = Mathf.RoundToInt(c * 0.036f * SampleRate);
			float f = chord[c];
			for (int i = startIdx; i < len; i++)
			{
				float dt = (i - startIdx) / (float)SampleRate;
				float env = Mathf.Clamp01(dt / 0.008f) * Mathf.Exp(-dt * 3.4f);
				buf[i] += (Mathf.Sin(2f * Mathf.PI * f * dt) * 0.72f + Mathf.Sin(2f * Mathf.PI * f * 2.0f * dt) * 0.28f) * env * 0.24f;
			}
		}
		for (int i = 0; i < len; i++)
		{
			float t = i / (float)SampleRate;
			float drum = Mathf.Sin(2f * Mathf.PI * (58f + 92f * Mathf.Exp(-t * 18f)) * t) * Mathf.Clamp01(t / 0.004f) * Mathf.Exp(-t * 5.2f) * 0.55f;
			buf[i] = SoftClip(buf[i] + drum);
		}
		return buf;
	}

	private static float[] SynthStormNova()
	{
		float dur = 0.42f;
		int len = Mathf.RoundToInt(dur * SampleRate);
		float[] buf = new float[len];
		uint rng = 0x7007D00Du;
		float lp = 0f;
		for (int i = 0; i < len; i++)
		{
			float t = i / (float)SampleRate;
			float n = PseudoNoise(ref rng);
			lp += (n - lp) * 0.35f;
			float crackle = (n - lp * 0.5f) * Mathf.Exp(-t * 9.5f) * (0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * 42f * t));
			float boom = Mathf.Sin(2f * Mathf.PI * (55f + 180f * Mathf.Exp(-t * 22f)) * t) * Mathf.Exp(-t * 8.5f) * 0.62f;
			buf[i] = SoftClip(crackle * 0.55f + boom);
		}
		return buf;
	}

	private static float[] SynthShatterNova()
	{
		float dur = 0.46f;
		int len = Mathf.RoundToInt(dur * SampleRate);
		float[] buf = new float[len];
		uint rng = 0x54A77E20u;
		float hp = 0f;
		float prev = 0f;
		for (int i = 0; i < len; i++)
		{
			float t = i / (float)SampleRate;
			float n = PseudoNoise(ref rng);
			hp = 0.75f * (hp + n - prev);
			prev = n;
			float slam = Mathf.Sin(2f * Mathf.PI * (46f + 130f * Mathf.Exp(-t * 20f)) * t) * Mathf.Exp(-t * 7.5f) * 0.68f;
			float chime = Mathf.Sin(2f * Mathf.PI * 987.77f * t) * Mathf.Exp(-t * 9.0f) * 0.28f;
			buf[i] = SoftClip(slam + chime + hp * Mathf.Exp(-t * 15f) * 0.38f);
		}
		return buf;
	}

	private static float[] SynthCrimsonPulse()
	{
		float dur = 0.22f;
		int len = Mathf.RoundToInt(dur * SampleRate);
		float[] buf = new float[len];
		for (int i = 0; i < len; i++)
		{
			float t = i / (float)SampleRate;
			float att = Mathf.Clamp01(t / 0.008f);
			float env = att * Mathf.Exp(-t * 14f);
			float f = 140f + 220f * Mathf.Exp(-t * 18f);
			buf[i] = SoftClip((Mathf.Sin(2f * Mathf.PI * f * t) * 0.55f + Mathf.Sin(2f * Mathf.PI * f * 2.0f * t) * 0.22f) * env);
		}
		return buf;
	}

	private static float[] SynthSoulNova()
	{
		float dur = 0.45f;
		int len = Mathf.RoundToInt(dur * SampleRate);
		float[] buf = new float[len];
		for (int i = 0; i < len; i++)
		{
			float t = i / (float)SampleRate;
			float att = Mathf.Clamp01(t / 0.006f);
			float env = att * Mathf.Exp(-t * 5.8f);
			float wave = (
				Mathf.Sin(2f * Mathf.PI * 523.25f * t) * 0.45f +
				Mathf.Sin(2f * Mathf.PI * 783.99f * t) * 0.35f +
				Mathf.Sin(2f * Mathf.PI * 1046.5f * t) * 0.24f +
				Mathf.Sin(2f * Mathf.PI * (90f + 140f * Mathf.Exp(-t * 16f)) * t) * 0.48f * Mathf.Exp(-t * 6f)
			) * env;
			buf[i] = SoftClip(wave * 0.72f);
		}
		return buf;
	}
}
