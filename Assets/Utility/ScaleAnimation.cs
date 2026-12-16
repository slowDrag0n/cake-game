using DG.Tweening;
using UnityEngine;

public class ScaleAnimation : MonoBehaviour
{
    public float scaleFactor = 1.2f;
    public float ScaleUpDuration = 0.5f;
    public float ScaleDownDuration = 0.5f;
    public Ease ScaleUpEase = Ease.Linear;
    public Ease ScaleDownEase = Ease.Linear;

    Sequence seq;
    Vector3 originalScale = Vector3.one;

    private void Awake()
    {
        originalScale = transform.localScale;
    }

    private void OnEnable()
    {
        if(seq != null)
            seq.Kill();

        seq = DOTween.Sequence();

        transform.localScale = originalScale;
        seq.Append(transform.DOScale(originalScale * scaleFactor, ScaleUpDuration).SetEase(ScaleUpEase))
            .Append(transform.DOScale(originalScale, ScaleDownDuration).SetEase(ScaleDownEase))
            .SetLoops(-1);
    }

    private void OnDisable()
    {
        // Also runs when the object is destroyed. The loop never ends by itself, so it has to be stopped here.
        seq.Kill();
        seq = null;
    }
}
