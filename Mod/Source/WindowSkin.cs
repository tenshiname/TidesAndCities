using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        // Native controls persist between updates. Drawing a page only rebinds pooled
        // widgets on simulation ticks or user input. No screen-space IMGUI pass.
        sealed class Widget
        {
            public RectTransform Rect;
            public Image Face;
            public Text Caption;
            public Button Press;
            public RawImage Art;
            public string Action;
            public TidesHint Tip;
        }
        readonly List<Widget>[] pool={new List<Widget>(),new List<Widget>(),new List<Widget>(),new List<Widget>()};
        readonly int[] used=new int[4];
        int order;
        string pending;
        RectTransform desk;
        Font uiFont;
        Sprite inset,raised;
        static readonly Color Sea=new Color(.214f,.225f,.186f),Mint=new Color(.49f,.96f,.82f),Gold=new Color(1,.815f,.388f);
        static readonly Color Paper=new Color(1,.968f,.88f),Muted=new Color(.80f,.818f,.73f),
            Active=new Color(.34f,.398f,.41f),Slate=new Color(.28f,.295f,.245f),
            Teal=new Color(.155f,.375f,.325f),Ink=new Color(.165f,.169f,.137f);
        static RectTransform Child(Transform parent,string id)
        {
            var t=(RectTransform)new GameObject(id,typeof(RectTransform)).transform;
            t.SetParent(parent,false);t.gameObject.layer=parent.gameObject.layer;return t;
        }
        static Sprite Trim(bool up)
        {
            var a=new Texture2D(16,16,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            for(int j=0;j<16;j++)for(int i=0;i<16;i++)
            {
                int x=Math.Min(i,15-i),y=Math.Min(j,15-j),d=Math.Min(x,y);
                bool top=j>12||i<3&&j>2;
                float f=d<2||x+y<4?.34f:d<4?(up==top?1f:.49f):.78f;
                a.SetPixel(i,j,new Color(f,f,f,x+y<2?0:1));
            }
            a.Apply(false,true);
            return Sprite.Create(a,new Rect(0,0,16,16),Vector2.one*.5f,1,0,SpriteMeshType.FullRect,new Vector4(6,6,6,6));
        }
        static void Style(Button b,Image face)
        {
            b.targetGraphic=face;
            var c=b.colors;c.highlightedColor=new Color(1.27f,1.27f,1.23f);c.pressedColor=new Color(.72f,.78f,.86f);c.fadeDuration=.06f;
            b.colors=c;
        }
        Widget Item(int kind,Rect area)
        {
            int n=used[kind]++;
            var list=pool[kind];
            if(n==list.Count)
            {
                var item=new Widget{Rect=Child(desk,"Tides")};
                var go=item.Rect.gameObject;
                item.Rect.anchorMin=item.Rect.anchorMax=item.Rect.pivot=new Vector2(0,1);
                if(kind==1)
                {
                    var t=item.Caption=go.AddComponent<Text>();
                    t.raycastTarget=false;t.supportRichText=false;t.font=uiFont;
                    t.resizeTextForBestFit=true;t.resizeTextMinSize=10;
                }
                else if(kind==2){item.Art=go.AddComponent<RawImage>();item.Art.raycastTarget=false;}
                else
                {
                    var img=item.Face=go.AddComponent<Image>();img.raycastTarget=kind==3;
                    if(kind==3)
                    {
                        item.Tip=go.AddComponent<TidesHint>();item.Tip.Host=this;
                        var button=item.Press=go.AddComponent<Button>();Style(button,img);
                        button.onClick.AddListener(()=>{if(item.Action!=null)pending=item.Action;});
                    }
                }
                list.Add(item);
            }
            var w=list[n];var rect=w.Rect;
            if(!rect.gameObject.activeSelf)rect.gameObject.SetActive(true);
            if(rect.GetSiblingIndex()!=order)rect.SetSiblingIndex(order);
            order++;
            rect.anchoredPosition=new Vector2(area.x,-area.y-pageOffset);rect.sizeDelta=area.size;
            return w;
        }
        void EndDraw()
        {
            for(int k=0;k<pool.Length;k++)
                for(int i=used[k];i<pool[k].Count;i++)if(pool[k][i].Rect.gameObject.activeSelf)pool[k][i].Rect.gameObject.SetActive(false);
        }
        void Block(Rect area,Color color)
        {
            if(area.width<=0||area.height<=0)return;
            var img=Item(0,area).Face;
            bool edge=area.height>=45&&area.width>=80&&(color==Sea||color==Slate||color==Ink);
            img.sprite=edge?inset:null;img.type=edge?Image.Type.Sliced:Image.Type.Simple;
            img.color=edge?new Color(color.r*1.22f,color.g*1.22f,color.b*1.22f):color;
        }
        void Picture(Rect area,Texture2D source){Item(2,area).Art.texture=source;}
        Sprite Badge(int id)
        {
            if(id==14)return medals[10];
            if(id==13)return medals[12];
            return medals[id>=0&&id<medals.Length?id:0];
        }
        void Emblem(float x,float y,float size,int id){
            var icon=Badge(id);
            if(icon!=null)Picture(new Rect(x,y,size,size),icon.texture);
        }
        void PrintAt(float x,float y,float width,float height,string text,Color color,int size=14,bool center=false)
        {
            var t=Item(1,new Rect(x,y,width,height)).Caption;
            t.color=color;t.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
            t.fontSize=t.resizeTextMaxSize=size+2;t.horizontalOverflow=HorizontalWrapMode.Wrap;
            t.text=text??"";
        }
        bool Chip(float x,float y,float w,float h,string text,Color bg,Color fg,string key=null)
        {
            var slot=Item(3,new Rect(x,y,w,h));var img=slot.Face;
            img.sprite=raised;img.type=Image.Type.Sliced;img.color=new Color(bg.r*1.27f,bg.g*1.27f,bg.b*1.27f);
            slot.Action=key??(x+":"+y+":"+text);
            slot.Tip.Message=Hint(key,text);
            slot.Rect.name="Tides/"+text;
            if(text=="◀"||text=="▶")
            {
                float side=text=="◀"?1:-1;
                for(int j=0;j<4;j++)Block(new Rect(x+w/2+side*(j*3-4)-1,y+h/2-2-j*2,3,4+j*4),fg);
            }
            else if(text.Length!=0)PrintAt(x+5,y+1,w-10,h-2,text,fg,14,true);
            if(pending!=slot.Action)return false;
            pending=null;return true;
        }
    }
}
