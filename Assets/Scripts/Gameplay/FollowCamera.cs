using UnityEngine;
namespace EchoesOfTheForgotten.Gameplay
{
    public sealed class FollowCamera : MonoBehaviour
    {
        public Transform target;
        public Transform backdrop;
        public float smoothTime = .16f;
        public float minX=0, maxX=43, minY=2.7f, maxY=2.7f;
        Vector3 velocity, trackingPosition;
        float amplitude, shakeEnd, shakeDuration;
        void OnEnable(){trackingPosition=transform.position;HitFeel.Attach(this);}
        void OnDisable(){HitFeel.Detach(this);}
        public void Shake(float strength,float seconds)
        {
            float remaining=Mathf.Max(0,shakeEnd-Time.unscaledTime);
            float residual=shakeDuration>0?amplitude*Mathf.Clamp01(remaining/shakeDuration):0;
            amplitude=Mathf.Max(residual,strength);
            shakeDuration=Mathf.Max(remaining,seconds);
            shakeEnd=Time.unscaledTime+shakeDuration;
        }
        Vector3 Destination => new Vector3(Mathf.Clamp(target.position.x + 2f, minX, maxX),
            Mathf.Clamp(target.position.y + 1.8f, minY, maxY), -10f);
        public void Snap() { if (target != null) { amplitude=0;trackingPosition=Destination;transform.position = trackingPosition; velocity = Vector3.zero; Backdrop(); } }
        void LateUpdate()
        {
            HitFeel.Tick();
            if (target == null) return;
            trackingPosition=Vector3.SmoothDamp(trackingPosition,Destination,ref velocity,smoothTime);
            float now=Time.unscaledTime;
            float strength=shakeDuration>0?amplitude*Mathf.Clamp01((shakeEnd-now)/shakeDuration):0;
            if(GameSession.Instance==null || !GameSession.Instance.Playing)strength=0;
            var offset=new Vector3(Mathf.Sin(now*89),Mathf.Sin(now*109)*.65f,0)*strength;
            transform.position=trackingPosition+offset;
            Backdrop();
        }
        void Backdrop()
        {
            if (backdrop == null) return;
            var camera = GetComponent<Camera>();
            var renderer = backdrop.GetComponent<SpriteRenderer>();
            if (camera == null || renderer == null || renderer.sprite == null) return;

            var bounds = renderer.sprite.bounds;
            float halfViewHeight = camera.orthographicSize;
            float halfViewWidth = halfViewHeight * camera.aspect;
            const float bleed = .35f;
            float travel = Mathf.Min(2f, halfViewWidth * .16f);
            float scale = Mathf.Max(
                2f * (halfViewWidth + bleed + travel) / bounds.size.x,
                2f * (halfViewHeight + bleed) / bounds.size.y);
            backdrop.localScale = new Vector3(scale, scale, 1);

            float progress = Mathf.InverseLerp(minX, maxX, trackingPosition.x);
            float preferredX = trackingPosition.x + Mathf.Lerp(travel, -travel, progress);
            // Clamp against the rendered camera position, including hit shake.
            float spareX = Mathf.Max(0f, bounds.extents.x * scale - halfViewWidth - bleed);
            float spareY = Mathf.Max(0f, bounds.extents.y * scale - halfViewHeight - bleed);
            var view = transform.position;
            float centerX = view.x + Mathf.Clamp(preferredX - view.x, -spareX, spareX);
            float centerY = view.y + Mathf.Clamp(trackingPosition.y - view.y, -spareY, spareY);
            backdrop.position = new Vector3(centerX - bounds.center.x * scale,
                centerY - bounds.center.y * scale, 5f);
        }
    }
}
