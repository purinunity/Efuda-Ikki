using UnityEngine;
using UnityEngine.UI;

/// <summary>Crop only the white margins of the temporary defeat artwork inside the portrait.</summary>
[RequireComponent(typeof(Image))]
public sealed class DefeatArtZoom : BaseMeshEffect
{
    private float zoom = 1f;

    public void SetZoom(float value)
    {
        if (zoom == value) return;
        zoom = value;
        graphic.SetVerticesDirty();
    }

    public override void ModifyMesh(VertexHelper vertices)
    {
        if (!IsActive() || zoom <= 1f || vertices.currentVertCount != 4) return;
        UIVertex vertex = default;
        vertices.PopulateUIVertex(ref vertex, 0);
        Vector4 first = vertex.uv0;
        vertices.PopulateUIVertex(ref vertex, 2);
        Vector4 center = (first + vertex.uv0) * 0.5f;
        for (int i = 0; i < 4; i++)
        {
            vertices.PopulateUIVertex(ref vertex, i);
            vertex.uv0 = center + (vertex.uv0 - center) / zoom;
            vertices.SetUIVertex(vertex, i);
        }
    }
}
