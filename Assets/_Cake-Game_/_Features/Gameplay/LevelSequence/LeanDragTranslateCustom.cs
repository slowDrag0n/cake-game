using Lean.Touch;
using UnityEngine;
using UnityEngine.Events;

public class LeanDragTranslateCustom : LeanDragTranslate
{
    public UnityEvent OnTranslate;

    protected override void Update()
    {
        base.Update();

        var fingers = Use.UpdateAndGetFingers(true);
        if(fingers.Count > 0)
            OnTranslate?.Invoke();
    }
}

#if UNITY_EDITOR
namespace Lean.Touch.Editor
{
    using UnityEditor;
    using TARGET = LeanDragTranslateCustom;

    [CanEditMultipleObjects]
    [CustomEditor(typeof(TARGET), true)]
    public class LeanDragTranslateCustom_Editor : LeanDragTranslate_Editor
    {
        protected override void OnInspector()
        {
            base.OnInspector();

            Draw("OnTranslate");
        }
    }
}
#endif
