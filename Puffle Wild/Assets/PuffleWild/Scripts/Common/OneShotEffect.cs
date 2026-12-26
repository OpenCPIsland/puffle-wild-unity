using UnityEngine;

namespace PuffleWild
{
    public class OneShotEffect : MonoBehaviour
    {
        [SerializeField] ClipPlayer player;
        [SerializeField] float seconds;

        float age;

        void Update()
        {
            age += Time.deltaTime;
            if (seconds > 0f ? age >= seconds : player == null || player.IsFinished) Destroy(gameObject);
        }
    }
}
