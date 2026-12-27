using System;
using System.Collections.Generic;
using System.Linq;

namespace Star3D.Rendering.Universal;

public sealed class ShadowCaster2D : Behaviour
{
    internal static readonly List<ShadowCaster2D> all = new List<ShadowCaster2D>();

    [Show]
    public bool castsShadows { get; set; } = true;

    [Show]
    [Tooltip("The thing itself is dark too")]
    public bool selfShadows { get; set; }

    [Show]
    [Tooltip("Empty takes the outline of the collider or the sprite")]
    public Vector2[] shapePath { get; set; } = Array.Empty<Vector2>();

    internal override void Enter()
    {
        all.Add(this);
    }

    internal override void Leave()
    {
        all.Remove(this);
    }

    public IEnumerable<Vector2[]> Outlines()
    {
        Vector2[] array = shapePath;
        if (array != null && array.Length > 2)
        {
            yield return shapePath;
            yield break;
        }
        PolygonCollider2D pc = GetComponent<PolygonCollider2D>();
        if ((object)pc != null)
        {
            foreach (Vector2[] path in pc.paths)
            {
                yield return path.Select((Vector2 q) => q + pc.offset).ToArray();
            }
            yield break;
        }
        BoxCollider2D component = GetComponent<BoxCollider2D>();
        if ((object)component != null)
        {
            Vector2 vector = component.size / 2f;
            yield return new Vector2[4]
            {
                component.offset + new Vector2(0f - vector.x, 0f - vector.y),
                component.offset + new Vector2(vector.x, 0f - vector.y),
                component.offset + new Vector2(vector.x, vector.y),
                component.offset + new Vector2(0f - vector.x, vector.y)
            };
            yield break;
        }
        CircleCollider2D c = GetComponent<CircleCollider2D>();
        if ((object)c != null)
        {
            yield return (from i in Enumerable.Range(0, 20)
                select c.offset + new Vector2(MathF.Cos((float)i * ((float)Math.PI * 2f) / 20f), MathF.Sin((float)i * ((float)Math.PI * 2f) / 20f)) * c.radius).ToArray();
            yield break;
        }
        Sprite sprite = GetComponent<SpriteRenderer>()?.sprite;
        if ((object)sprite != null && sprite != null)
        {
            foreach (Vector2[] shape in sprite.shapes)
            {
                yield return shape;
            }
        }
        else if ((object)GetComponent<SpriteRenderer>() == null)
        {
            yield return new Vector2[4]
            {
                new Vector2(-0.5f, -0.5f),
                new Vector2(0.5f, -0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(-0.5f, 0.5f)
            };
        }
    }
}

[RequireComponent(typeof(Camera), null, null)]
[DisallowMultipleComponent]
public sealed class PixelPerfectCamera : Behaviour
{
    public enum CropFrame
    {
        None,
        Pillarbox,
        Letterbox,
        Windowbox,
        StretchFill
    }

    public enum GridSnapping
    {
        None,
        PixelSnapping,
        UpscaleRenderTexture
    }

    internal static readonly List<PixelPerfectCamera> all = new List<PixelPerfectCamera>();

    private bool cropped;

    [Show]
    [Min(1f)]
    [Tooltip("The same as Pixels Per Unit of the sprites")]
    public int assetsPPU { get; set; } = 100;

    [Show]
    [Min(1f)]
    public int refResolutionX { get; set; } = 320;

    [Show]
    [Min(1f)]
    public int refResolutionY { get; set; } = 180;

    [Show]
    public CropFrame cropFrame { get; set; }

    [Show]
    public GridSnapping gridSnapping { get; set; }

    public int pixelRatio { get; private set; } = 1;

    internal override void Enter()
    {
        all.Add(this);
    }

    internal override void Leave()
    {
        all.Remove(this);
        Camera component = GetComponent<Camera>();
        if ((object)component != null && cropped)
        {
            component.rect = new Rect(0f, 0f, 1f, 1f);
        }
    }

    public Vector3 RoundToPixel(Vector3 p)
    {
        float num = ((gridSnapping == GridSnapping.UpscaleRenderTexture) ? assetsPPU : (assetsPPU * pixelRatio));
        return new Vector3(MathF.Round(p.x * num) / num, MathF.Round(p.y * num) / num, p.z);
    }

    internal void Fit(Camera c)
    {
        int num = c.targetTexture?.width ?? Screen.width;
        int num2 = c.targetTexture?.height ?? Screen.height;
        pixelRatio = Math.Max(1, Math.Min(num / Math.Max(1, refResolutionX), num2 / Math.Max(1, refResolutionY)));
        CropFrame cropFrame = this.cropFrame;
        bool flag = cropFrame == CropFrame.Pillarbox || cropFrame == CropFrame.Windowbox;
        cropFrame = this.cropFrame;
        bool flag2 = cropFrame == CropFrame.Letterbox || cropFrame == CropFrame.Windowbox;
        if (this.cropFrame == CropFrame.StretchFill)
        {
            float num3 = (float)refResolutionX / (float)refResolutionY;
            float num4 = (float)num / (float)num2;
            float num5 = ((num4 > num3) ? (num3 / num4) : 1f);
            float num6 = ((num4 > num3) ? 1f : (num4 / num3));
            c.rect = new Rect((1f - num5) / 2f, (1f - num6) / 2f, num5, num6);
            cropped = true;
            c.orthographicSize = (float)refResolutionY * 0.5f / (float)assetsPPU;
            return;
        }
        if (flag | flag2)
        {
            float num7 = (flag ? Mathf.Min(1f, (float)refResolutionX * (float)pixelRatio / (float)num) : 1f);
            float num8 = (flag2 ? Mathf.Min(1f, (float)refResolutionY * (float)pixelRatio / (float)num2) : 1f);
            c.rect = new Rect(MathF.Floor((1f - num7) / 2f * (float)num) / (float)num, MathF.Floor((1f - num8) / 2f * (float)num2) / (float)num2, num7, num8);
            cropped = true;
        }
        else if (cropped)
        {
            c.rect = new Rect(0f, 0f, 1f, 1f);
            cropped = false;
        }
        c.orthographicSize = c.pixelRect.height * 0.5f / (float)(pixelRatio * assetsPPU);
    }
}

public sealed class Light2D : Behaviour
{
    public enum LightType
    {
        Parametric,
        Freeform,
        Sprite,
        Point,
        Global
    }

    public enum OverlapOperation
    {
        Additive,
        AlphaBlend
    }

    internal static readonly List<Light2D> all = new List<Light2D>();

    [Show]
    public LightType lightType { get; set; } = LightType.Point;

    [Show]
    public Color color { get; set; } = Color.white;

    [Show]
    [Min(0f)]
    public float intensity { get; set; } = 1f;

    [Show]
    [Min(0f)]
    public float pointLightInnerRadius { get; set; }

    [Show]
    [Min(0f)]
    public float pointLightOuterRadius { get; set; } = 3f;

    [Show]
    [Range(0f, 360f)]
    public float pointLightInnerAngle { get; set; } = 360f;

    [Show]
    [Range(0f, 360f)]
    public float pointLightOuterAngle { get; set; } = 360f;

    [Show]
    [Range(0f, 1f)]
    [Tooltip("How quickly the light gets weaker towards its edge")]
    public float falloffIntensity { get; set; } = 0.5f;

    [Show]
    [Range(3f, 64f)]
    public int shapeLightParametricSides { get; set; } = 5;

    [Show]
    [Min(0f)]
    public float shapeLightParametricRadius { get; set; } = 1f;

    [Show]
    [Min(0f)]
    public float shapeLightFalloffSize { get; set; } = 0.5f;

    [Show]
    public Vector2[] shapePath { get; set; } = new Vector2[4]
    {
        new Vector2(-1f, -1f),
        new Vector2(1f, -1f),
        new Vector2(1f, 1f),
        new Vector2(-1f, 1f)
    };

    [Show]
    public Sprite lightCookieSprite { get; set; }

    [Show]
    public OverlapOperation overlapOperation { get; set; }

    [Show]
    public int lightOrder { get; set; }

    [Show]
    [Tooltip("Empty lights every layer")]
    public int[] targetSortingLayers { get; set; } = Array.Empty<int>();

    [Show]
    public bool shadowsEnabled { get; set; }

    [Show]
    [Range(0f, 1f)]
    public float shadowIntensity { get; set; } = 0.75f;

    [Show]
    [Tooltip("Shows the light itself in the air")]
    public bool volumetricEnabled { get; set; }

    [Show]
    [Range(0f, 1f)]
    public float volumeIntensity { get; set; } = 0.2f;

    public Vector2[] Outline
    {
        get
        {
            if (lightType != LightType.Freeform)
            {
                return Enumerable.Range(0, Math.Max(3, shapeLightParametricSides)).Select((int i) =>
                {
                    float x = (float)i * ((float)Math.PI * 2f) / (float)Math.Max(3, shapeLightParametricSides) + (float)Math.PI / 2f;
                    return new Vector2(MathF.Cos(x), MathF.Sin(x)) * shapeLightParametricRadius;
                }).ToArray();
            }
            return shapePath ?? Array.Empty<Vector2>();
        }
    }

    internal float Reach => lightType switch
    {
        LightType.Point => pointLightOuterRadius, 
        LightType.Sprite => (lightCookieSprite == null) ? 0f : (lightCookieSprite.bounds.extents.magnitude + lightCookieSprite.bounds.center.magnitude), 
        _ => Outline.Select((Vector2 p) => p.magnitude).DefaultIfEmpty(0f).Max() + shapeLightFalloffSize, 
    };

    internal override void Enter()
    {
        all.Add(this);
    }

    internal override void Leave()
    {
        all.Remove(this);
    }
}
