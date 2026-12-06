using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 封印之洞（无尽模式）本地排行榜管理器：
/// 离线模式下自动整合玩家历史最高击杀记录与 29 位三国名将基准战绩，按分数降序生成前 30 名榜单并高亮当前玩家排名。
/// </summary>
public class RankingManager : MonoBehaviour
{
	private const int MAXRANKING = 30;

	public Texture2D[] userimg = new Texture2D[30];

	public int[] userpoint = new int[30];

	public string[] username = new string[30];

	public int mypoint;

	public int mygrade;

	public bool loadfinish;

	private static readonly string[] RivalNamesEn = new string[29]
	{
		"Lu Bu", "Guan Yu", "Zhao Yun", "Zhang Fei", "Ma Chao",
		"Dian Wei", "Xu Chu", "Cao Cao", "Sun Ce", "Zhou Yu",
		"Xiahou Yuan", "Zhang Liao", "Gan Ning", "Taishi Ci", "Huang Zhong",
		"Wei Yan", "Diao Chan", "Sima Yi", "Zhuge Liang", "Lu Xun",
		"Pang De", "Xu Huang", "Zhang He", "Cao Ren", "Jiang Wei",
		"Deng Ai", "Yan Liang", "Wen Chou", "Hua Xiong"
	};

	private static readonly string[] RivalNamesZh = new string[29]
	{
		"吕布", "关羽", "赵云", "张飞", "马超",
		"典韦", "许褚", "曹操", "孙策", "周瑜",
		"夏侯渊", "张辽", "甘宁", "太史慈", "黄忠",
		"魏延", "貂蝉", "司马懿", "诸葛亮", "陆逊",
		"庞德", "徐晃", "张郃", "曹仁", "姜维",
		"邓艾", "颜良", "文丑", "华雄"
	};

	private static readonly int[] RivalScores = new int[29]
	{
		320, 285, 260, 240, 220,
		205, 190, 178, 165, 152,
		140, 128, 118, 108, 98,
		90, 82, 74, 66, 58,
		52, 46, 40, 35, 30,
		25, 20, 15, 10
	};

	private struct RankEntry
	{
		public string name;
		public int score;
		public bool isPlayer;
	}

	private void Awake()
	{
		RefreshLocalRanking();
	}

	private void OnEnable()
	{
		RefreshLocalRanking();
	}

	/// <summary>
	/// 同步玩家最新与历史最高封印之洞击杀数，与预设三国名将战绩合并排序后刷新 30 名榜单。
	/// </summary>
	public void RefreshLocalRanking()
	{
		int latestScore = Crypto.Load_int_key("score_cave");
		int bestScore = Crypto.Load_int_key("score_cave_best");
		if (latestScore > bestScore)
		{
			bestScore = latestScore;
			Crypto.Save_int_key("score_cave_best", bestScore);
		}
		mypoint = bestScore;

		int lang = PlayerPrefs.GetInt("language");
		string[] names = (lang == 1) ? RivalNamesZh : RivalNamesEn;
		string playerLabel = (lang == 1) ? "夏侯惇 (我)" : "Xiahou Dun (Me)";

		List<RankEntry> entries = new List<RankEntry>(MAXRANKING);
		for (int i = 0; i < RivalScores.Length; i++)
		{
			entries.Add(new RankEntry { name = names[i], score = RivalScores[i], isPlayer = false });
		}
		entries.Add(new RankEntry { name = playerLabel, score = mypoint, isPlayer = true });
		entries.Sort((a, b) =>
		{
			int cmp = b.score.CompareTo(a.score);
			if (cmp != 0)
			{
				return cmp;
			}
			// 同分时玩家优先排在前位
			return a.isPlayer == b.isPlayer ? 0 : (a.isPlayer ? -1 : 1);
		});

		mygrade = MAXRANKING;
		for (int i = 0; i < MAXRANKING && i < entries.Count; i++)
		{
			username[i] = entries[i].name;
			userpoint[i] = entries[i].score;
			if (entries[i].isPlayer)
			{
				mygrade = i + 1;
			}
		}
		loadfinish = true;
	}
}
