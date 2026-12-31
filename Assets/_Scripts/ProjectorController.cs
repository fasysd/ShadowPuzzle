using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ProjectorController : MonoBehaviour
{
    [SerializeField] ParallelTextureProjector _projector;
    [SerializeField] List<Sprite> _idleClip;
    [SerializeField] List<Sprite> _winClip;
    [SerializeField, Min(0.01f)] float _frameInterval;

    private bool _isPlayingIdleClip = true;
    private Coroutine _coroutineAnimation;

    private void Start()
    {
        PlayIdleClip();
        _coroutineAnimation = StartCoroutine(PlayClip(_idleClip));
    }

    [ContextMenu("Play Idle")]
    public void PlayIdleClip()
    {
        if (_isPlayingIdleClip)
            return;

        if (_coroutineAnimation != null)
            StopCoroutine(_coroutineAnimation);

        _isPlayingIdleClip = true;
        _projector.SetShadowVisible(true);
        _projector.UpdateShadowMap();
        _coroutineAnimation = StartCoroutine(PlayClip(_idleClip));
    }

    [ContextMenu("Play Win")]
    public void PlayWinClip()
    {
        if (!_isPlayingIdleClip)
            return;

        if (_coroutineAnimation != null)
            StopCoroutine(_coroutineAnimation);

        _isPlayingIdleClip = false;
        _projector.SetShadowVisible(false);
        _projector.UpdateShadowMap();
        _coroutineAnimation = StartCoroutine(PlayClip(_winClip));
    }

    private IEnumerator PlayClip(List<Sprite> clip)
    {
        if (clip == null || clip.Count == 0)
            yield break;

        if(clip.Count == 1)
            _projector.sourceSprite = clip[0];

        WaitForSeconds wait = new WaitForSeconds(_frameInterval);
        int currentFrame = 0;

        while (true)
        {
            _projector.sourceSprite = clip[currentFrame];
            currentFrame++;
            if (currentFrame >= clip.Count)
                currentFrame = 0;
            yield return wait;
        }
    }
}
