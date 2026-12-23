using System.Collections;
using ColorSortMaster.Core;
using UnityEngine;

namespace ColorSortMaster.UI
{
    public class SplashUI : MonoBehaviour
    {
        [SerializeField] private float _splashDuration = 0.95f;

        private IEnumerator Start()
        {
            GameManager.Instance?.SetState(GameState.Splash);
            yield return new WaitForSeconds(_splashDuration);
            GameManager.Instance?.SetState(GameState.Home);
            SceneLoader.LoadHome();
        }
    }
}
