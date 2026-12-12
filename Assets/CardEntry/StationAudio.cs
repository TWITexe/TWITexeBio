using UnityEngine;

[DisallowMultipleComponent]
public sealed class StationAudio : MonoBehaviour
{
    [Header("Звуки сцены")]
    [SerializeField] AudioClip ambience;
    [SerializeField] AudioClip hover, press, flight, dock, powerOn, cameraApproach;
    [SerializeField] AudioClip codeAccepted, codeRejected;
    [Header("Громкость")]
    [Range(0, 1), SerializeField] float backgroundVolume = .32f;
    [Range(0, 1), SerializeField] float effectsVolume = .65f;

    AudioSource background, effects, movement;

    AudioSource CreateSource(bool loop)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        source.spatialBlend = 0;
        return source;
    }

    void Awake()
    {
        background = CreateSource(true);
        effects = CreateSource(false);
        movement = CreateSource(false);
    }

    void OnEnable()
    {
        background.clip = ambience;
        background.volume = backgroundVolume;
        if (ambience) background.Play();
    }

    void OnDisable()
    {
        background.Stop();
        effects.Stop();
        movement.Stop();
    }

    void Play(AudioClip clip)
    {
        if (isActiveAndEnabled && clip) effects.PlayOneShot(clip, effectsVolume);
    }

    public void Hover() => Play(hover);
    public void Press() => Play(press);
    public void Dock() => Play(dock);
    public void PowerOn() => Play(powerOn);
    public void CameraApproach() => Play(cameraApproach);
    public void CodeAccepted() => Play(codeAccepted);
    public void CodeRejected() => Play(codeRejected);

    public void BeginFlight()
    {
        if (!isActiveAndEnabled || !flight) return;
        movement.clip = flight;
        movement.volume = effectsVolume;
        movement.Play();
    }

    public void EndFlight() => movement.Stop();
}
