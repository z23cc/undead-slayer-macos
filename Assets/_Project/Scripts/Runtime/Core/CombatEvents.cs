using System;
using UnityEngine;

/// <summary>
/// Unity 6 解耦式强类型战斗事件总线（零装箱、零字符串反射、支持 Fast Enter Play Mode 自动清空订阅）：
/// 负责将核心战斗/赐福状态变更广播给音频、VFX 与 HUD 观察者，消除模块间的双向静态紧耦合。
/// </summary>
public static class CombatEvents
{
	public static event Action PerfectDodgeTriggered;

	public static event Action BossBroken;

	public static event Action WeaponSwapped;

	public static event Action AssistCounterTriggered;

	public static event Action<int> ComboRankCrossed;

	public static event Action BoonDraftOpened;

	public static event Action<RogueliteBoons.Rarity> BoonSelected;

	public static event Action<RogueliteBoons.DuoId> DuoUnlocked;

	public static event Action<RogueliteBoons.DuoId> DuoTriggered;

	public static event Action GoldenCounterWarning;

	public static event Action GoldenCounterTriggered;

	public static event Action<int> BossEnraged;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	public static void ResetAllListeners()
	{
		PerfectDodgeTriggered = null;
		BossBroken = null;
		WeaponSwapped = null;
		AssistCounterTriggered = null;
		ComboRankCrossed = null;
		BoonDraftOpened = null;
		BoonSelected = null;
		DuoUnlocked = null;
		DuoTriggered = null;
		GoldenCounterWarning = null;
		GoldenCounterTriggered = null;
		BossEnraged = null;
	}

	public static void RaisePerfectDodge()
	{
		PerfectDodgeTriggered?.Invoke();
	}

	public static void RaiseBossBroken()
	{
		BossBroken?.Invoke();
	}

	public static void RaiseWeaponSwapped()
	{
		WeaponSwapped?.Invoke();
	}

	public static void RaiseAssistCounter()
	{
		AssistCounterTriggered?.Invoke();
	}

	public static void RaiseComboRankCrossed(int comboCount)
	{
		ComboRankCrossed?.Invoke(comboCount);
	}

	public static void RaiseBoonDraftOpened()
	{
		BoonDraftOpened?.Invoke();
	}

	public static void RaiseBoonSelected(RogueliteBoons.Rarity rarity)
	{
		BoonSelected?.Invoke(rarity);
	}

	public static void RaiseDuoUnlocked(RogueliteBoons.DuoId duoId)
	{
		DuoUnlocked?.Invoke(duoId);
	}

	public static void RaiseDuoTriggered(RogueliteBoons.DuoId duoId)
	{
		DuoTriggered?.Invoke(duoId);
	}

	public static void RaiseGoldenCounterWarning()
	{
		GoldenCounterWarning?.Invoke();
	}

	public static void RaiseGoldenCounterTriggered()
	{
		GoldenCounterTriggered?.Invoke();
	}

	public static void RaiseBossEnraged(int bossKind)
	{
		BossEnraged?.Invoke(bossKind);
	}
}
