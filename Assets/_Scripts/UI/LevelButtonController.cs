using UnityEngine;

public class LevelButtonController : MonoBehaviour
{
    [SerializeField] int _levelID;
    [SerializeField] Transform _lantern;
    [SerializeField] Transform _moon;
    [SerializeField] Transform _star;

    private Coroutine _coroutineAnimation;
    private Animator _animator;
    private LevelSaveData _levelData;

    private void Awake()
    {
        _animator = this.GetComponent<Animator>();
        _levelData = SaveManager.GetLevel(_levelID);
        if(_levelData == null && _levelID == 1)
        {
            _levelData = new LevelSaveData() { levelID = 1 };
            SaveManager.SetLevel(_levelData);
        }
        if(_levelData != null)
        {
            if (!_levelData.lanternCollected)
                _lantern.gameObject.SetActive(false);
            if (!_levelData.moonCollected)
                _moon.gameObject.SetActive(false);
            if (!_levelData.starCollected)
                _star.gameObject.SetActive(false);
        }
        else
        {
            this.gameObject.SetActive(false);
        }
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
