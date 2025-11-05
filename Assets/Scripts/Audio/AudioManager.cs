using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;
    
    [Header("Audio Sources")]
    public AudioSource musicSource;
    public AudioSource sfxSource;
    
    [Header("Music Tracks")]
    public AudioClip menuMusic;
    public AudioClip dungeonMusic;
    public AudioClip bossMusic;
    
    [Header("Sound Effects")]
    public AudioClip playerAttack;
    public AudioClip playerHurt;
    public AudioClip enemyHurt;
    public AudioClip levelUp;
    public AudioClip lootPickup;
    public AudioClip spellCast;
    
    [Header("Settings")]
    public float musicVolume = 0.7f;
    public float sfxVolume = 0.8f;
    
    void Awake()
    {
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
    
    void Start()
    {
        musicSource.volume = musicVolume;
        sfxSource.volume = sfxVolume;
        
        PlayMusic(dungeonMusic);
    }
    
    public void PlayMusic(AudioClip clip)
    {
        if (musicSource.clip != clip)
        {
            musicSource.clip = clip;
            musicSource.Play();
        }
    }
    
    public void PlaySFX(AudioClip clip)
    {
        if (clip != null)
        {
            sfxSource.PlayOneShot(clip);
        }
    }
    
    public void SetMusicVolume(float volume)
    {
        musicVolume = Mathf.Clamp01(volume);
        musicSource.volume = musicVolume;
    }
    
    public void SetSFXVolume(float volume)
    {
        sfxVolume = Mathf.Clamp01(volume);
        sfxSource.volume = sfxVolume;
    }
    
    // Convenience methods for common sounds
    public void PlayPlayerAttack() => PlaySFX(playerAttack);
    public void PlayPlayerHurt() => PlaySFX(playerHurt);
    public void PlayEnemyHurt() => PlaySFX(enemyHurt);
    public void PlayLevelUp() => PlaySFX(levelUp);
    public void PlayLootPickup() => PlaySFX(lootPickup);
    public void PlaySpellCast() => PlaySFX(spellCast);
}