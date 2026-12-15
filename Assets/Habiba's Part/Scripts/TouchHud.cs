using UnityEngine;
using UnityEngine.UI;

// Display only. ActTouch hit-tests the same pixel coordinates, without intercepting puzzle UI.
internal sealed class TouchHud
{
    readonly Canvas canvas;
    readonly Texture2D texture;
    readonly Sprite disc;
    readonly Image basePad, thumb;
    readonly Image[] buttons = new Image[5];
    readonly Text[] captions = new Text[5];
    readonly Text escapeText;
    readonly Font font;
    static readonly Color Ink = new Color(.085f,.055f,.035f,.65f);
    static readonly Color Gold = new Color(1,.76f,.36f,.93f);
    static readonly Color Pressed = new Color(.68f,.34f,.09f,.95f);

    public TouchHud()
    {
        canvas = new GameObject("Mobile Controls", typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 80;
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        const int size = 128;
        texture = new Texture2D(size,size,TextureFormat.RGBA32,false);
        texture.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color32[size*size];
        for (int y=0;y<size;y++)
        for (int x=0;x<size;x++)
        {
            var d = new Vector2(x-63.5f,y-63.5f).magnitude;
            pixels[y*size+x] = new Color(1,1,1,Mathf.Clamp01(63.5f-d));
        }
        texture.SetPixels32(pixels);
        texture.Apply(false,true);
        disc = Sprite.Create(texture,new Rect(0,0,size,size),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        basePad = Ring("Move");
        thumb = Disk("Stick",canvas.transform,Gold);
        string[] names = { "Hit","Jump","Take","Use","Crouch" };
        for (int i=0;i<names.Length;i++)
        {
            buttons[i] = Ring(names[i]);
            captions[i] = Caption(buttons[i].transform, names[i]);
        }
        escapeText = Caption(canvas.transform,"Tap to escape");
        escapeText.rectTransform.anchorMin = escapeText.rectTransform.anchorMax = new Vector2(.5f,.7f);
    }

    Image Disk(string name, Transform parent, Color color)
    {
        var image = new GameObject(name,typeof(RectTransform),typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent,false);
        image.sprite = disc;
        image.color = color;
        image.raycastTarget = false;
        image.rectTransform.anchorMin = image.rectTransform.anchorMax = Vector2.zero;
        return image;
    }

    Image Ring(string name)
    {
        var rim = Disk(name,canvas.transform,Gold);
        var fill = Disk("Face",rim.transform,Ink);
        var rect = fill.rectTransform;
        rect.anchorMin = Vector2.one*.023f;
        rect.anchorMax = Vector2.one*.977f;
        rect.sizeDelta = rect.anchoredPosition = Vector2.zero;
        // The rim is translucent so the level remains visible behind the controls.
        rim.color = new Color(1,.78f,.41f,.48f);
        return fill;
    }

    Text Caption(Transform parent,string value)
    {
        var txt = new GameObject("Label",typeof(RectTransform),typeof(Text)).GetComponent<Text>();
        txt.transform.SetParent(parent,false);
        txt.rectTransform.anchorMin = Vector2.zero;
        txt.rectTransform.anchorMax = Vector2.one;
        txt.rectTransform.sizeDelta = txt.rectTransform.anchoredPosition = Vector2.zero;
        txt.raycastTarget = false;
        txt.font = font;
        txt.fontStyle = FontStyle.Bold;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = new Color(1,.96f,.84f);
        txt.text = value;
        txt.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(1,-1);
        return txt;
    }

    static void Place(RectTransform rect,Vector2 position,float diameter)
    {
        rect.anchoredPosition = position;
        rect.sizeDelta = Vector2.one*diameter;
    }

    public void Draw(float u,Vector2 center,Vector2 move,Vector2[] centers,float[] radii,
                     int[] fingers,int free,PlayerMovement player,SicklePickup pickup,PlayerQuicksand escape)
    {
        canvas.enabled = true;
        basePad.transform.parent.gameObject.SetActive(!escape);
        thumb.gameObject.SetActive(!escape);
        escapeText.gameObject.SetActive(escape != null);
        if (escape)
        {
            escapeText.rectTransform.sizeDelta = new Vector2(6*u,u);
            escapeText.fontSize = Mathf.RoundToInt(.34f*u);
            escapeText.text = escape.EscapeLabel;
        }
        else
        {
            Place((RectTransform)basePad.transform.parent,center,2.05f*u);
            Place(thumb.rectTransform,center+move*(.65f*u),.73f*u);
            basePad.color = player.IsSprinting ? Pressed : Ink;
        }
        bool held = pickup && pickup.Held;
        captions[2].text = (pickup && pickup.Carrying) || held ? "Drop" : "Take";
        captions[4].text = player.IsCrouching ? "Stand" : "Crouch";
        for (int i=0;i<buttons.Length;i++)
        {
            var rim = (RectTransform)buttons[i].transform.parent;
            rim.gameObject.SetActive(!escape);
            if (escape) continue;
            Place(rim,centers[i],2*radii[i]*u);
            bool ready = i==0 ? held : i!=2 || (pickup && pickup.Carrying) || held || (pickup && pickup.CanTake);
            buttons[i].color = fingers[i]!=free ? Pressed : Ink;
            captions[i].color = ready ? Color.white : new Color(1,1,1,.52f);
            captions[i].fontSize = Mathf.RoundToInt((i==0 ? .32f : i==4 ? .215f : .26f)*u);
        }
    }

    public void Hide() { if (canvas) canvas.enabled = false; }
    public void Dispose()
    {
        if (canvas) Object.Destroy(canvas.gameObject);
        Object.Destroy(disc);
        Object.Destroy(texture);
    }
}

