using UnityEngine;
using UnityEngine.UI;

namespace Glasswake
{
    public sealed partial class GlasswakeGame
    {
        private readonly Image[] standards = new Image[2], fountains = new Image[2];
        private void DrawStandards()
        {
            for (int i = 0; i < standards.Length; i++)
            {
                float size = i == 0 ? 91 : 70;
                var image = ui.Box(0, 0, size, size, Color.white);
                image.name = "Road standard";
                image.rectTransform.pivot = Vector2.one * .5f;
                image.rectTransform.anchoredPosition = i == 0 ? new Vector2(85, -173) : new Vector2(1160, -139);
                standards[i] = image;
            }
            AnimateStandards();
        }

        private void AnimateStandards()
        {
            for (int i = 0; i < standards.Length; i++)
                standards[i].sprite = SceneryFrame(0, 8, i);
        }

        private Sprite SceneryFrame(int row, int fps, int offset)
        {
            int frame = ((int)(Time.unscaledTime * fps) + offset * 3) % 8;
            return ui.AtlasFrame("scenery_motion", 8, 2, row, frame);
        }

        private void DrawFountains(RectTransform viewport)
        {
            for(int i=0;i<fountains.Length;i++)
                fountains[i]=ui.Picture("scenery_motion",0,0,32*FieldScale,32*FieldScale,viewport);
        }

        private void AnimateFountains()
        {
            for(int i=0;i<fountains.Length;i++)
            {
                var feet=(new Vector2((i==0?59:69)*12+6,22*12)-fieldOrigin)*FieldScale;
                fountains[i].rectTransform.anchoredPosition=ui.SnapToScreenPixel(
                    new Vector2(feet.x-16*FieldScale,-feet.y+27*FieldScale));
                fountains[i].sprite=SceneryFrame(1, 11, i);
            }
        }
    }
}
