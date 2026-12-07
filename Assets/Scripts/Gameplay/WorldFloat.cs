using UnityEngine;
namespace EchoesOfTheForgotten.Gameplay
{
    public sealed class WorldFloat : MonoBehaviour
    {
        public float amplitude = .1f, speed = 2;
        Vector3 initial;
        void Awake() { initial = transform.localPosition; }
        void Update() { transform.localPosition = initial + Vector3.up * (Mathf.Sin(Time.time * speed + initial.x) * amplitude); }
    }
}
