using Star3D;
using Star3D.UI;
using System.Collections.Generic;

namespace TMPro;

[DisallowMultipleComponent]
public partial class TextMeshPro : TMP_Text
{
    private const float K = 10f;

    private protected override Rect Area
    {
        get
        {
            Rect area = base.Area;
            return new Rect(area.x * 10f, area.y * 10f, area.width * 10f, area.height * 10f);
        }
    }

    public int sortingOrder
    {
        get
        {
            return GetComponent<Canvas>().sortingOrder;
        }
        set
        {
            GetComponent<Canvas>().sortingOrder = value;
        }
    }

    public int sortingLayerID
    {
        get
        {
            return GetComponent<Canvas>().sortingLayerID;
        }
        set
        {
            GetComponent<Canvas>().sortingLayerID = value;
        }
    }

    internal override void Added()
    {
        base.Added();
        int layer = gameObject.layer;
        if (GetComponent<Canvas>() == null)
        {
            gameObject.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        }
        gameObject.layer = layer;
        rectTransform.sizeDelta = new Vector2(20f, 5f);
        raycastTarget = false;
    }

    protected override void OnPopulateMesh(VertexHelper h)
    {
        base.OnPopulateMesh(h);
        List<UIVertex> vert = h.vert;
        for (int i = 0; i < vert.Count; i++)
        {
            UIVertex value = vert[i];
            value.position /= 10f;
            vert[i] = value;
        }
    }
}
