using System;
using UnityEngine;

// Muzyka w tle. Leży na obiekcie w scenie Title, a utwór, głośność i pętlę ustawia się w AudioSource.
[RequireComponent(typeof(AudioSource))]
public class MusicPlayer : MonoBehaviour
{
	private const string MutedKey = "MusicMuted";

	public static MusicPlayer Instance { get; private set; }

	public static event Action Changed;

	public bool Muted { get; private set; }

	private AudioSource source;

	// Zostaje między scenami, więc muzyka leci cały czas. Jak wracamy do Title i jest już jeden odtwarzacz, drugi się usuwa.
	void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Destroy(gameObject);
			return;
		}

		Instance = this;
		DontDestroyOnLoad(gameObject);

		source = GetComponent<AudioSource>();
		Muted = PlayerPrefs.GetInt(MutedKey, 0) == 1;
		source.mute = Muted;
	}

	// Wycisz/włącz muzykę i zapamiętaj to.
	// Głośnik dostaje info, żeby zmienić ikonkę.
	public void ToggleMute()
	{
		Muted = !Muted;
		source.mute = Muted;

		if (Muted) PlayerPrefs.SetInt(MutedKey, 1);
		else PlayerPrefs.SetInt(MutedKey, 0);
		PlayerPrefs.Save();

		if (Changed != null) Changed();
	}
}
