using UnityEngine;

namespace ColorSortMaster.UI
{
    /// <summary>Rotating badge / spinner.</summary>
    public class SpinLoop : MonoBehaviour
    {
        public float degreesPerSecond = 40f;

        private void Update()
        {
            transform.Rotate(0f, 0f, -degreesPerSecond * Time.unscaledDeltaTime);
        }
    }
}
