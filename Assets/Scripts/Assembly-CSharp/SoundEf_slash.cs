using UnityEngine;

/// <summary>
/// 战斗打击与格挡音效播放器：根据打击类型播放破防、格挡、随机斩击、重击、突刺或分裂音效，并对普通斩击施加 0.05 秒节流避免重叠爆音。
/// </summary>
public class SoundEf_slash : MonoBehaviour
{
	private float delay;

	private AudioSource myaudio;

	public AudioClip thrust;

	public AudioClip smash;

	public AudioClip[] slash = new AudioClip[2];

	public AudioClip block;

	public AudioClip block_break;

	public AudioClip split;

	private int rndsound;

	private void Awake()
	{
		myaudio = base.GetComponent<AudioSource>();
	}

	/// <summary>
	/// 按打击类型播放对应音效：-1=破防，0=格挡，1=随机两段斩击（受 0.05s 冷却限制），2=重击，3=突刺，4=分裂。
	/// </summary>
	public void SoundOn(int soundkind)
	{
		switch (soundkind)
		{
		case 4:
			myaudio.PlayOneShot(split);
			break;
		case 3:
			myaudio.clip = thrust;
			myaudio.Play();
			break;
		case 2:
			myaudio.PlayOneShot(smash);
			break;
		case 1:
			if (delay <= 0f)
			{
				rndsound = Random.Range(0, 2);
				myaudio.clip = slash[rndsound];
				myaudio.Play();
			}
			break;
		case 0:
			myaudio.clip = block;
			myaudio.Play();
			break;
		case -1:
			myaudio.PlayOneShot(block_break);
			break;
		}
		delay = 0.05f;
	}

	private void Update()
	{
		if (delay > 0f)
		{
			delay -= Time.deltaTime;
		}
	}
}
