using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace Glasswake
{
    // One textured quad projects the current pose onto the arena's ground plane.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GroundSilhouette : MaskableGraphic
    {
        private Sprite shape;
        private readonly Vector2[] corners = new Vector2[4];
        public override Texture mainTexture => shape ? shape.texture : Texture2D.whiteTexture;

        public void Follow(Image source)
        {
            var sprite=source.sprite;
            if (!sprite) return;
            var image=source.rectTransform;
            var box=image.rect;
            float unit=Mathf.Min(box.width/sprite.rect.width,box.height/sprite.rect.height);
            var size=sprite.rect.size*unit;
            var origin=box.min+Vector2.Scale(box.size-size,image.pivot);
            bool changed=sprite!=shape;
            if(changed && (!shape || shape.texture!=sprite.texture)) SetMaterialDirty();
            shape=sprite;
            for(int i=0;i<4;i++)
            {
                var local=origin+new Vector2(i>=2?size.x:0,i==1 || i==2?size.y:0);
                Vector2 point=rectTransform.InverseTransformPoint(image.TransformPoint(local));
                float above=point.y-rectTransform.rect.yMin;
                var projected=new Vector2(point.x+above*.44f,rectTransform.rect.yMin-above*.16f);
                if((corners[i]-projected).sqrMagnitude>.005f)changed=true;
                corners[i]=projected;
            }
            if(changed)SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (!shape)return;
            var uv=DataUtility.GetOuterUV(shape);
            for(int i=0;i<4;i++)
                vh.AddVert(corners[i],color,new Vector2(i>=2?uv.z:uv.x,i==1 || i==2?uv.w:uv.y));
            vh.AddTriangle(0,2,1);
            vh.AddTriangle(2,0,3);
        }
    }
}
