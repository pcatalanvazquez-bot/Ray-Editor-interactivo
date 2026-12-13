using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Tipos de efecto de sonido del editor.</summary>
public enum SfxType
{
    ButtonClick,
    ToolSelected,
    Cancel,
    Select,
    Place,
    Drop,
    RotateTick,
    Delete
}

/// <summary>Asocia un tipo de sonido con su clip.</summary>
[Serializable]
public class SfxEntry
{
    public SfxType type;
    public AudioClip clip;
    [Range(0f, 1f)] public float volume = 1f;
}

/// <summary>
/// Reproduce los efectos de sonido. Uso desde cualquier script: AudioManager.Play(SfxType.Place);
/// </summary>
[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(AudioSource))]
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private SfxEntry[] entries;
    [SerializeField, Range(0f, 0.3f)] private float pitchVariation = 0.05f;

    private readonly Dictionary<SfxType, SfxEntry> lookup = new Dictionary<SfxType, SfxEntry>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (sfxSource == null) sfxSource = GetComponent<AudioSource>();

        foreach (SfxEntry entry in entries)
        {
            if (entry.clip != null) lookup[entry.type] = entry;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>Reproduce un efecto de sonido (no hace nada si no hay AudioManager o clip).</summary>
    /// <param name="type">Tipo de sonido.</param>
    public static void Play(SfxType type)
    {
        if (Instance != null) Instance.PlayInternal(type);
    }

    private void PlayInternal(SfxType type)
    {
        if (!lookup.TryGetValue(type, out SfxEntry entry)) return;

        sfxSource.pitch = 1f + UnityEngine.Random.Range(-pitchVariation, pitchVariation);
        sfxSource.PlayOneShot(entry.clip, entry.volume);
    }
}
