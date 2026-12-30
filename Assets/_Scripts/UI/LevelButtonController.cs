using UnityEngine;

public class LevelButtonController : MonoBehaviour
{
    [SerializeField] int _levelID;
    [SerializeField] Transform _lantern;
    [SerializeField] Transform _moon;
    [SerializeField] Transform _star;

    private Coroutine _coroutineAnimation;
    private Animator _animator;

    private void Awake()
    {
        _animator = this.GetComponent<Animator>();
    }

    public void PlayIdle()
    {
        _animator?.SetBool("IsHover", false);
    }

    public void PlayHover()
    {
        _animator?.SetBool("IsHover", true);
    }
}
