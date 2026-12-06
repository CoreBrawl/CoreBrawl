using System;
using UnityEngine;

namespace CoreBrawl
{
    // Uses Aseprite's exported frame rectangles and timings, so re-exporting keeps the game in sync.
    public sealed class WarriorSprite
    {
        [Serializable] public class Sheet { public Frame[] frames; public Meta meta; }
        [Serializable] public class Frame { public Bounds frame; public int duration; }
        [Serializable] public class Bounds { public int x, y, w, h; }
        [Serializable] public class Meta { public Tag[] frameTags; }
        [Serializable] public class Tag { public string name; public int from, to; }

        readonly Texture2D texture;
        readonly Sheet sheet;
        public bool IsValid => texture != null && sheet?.frames?.Length == 24 && sheet.meta?.frameTags?.Length == 7;

        public WarriorSprite(string resourcePath = "TrainingInk/Sprite_InkWarrior")
        {
            texture = Resources.Load<Texture2D>(resourcePath);
            var data = Resources.Load<TextAsset>(resourcePath);
            if (data != null) sheet = JsonUtility.FromJson<Sheet>(data.text);
        }

        public Sprite CreatePortrait()
        {
            if (!IsValid) return null;
            var frame = sheet.frames[0].frame;
            return Sprite.Create(texture,new Rect(frame.x,texture.height-frame.y-frame.h,frame.w,frame.h),
                new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
        }

        public int FrameAt(string animation, float elapsed, bool loop)
        {
            if (!IsValid) return 0;
            Tag selected = sheet.meta.frameTags[0];
            foreach (var tag in sheet.meta.frameTags) if (tag.name == animation) { selected = tag; break; }
            float duration = 0;
            for (int i = selected.from; i <= selected.to; i++) duration += sheet.frames[i].duration / 1000f;
            elapsed = loop ? Mathf.Repeat(elapsed, duration) : Mathf.Max(0, elapsed);
            for (int i = selected.from; i <= selected.to; i++)
            {
                elapsed -= sheet.frames[i].duration / 1000f;
                if (elapsed < .00001f) return i;
            }
            return selected.to;
        }

        public string Animation(Fighter fighter)
        {
            if (fighter.action == ArenaSimulation.DodgeAction || fighter.action == ArenaSimulation.RushAction) return "DashSlash";
            if (fighter.action == ArenaSimulation.SlashAction || fighter.action == ArenaSimulation.UltimateAction) return "Slash";
            if (fighter.stun > 0) return "Hurt";
            if (!fighter.grounded) return fighter.vy > 0 ? "Jump" : "Fall";
            return Mathf.Abs(fighter.vx) > .4f ? "Run" : "Idle";
        }

        public void Draw(float x, float feet, float size, int face, string animation, float elapsed, Color tint, Texture silhouette = null, int frameOverride = -1)
        {
            if (!IsValid) return;
            int index = frameOverride>=0?frameOverride:FrameAt(animation, elapsed, animation == "Run" || animation == "Idle");
            var frame = sheet.frames[index].frame;
            var uv = new Rect(frame.x / (float)texture.width, 1 - (frame.y + frame.h) / (float)texture.height,
                frame.w / (float)texture.width, frame.h / (float)texture.height);
            if (face < 0) { uv.x += uv.width; uv.width = -uv.width; }
            var oldColor = GUI.color;
            GUI.color = tint;
            GUI.DrawTextureWithTexCoords(new Rect(x - size * .5f, feet - size * .9f, size, size), silhouette != null ? silhouette : texture, uv, true);
            GUI.color = oldColor;
        }
    }
}
