using UnityEngine;
using UnityEngine.UI;

namespace PuffleWild
{
    public class MirrorImage : BaseMeshEffect
    {
        bool mirrored;

        public bool Mirrored
        {
            get => mirrored;
            set
            {
                mirrored = value;
                if (graphic != null) graphic.SetVerticesDirty();
            }
        }

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!mirrored) return;
            Rect r = graphic.rectTransform.rect;
            UIVertex v = default;
            for (int i = 0; i < mesh.currentVertCount; i++)
            {
                mesh.PopulateUIVertex(ref v, i);
                v.position.x = r.xMin + r.xMax - v.position.x;
                mesh.SetUIVertex(v, i);
            }
        }
    }
}
