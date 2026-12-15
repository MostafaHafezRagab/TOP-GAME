using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class IntroLoopMusicPlayer : MonoBehaviour
{
    [SerializeField] AudioClip introClip;
    [SerializeField] AudioClip loopClip;
    [SerializeField] AudioSource introSource;
    [SerializeField] AudioSource loopSource;
    static IntroLoopMusicPlayer instance;

    string levelPath;

    void Awake()
    {
        if (instance && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        levelPath = gameObject.scene.path;
        SceneManager.activeSceneChanged += OnSceneChanged;
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        if (instance != this) return;
        AudioListener.volume = PlayerPrefs.GetFloat("ActMasterVolume", 1f);
        PlayMusic();
    }

    public void PlayMusic()
    {
        if (!introClip || !loopClip || !introSource || !loopSource || introSource == loopSource)
        {
            Debug.LogError("MusicManager needs two clips and two separate sources.", this);
            return;
        }
        StopMusic();
        introSource.clip = introClip;
        loopSource.clip = loopClip;
        introSource.loop = false;
        loopSource.loop = true;
        introSource.spatialBlend = loopSource.spatialBlend = 0f;
        double start = AudioSettings.dspTime + 0.1;
        double boundary = start + (double)introClip.samples / introClip.frequency;
        introSource.PlayScheduled(start);
        loopSource.PlayScheduled(boundary);
    }

    public void StopMusic()
    {
        if (introSource) introSource.Stop();
        if (loopSource) loopSource.Stop();
    }

    // A restart reloads the same level. Keep the loop running only in that level.
    void OnSceneChanged(Scene previous, Scene next)
    {
        if (next.path == levelPath) return;
        StopMusic();
        Destroy(gameObject);
    }

    void OnDestroy()
    {
        SceneManager.activeSceneChanged -= OnSceneChanged;
        if (instance == this) instance = null;
    }
}
