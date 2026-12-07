using UnityEngine;
namespace EchoesOfTheForgotten.Gameplay
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class DriftingStone : MonoBehaviour
    {
        public float distance=.7f,rate=1.5f;
        Vector2 start;Rigidbody2D rb;
        void Awake(){rb=GetComponent<Rigidbody2D>();rb.bodyType=RigidbodyType2D.Kinematic;start=rb.position;}
        void FixedUpdate(){rb.MovePosition(start+Vector2.right*Mathf.Sin(Time.fixedTime*rate)*distance);}
    }
}
