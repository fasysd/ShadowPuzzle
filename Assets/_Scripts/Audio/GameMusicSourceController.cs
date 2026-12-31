using Mono.Cecil;
using UnityEngine;
using Willosuna.EssentialUI;

public class GameMusicSourceController : RandomSfx
{
    private void Start()
    {
        this.Play();
    }

    public override void Play()
    {
        if (variations == null || variations.Length == 0) return;
        // _bag is null when variations was still empty at Awake, and stale when
        // clips are assigned at runtime. Either way it has to be rebuilt before
        // it is indexed.
        if (_bag == null || _bag.Length != variations.Length || _next >= _bag.Length)
            Reshuffle();
        if (_source == null) _source = GetComponent<AudioSource>();
        _source.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
        _source.volume = volume;
        _source.clip = variations[_bag[_next++]];
        _source.Play();
    }
}
