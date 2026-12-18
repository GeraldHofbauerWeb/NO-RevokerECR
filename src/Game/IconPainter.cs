using NORevokerECR.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace NORevokerECR.Game
{
    // Seb (1.3.0): the EA-12's icon in the hangar's aircraft list and on the
    // map (both UnitDefinition.mapIcon) is the FS-12's with an ARAD-116 on each
    // wingtip, made exactly left-right symmetric (IconMissiles). The FS-12's
    // texture is not readable, so it is copied through the GPU and painted on
    // each machine; the mod ships no game art. A dedicated server has no
    // graphics and keeps the FS-12's icon. Same approach as the AH-90 mod's
    // pylon stubs, but the FS-12's sprite is the whole 256 x 256 texture with
    // a tight mesh: the copy takes the sprite's rect (its textureRect is only
    // the 182 px wide middle) and keeps a mip chain, as the hangar shows the
    // icon at about a seventh of its size.
    internal static class IconPainter
    {
        internal static void Paint(AircraftDefinition def)
        {
            Sprite source = def.mapIcon;
            if (source == null || source.texture == null)
            {
                Plugin.Log.LogWarning("EA-12 icon: the FS-12 has no map icon, unchanged");
                return;
            }
            if (Application.isBatchMode || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Plugin.Log.LogInfo("EA-12 icon: no graphics (server), the FS-12's icon stays");
                return;
            }
            Texture2D texture = source.texture;
            Rect area = source.rect;
            int size = IconMissiles.IconSize;
            if (area.x != 0 || area.y != 0 || area.width != size || area.height != size || texture.width != size || texture.height != size)
            {
                Plugin.Log.LogWarning($"EA-12 icon: the FS-12's icon is {area} on a {texture.width} x {texture.height} texture, " +
                    $"0.35 had the whole {size} x {size} (game update?), unchanged");
                return;
            }

            Texture2D copy = Copy(texture);
            Color32[] pixels = copy.GetPixels32(0);
            var rgba = new byte[pixels.Length * 4];
            for (int i = 0; i < pixels.Length; i++)
            {
                rgba[4 * i] = pixels[i].r;
                rgba[4 * i + 1] = pixels[i].g;
                rgba[4 * i + 2] = pixels[i].b;
                rgba[4 * i + 3] = pixels[i].a;
            }
            int changed = IconMissiles.Paint(rgba, size, size, out int whitened, out int mirrored);
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32(rgba[4 * i], rgba[4 * i + 1], rgba[4 * i + 2], rgba[4 * i + 3]);
            copy.SetPixels32(pixels, 0);
            copy.Apply(true, false);
            // With DebugDump on, the painted icon goes next to the log to be looked at.
            if (Plugin.DebugDump.Value)
            {
                string file = System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath, "NO-RevokerECR-icon.png");
                System.IO.File.WriteAllBytes(file, copy.EncodeToPNG());
                Plugin.Log.LogInfo("EA-12 icon: written to " + file);
            }
            copy.Apply(false, true);

            Vector2 pivot = new Vector2(source.pivot.x / area.width, source.pivot.y / area.height);
            Sprite sprite = Sprite.Create(copy, new Rect(0, 0, size, size), pivot, source.pixelsPerUnit, 0, SpriteMeshType.FullRect, source.border);
            sprite.name = "mapIcon_" + EcrSpec.JsonKey;
            // Made at runtime and referenced only through the definition:
            // keep them through Resources.UnloadUnusedAssets.
            sprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
            def.mapIcon = sprite;
            Plugin.Log.LogInfo($"EA-12 icon: {source.name} ({size} x {size}, {copy.mipmapCount} mip levels) with an ARAD-116 on each wingtip " +
                $"(shape B2, left half mirrored): {changed} pixels changed, the mirror set {mirrored} on the right, {whitened} made white -> {sprite.name}");
        }

        // A readable copy of the texture with a mip chain: drawn into a
        // temporary render target and read back. The render target follows the
        // project's colour space and the copy is sRGB like the source, so the
        // colours stay.
        private static Texture2D Copy(Texture2D texture)
        {
            RenderTexture target = RenderTexture.GetTemporary(texture.width, texture.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default);
            RenderTexture previous = RenderTexture.active;
            try
            {
                Graphics.Blit(texture, target);
                RenderTexture.active = target;
                var copy = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, true, false)
                {
                    name = "mapIcon_" + EcrSpec.JsonKey,
                    filterMode = texture.filterMode,
                    wrapMode = texture.wrapMode,
                    anisoLevel = texture.anisoLevel,
                    mipMapBias = texture.mipMapBias,
                };
                copy.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0, false);
                copy.hideFlags = HideFlags.DontUnloadUnusedAsset;
                return copy;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
            }
        }
    }
}
