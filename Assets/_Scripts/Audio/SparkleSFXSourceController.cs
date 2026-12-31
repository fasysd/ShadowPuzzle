using UnityEngine;
using Willosuna.EssentialUI;

public class SparkleSFXSourceController : RandomSfx
{
    public static SparkleSFXSourceController Instance;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(this);
    }

    private void OnDestroy()
    {
        if(Instance == this)
        {
            Instance = null;
        }
    }
}
