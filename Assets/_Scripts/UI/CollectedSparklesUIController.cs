using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Rendering.DebugUI;

public class CollectedSparklesUIController : MonoBehaviour
{
    [SerializeField] Image _lanternIcon;
    [SerializeField] Image _moonIcon;
    [SerializeField] Image _starIcon;

    [SerializeField] ObjectEventChannelSO _onAnySparkleCollected;
    [SerializeField] ObjectEventChannelSO _onAnySparkleUnCollected;

    private void OnEnable()
    {
        _onAnySparkleCollected.OnEventRaised += HandleOnAnySparkleCollected;
        _onAnySparkleUnCollected.OnEventRaised += HandleOnAnySparkleUnCollected;
    }

    private void OnDisable()
    {
        _onAnySparkleCollected.OnEventRaised -= HandleOnAnySparkleCollected;
        _onAnySparkleUnCollected.OnEventRaised -= HandleOnAnySparkleUnCollected;
    }

    private void HandleOnAnySparkleCollected(object value)
    {
        SparkleController sparkle = value as SparkleController;
        if (sparkle)
        {
            switch (sparkle.Type)
            {
                case SparkleType.Lantern:
                    _lanternIcon.enabled = true; break;
                case SparkleType.Moon:
                    _moonIcon.enabled = true; break;
                case SparkleType.Star:
                    _starIcon.enabled = true; break;
            }
        }
    }

    private void HandleOnAnySparkleUnCollected(object value)
    {
        SparkleController sparkle = value as SparkleController;
        if (sparkle)
        {
            switch (sparkle.Type)
            {
                case SparkleType.Lantern:
                    _lanternIcon.enabled = false; break;
                case SparkleType.Moon:
                    _moonIcon.enabled = false; break;
                case SparkleType.Star:
                    _starIcon.enabled = false; break;
            }
        }
    }
}
