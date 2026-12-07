using System;
using System.Collections.Generic;
using UnityEngine;

namespace EchoesOfTheForgotten.Gameplay
{
    // The atlas origin is top-left; Sprite.Create expects the bottom-left.
    public sealed class SpellEffect : MonoBehaviour
    {
        [Serializable] sealed class Atlas
        {
            public string name;
            public int width, height, columns, count, visibleWidth, fps;
            public float pivotX, pivotY;
            [NonSerialized] public Sprite[] sprites;
        }
        [Serializable] sealed class Catalog { public Atlas[] entries; }

        static Dictionary<string,Atlas> atlases;
        SpriteRenderer artwork;
        Sprite[] frames;
        float elapsed, duration;
        bool loop, soften;
        int frameRate;
        float size;

        static Atlas LoadAtlas(string name)
        {
            if (atlases == null)
            {
                atlases = new Dictionary<string,Atlas>();
                var catalog = Resources.Load<TextAsset>("MageFX/catalog");
                if (catalog != null)
                    foreach (var entry in JsonUtility.FromJson<Catalog>(catalog.text).entries)
                        atlases.Add(entry.name, entry);
            }
            if (!atlases.TryGetValue(name, out var atlas)) return null;
            if (atlas.sprites != null) return atlas;
            var sheet = Resources.Load<Texture2D>("MageFX/" + name);
            if (sheet == null) return null;
            atlas.sprites = new Sprite[atlas.count];
            for (int i=0; i<atlas.count; i++)
            {
                int x = i % atlas.columns * atlas.width;
                int y = sheet.height - (1 + i / atlas.columns) * atlas.height;
                var rect = new Rect(x,y,atlas.width,atlas.height);
                atlas.sprites[i] = Sprite.Create(sheet,rect,new Vector2(atlas.pivotX,atlas.pivotY),atlas.visibleWidth,0,SpriteMeshType.FullRect);
            }
            return atlas;
        }

        public static void Play(string name,Vector3 position,float width,float seconds,Transform follow=null,bool loop=false,bool mirror=false,float angle=0)
        {
            var atlas=LoadAtlas(name);
            if (atlas==null || seconds<=0) return;
            var go=new GameObject(name);
            go.transform.position=position;
            if (follow!=null) go.transform.SetParent(follow,true);
            go.transform.localRotation=Quaternion.Euler(0,0,angle);
            go.transform.localScale=Vector3.one*width;
            var effect=go.AddComponent<SpellEffect>();
            effect.frames=atlas.sprites;
            effect.duration=seconds;
            effect.loop=loop;
            effect.frameRate=atlas.fps>0?atlas.fps:14;
            effect.soften=atlas.fps>0;
            effect.size=width;
            effect.artwork=go.AddComponent<SpriteRenderer>();
            var material=GameSession.Instance?.Combat?.ink;
            if(material!=null) effect.artwork.sharedMaterial=material;
            effect.artwork.sortingOrder=18;
            effect.artwork.flipX=mirror;
            effect.artwork.sprite=effect.frames[0];
            if(effect.soften)go.transform.localScale=Vector3.one*(width*.90f);
        }

        void Update()
        {
            var session=GameSession.Instance;
            if (session==null || session.Busy) { Destroy(gameObject); return; }
            if (!session.Playing) return;
            elapsed+=Time.deltaTime;
            if (elapsed>=duration) { Destroy(gameObject); return; }
            int index=(int)(elapsed*frameRate);
            if(loop)index%=frames.Length;
            else if(!soften)index=(int)(elapsed/duration*frames.Length);
            if(soften)
            {
                transform.localScale=Vector3.one*(size*Mathf.Lerp(.90f,1,Mathf.Clamp01(elapsed/.065f)));
                float alpha=Mathf.Clamp01((duration-elapsed)/Mathf.Min(.13f,duration*.20f));
                artwork.color=new Color(1,1,1,alpha);
            }
            artwork.sprite=frames[Mathf.Clamp(index,0,frames.Length-1)];
        }
    }
}
