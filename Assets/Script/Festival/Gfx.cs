using System.Collections.Generic;
using UnityEngine;

namespace ClaudeStrife.FestivalSkin
{
    /// <summary>
    /// The Festival skin's pictures. In the iOS port they are raw image files kept as
    /// Resources/FestivalSkin/&lt;name&gt;.bytes and decoded here (the mod embedded them in its DLL).
    /// </summary>
    internal static class Gfx
    {
        private static readonly Dictionary<string, Texture2D> Textures = new();
        private static readonly Dictionary<string, Sprite> Sprites = new();
        private static int _builtIn;
        private static int _missing;

        public static string Report => _builtIn + " built in" + (_missing > 0 ? ", " + _missing + " MISSING" : "");

        public static Texture2D Texture(string name)
        {
            if (Textures.TryGetValue(name, out var cached) && cached != null)
            {
                return cached;
            }

            Texture2D texture = null;
            var asset = Resources.Load<TextAsset>("FestivalSkin/" + name);
            if (asset != null)
            {
                texture = new Texture2D(2, 2, TextureFormat.RGBA32, true);
                if (!texture.LoadImage(asset.bytes, true))
                {
                    Object.Destroy(texture);
                    texture = null;
                }
                Resources.UnloadAsset(asset);
            }

            if (texture == null)
            {
                _missing++;
                if (_missing <= 3)
                {
                    Plugin.Log.LogWarning("Picture \"" + name + "\" is missing - a plain shape is shown instead.");
                }
                texture = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                var white = new Color32[16];
                for (int i = 0; i < white.Length; i++)
                {
                    white[i] = new Color32(255, 255, 255, 255);
                }
                texture.SetPixels32(white);
                texture.Apply(false, true);
            }
            else
            {
                _builtIn++;
            }

            texture.name = "Festival " + name;
            texture.hideFlags = HideFlags.HideAndDontSave;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Trilinear;
            texture.anisoLevel = 1;
            Textures[name] = texture;
            return texture;
        }

        public static Sprite Get(string name, float border = 0f)
        {
            string key = name + "|" + border.ToString("0.#");
            if (Sprites.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            var texture = Texture(name);
            float edge = Mathf.Max(0f, Mathf.Min(border, texture.width / 2f - 1f, texture.height / 2f - 1f));
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect, new Vector4(edge, edge, edge, edge));
            sprite.name = "Festival " + name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            Sprites[key] = sprite;
            return sprite;
        }
    }
}
