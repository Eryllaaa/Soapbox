using UnityEngine;

namespace Soapbox.Builder.Painting
{
    /// <summary>
    /// Holds a per-renderer paintable texture. The first time it is painted it clones the
    /// renderer's material, binds a writable <see cref="Texture2D"/> as the base map (seeded
    /// with the part's current colour) and then stamps brush dabs into it. Lives on the mesh
    /// GameObject; created on demand by <see cref="TexturePainter"/>.
    /// </summary>
    public sealed class PaintSurface : MonoBehaviour
    {
        [SerializeField] private int _resolution = 256;

        private Texture2D _tex;
        private Material _mat;

        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        private static readonly int MainTex = Shader.PropertyToID("_MainTex");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private void EnsureInit()
        {
            if (_tex != null) return;

            Renderer r = GetComponent<Renderer>();
            int size = Mathf.Max(32, _resolution);
            _tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };

            // Seed the texture with the part's current base colour so it doesn't start black.
            Color fill = Color.white;
            Material src = r.sharedMaterial;
            if (src != null && src.HasProperty(BaseColor)) fill = src.GetColor(BaseColor);
            else if (src != null && src.HasProperty(ColorId)) fill = src.GetColor(ColorId);

            var px = new Color32[size * size];
            Color32 f = fill;
            for (int i = 0; i < px.Length; i++) px[i] = f;
            _tex.SetPixels32(px);
            _tex.Apply(false);

            _mat = new Material(r.sharedMaterial);
            if (_mat.HasProperty(BaseMap)) _mat.SetTexture(BaseMap, _tex);
            if (_mat.HasProperty(MainTex)) _mat.SetTexture(MainTex, _tex);
            // Force the tint to white so the painted texture shows through unmodified.
            if (_mat.HasProperty(BaseColor)) _mat.SetColor(BaseColor, Color.white);
            if (_mat.HasProperty(ColorId)) _mat.SetColor(ColorId, Color.white);
            r.material = _mat;
        }

        /// <summary>Stamps a filled circular brush dab of <paramref name="color"/> at the given UV.</summary>
        public void Stamp(Vector2 uv, Color color, int radiusPx)
        {
            EnsureInit();

            int size = _tex.width;
            int cx = Mathf.RoundToInt(uv.x * size);
            int cy = Mathf.RoundToInt(uv.y * size);
            int r2 = radiusPx * radiusPx;

            for (int y = -radiusPx; y <= radiusPx; y++)
            {
                int py = cy + y;
                if (py < 0 || py >= size) continue;
                for (int x = -radiusPx; x <= radiusPx; x++)
                {
                    if (x * x + y * y > r2) continue;
                    int pxx = cx + x;
                    if (pxx < 0 || pxx >= size) continue;
                    _tex.SetPixel(pxx, py, color);
                }
            }
            _tex.Apply(false);
        }
    }
}
