using UnityEngine;

namespace Game.Runtime
{
    public class DestroyBehaviour : MonoBehaviour
    {
        void Start()
        {
            Destroy(gameObject);
        }
    }
}