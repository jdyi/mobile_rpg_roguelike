using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Glasswake
{
    public sealed partial class GlasswakeGame
    {
        private sealed class ArenaPot
        {
            public Vector2 Feet;
            public Image Body, Flash;
            public readonly Image[] Chips = new Image[6];
            public int Damage;
            public bool Settled;
            public float BrokenAt;
        }

        private readonly List<ArenaPot> arenaPots = new();
        private readonly Sprite[,] kilnFrames = new Sprite[5,8];
        private Image spellFlight, spellShadow;
        private readonly Image[] standards = new Image[2], fountains = new Image[2];
        private Vector2 castOrigin, castDestination;
        private bool travellingSpell;

        private void LoadKilnFrames()
        {
            if (kilnFrames[0,0] == null)
                for (int row=0; row<5; row++)
                for (int frame=0; frame<8; frame++)
                    kilnFrames[row,frame]=ui.AtlasFrame("kiln_motion",8,5,row,frame);
        }

        private void DrawKilnScenery(bool crowded)
        {
            LoadKilnFrames();
            for(int i=0;i<standards.Length;i++)
            {
                standards[i]=KilnImage("Road standard",i==0?91:70);
                standards[i].rectTransform.anchoredPosition=new Vector2(i==0?85:1160,i==0?-173:-139);
            }
            arenaPots.Clear();
            AddArenaPot(ManualEncounter ? new Vector2(246,-418) :
                crowded ? new Vector2(76,-305) : new Vector2(110,-354));
            AddArenaPot(new Vector2(777,-333));
            if (crowded) AddArenaPot(new Vector2(563,-433));
        }

        private void DrawFountains(RectTransform viewport)
        {
            LoadKilnFrames();
            for(int i=0;i<fountains.Length;i++)
                fountains[i]=ui.Picture("kiln_motion",0,0,32*FieldScale,32*FieldScale,viewport);
        }

        private void AnimateFountains()
        {
            for(int i=0;i<fountains.Length;i++)
            {
                var feet=(new Vector2((i==0?59:69)*12+6,22*12)-fieldOrigin)*FieldScale;
                fountains[i].rectTransform.anchoredPosition=ui.SnapToScreenPixel(
                    new Vector2(feet.x-16*FieldScale,-feet.y+27*FieldScale));
                fountains[i].sprite=kilnFrames[4,((int)(Time.unscaledTime*11)+i*3)%8];
            }
        }

        private Image KilnImage(string name, float size)
        {
            var image=ui.Box(0,0,size,size,Color.white);
            image.name=name;
            image.rectTransform.pivot=Vector2.one*.5f;
            return image;
        }

        private void AddArenaPot(Vector2 feet)
        {
            ui.Glow(feet.x-27,-feet.y-5,72,14,new Color(.14f,.10f,.19f,.8f));
            var pot=new ArenaPot {Feet=feet, Body=KilnImage("Glazed waystone urn",73)};
            pot.Body.sprite=kilnFrames[0,0];
            pot.Body.rectTransform.anchoredPosition=feet+Vector2.up*29;
            for(int i=0;i<pot.Chips.Length;i++)
            {
                var chip=KilnImage("Glazed shard",i%3==0?34:24);
                chip.sprite=kilnFrames[0,3+i%4];
                chip.enabled=false;
                pot.Chips[i]=chip;
            }
            pot.Flash=KilnImage("Glaze impact",100);
            pot.Flash.enabled=false;
            arenaPots.Add(pot);
        }

        private void BeginSpellFlight(SkillDefinition skill)
        {
            travellingSpell=false;
            if(skill?.Type!=DamageType.Magic || windupPose!=MotionPose.Skill || lastActor is not PartyMember || facingTarget==null ||
                lastActor==facingTarget || !figures.TryGetValue(facingTarget,out var target)) return;
            var actor=figures[lastActor];
            float direction=Mathf.Sign(target.Home.x-actor.Home.x);
            castOrigin=actor.Home+new Vector2(actor.Frame.sizeDelta.x*(direction<0?.27f:.73f),-actor.Frame.sizeDelta.y*.62f);
            castDestination=target.Home+new Vector2(target.Frame.sizeDelta.x*.5f,-target.Frame.sizeDelta.y*.61f);
            spellFlight.rectTransform.localScale=new Vector3(direction,1,1);
            spellFlight.color=facingTarget is PartyMember ? GlasswakeView.Mint : skill.status switch
            {
                "Burn" => new Color(1,.67f,.39f),
                "Poison" => new Color(.75f,1,.52f),
                "Chill" or "Frozen" => new Color(.76f,.89f,1),
                _ => Color.white
            };
            travellingSpell=true;
        }

        private void StrikeScenery()
        {
            if(lastTarget==null || actionImpact.Damage<=0 || !figures.TryGetValue(lastTarget,out var target)) return;
            var feet=target.Home+new Vector2(target.Frame.sizeDelta.x*.5f,-target.Frame.sizeDelta.y);
            foreach(var pot in arenaPots)
            {
                if(pot.Damage==2 || Vector2.Distance(pot.Feet,feet)>(actionImpact.Pose==MotionPose.Skill?210:108))continue;
                pot.Damage=actionImpact.Pose==MotionPose.Skill?2:pot.Damage+1;
                pot.Body.sprite=kilnFrames[0,pot.Damage];
                pot.BrokenAt=Time.unscaledTime;
            }
        }

        private void AnimateKiln(float progress)
        {
            for(int i=0;i<standards.Length;i++)
                standards[i].sprite=kilnFrames[3,((int)(Time.unscaledTime*8)+3*i)%8];
            bool flying=travellingSpell && !impactPresented && progress<ContactBeat;
            spellFlight.enabled=spellShadow.enabled=flying;
            if(flying)
            {
                float t=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.035f,ContactBeat,progress));
                var line=Vector2.Lerp(castOrigin,castDestination,t);
                float arc=4*t*(1-t)*Mathf.Min(88,Mathf.Abs(castDestination.x-castOrigin.x)*.16f);
                spellFlight.rectTransform.anchoredPosition=ui.SnapToScreenPixel(line+Vector2.up*arc);
                spellFlight.sprite=kilnFrames[1,Mathf.Min(7,(int)(t*8))];
                spellShadow.rectTransform.anchoredPosition=ui.SnapToScreenPixel(line+Vector2.down*39);
            }
            foreach(var pot in arenaPots)
            {
                if(pot.Damage==0)continue;
                float age=Time.unscaledTime-pot.BrokenAt;
                pot.Flash.enabled=age<.21f;
                if(pot.Flash.enabled)
                {
                    pot.Flash.sprite=kilnFrames[2,Mathf.Min(7,(int)(age*38))];
                    pot.Flash.rectTransform.anchoredPosition=pot.Feet+Vector2.up*24;
                }
                if(pot.Damage!=2 || pot.Settled)continue;
                pot.Settled=age>=.80f;
                for(int i=0;i<pot.Chips.Length;i++)
                {
                    float duration=.34f+.041f*i;
                    float t=Mathf.Clamp01(age/duration);
                    float bounce=Mathf.Clamp01((age-duration)/.23f);
                    float lift=(1-t)*20 + 4*t*(1-t)*(33+i*6)+4*bounce*(1-bounce)*(9+i);
                    float distance=(i%2==0?-1:1)*(22+i*7)*(t+bounce*.22f);
                    var chip=pot.Chips[i];
                    chip.enabled=true;
                    chip.rectTransform.anchoredPosition=ui.SnapToScreenPixel(pot.Feet+new Vector2(distance,lift+(i%3-1)*4));
                    chip.rectTransform.localRotation=Quaternion.Euler(0,0,(i%2==0?-1:1)*45*Mathf.Round((t+bounce*.4f)*(2+i%3)));
                }
            }
        }
    }
}
