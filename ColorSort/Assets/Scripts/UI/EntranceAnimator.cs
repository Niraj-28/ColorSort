using System.Collections;
using UnityEngine;

namespace ColorSortMaster.UI
{
    /// <summary>Staggered pop-in for the direct children of this object (menus, cards, rows).</summary>
    public class EntranceAnimator : MonoBehaviour
    {
        public float delay = 0f;
        public float stagger = 0.055f;
        public float duration = 0.34f;
        public int maxAnimated = 20;

        private void OnEnable()
        {
            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            yield return null; // let layout settle before animating
            yield return UITween.StaggerChildren(transform, this, delay, stagger, duration, maxAnimated);
        }
    }
}
