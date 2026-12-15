using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

// Only attached to the integrated Act One scene.
public sealed class StatueQuest : MonoBehaviour
{
    [SerializeField] StatuePanelOpener[] statues;
    [SerializeField] GameObject[] relics;
    [SerializeField] GameObject[] models;
    [SerializeField] PyramidEntranceController entrance;
    [SerializeField] SequencePuzzle sequence;
    [SerializeField] Font font;
    [SerializeField] Canvas canvas;

    static readonly string[] guardians = { "Ma'at", "Anubis", "Osiris" };
    static readonly string[] clues = {
        "Which sign weighs a heart against truth?",
        "Which animal guards the dead?",
        "Which pillar stands for stability and rebirth?"
    };
    static readonly string[][] keys = {
        new [] { "heart", "feather", "sun" },
        new [] { "anubis", "canopicjar", "scarab" },
        new [] { "lotus", "ankh", "djedpillar" }
    };
    static readonly string[][] choices = {
        new [] { "Heart", "Feather", "Sun Disk" },
        new [] { "Jackal", "Canopic Jar", "Scarab" },
        new [] { "Lotus", "Ankh", "Djed Pillar" }
    };
    readonly bool[] held = new bool[3];
    readonly Text[] headings = new Text[3];
    PuzzleManager manager;
    PuzzleProgress progress;
    PlayerMovement player;
    Text status;
    RectTransform sight;
    string message;
    float until;
    int answered, collected, placed;
    bool solved, opened;
    BoxCollider door;
    int lastUse = -1;

    void Start()
    {
        manager = GetComponent<PuzzleManager>();
        progress = GetComponent<PuzzleProgress>();
        player = FindFirstObjectByType<PlayerMovement>();
        door = entrance.GetComponent<BoxCollider>();
        manager.onPuzzleSolved.AddListener(() => solved = true);
        manager.onAttemptFailed.AddListener(() => { answered = 0; Notify("Try again starting with Ma'at."); });
        sequence.onSequenceSolved.AddListener(() => { opened = true; Notify("The pyramid is open."); });
        var bar = new GameObject("Relic objective", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        bar.transform.SetParent(canvas.transform, false);
        bar.color = new Color(.065f,.04f,.025f,.86f);
        bar.raycastTarget = false;
        Layout(bar.rectTransform, 0, -32, 690, 46);
        bar.rectTransform.anchorMin = bar.rectTransform.anchorMax = new Vector2(.5f,1);
        status = Label(bar.transform, "", 0, 0, 660, 42, 18);
        var dot = new GameObject("Aim", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        sight = dot.rectTransform;
        sight.SetParent(canvas.transform,false);
        Layout(sight,0,0,4,4);
        dot.raycastTarget = false;
        dot.color = new Color(1,.9f,.68f);
        dot.gameObject.AddComponent<Outline>().effectDistance = new Vector2(1,-1);
        for (int i = 0; i < 3; i++)
        {
            int index = i;
            statues[i].CanOpen = () => Allow(index);
            ConfigurePanel(i);
            PrepareRelic(i);
        }
        Bind(door.gameObject, Place);
    }

    static void Bind(GameObject target, UnityAction action)
    {
        var point = target.AddComponent<Interactable>();
        point.onInteract = new UnityEvent();
        point.onInteract.AddListener(action);
    }

    static void Layout(RectTransform rect, float x, float y, float width, float height)
    {
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f,.5f);
        rect.anchoredPosition3D = new Vector3(x,y,0);
        rect.sizeDelta = new Vector2(width,height);
    }

    Text Label(Transform parent, string value, float x, float y, float w, float h, int size)
    {
        var label = new GameObject("Label", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        label.transform.SetParent(parent,false);
        Layout(label.rectTransform,x,y,w,h);
        label.font = font;
        label.fontSize = size;
        label.text = value;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = new Color(1,.88f,.62f);
        label.raycastTarget = false;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 12;
        label.resizeTextMaxSize = size;
        var shadow = label.gameObject.AddComponent<Shadow>();
        shadow.effectColor = Color.black;
        shadow.effectDistance = new Vector2(1,-2);
        return label;
    }

    void ConfigurePanel(int i)
    {
        var panel = statues[i].Panel;
        panel.SetActive(false);
        Layout((RectTransform)panel.transform,0,0,756,480);
        foreach (var text in panel.GetComponentsInChildren<Text>(true)) text.gameObject.SetActive(false);
        var backing = new GameObject("Backdrop", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        backing.transform.SetParent(panel.transform,false);
        backing.transform.SetAsFirstSibling();
        Layout(backing.rectTransform,0,0,620,350);
        backing.color = new Color(.07f,.04f,.02f,.93f);
        headings[i] = Label(panel.transform, guardians[i],0,130,560,44,30);
        Label(panel.transform,clues[i],0,80,590,48,21);
        for (int n=0; n<3; n++)
        {
            int option = n;
            int x = (n-1)*185;
            ConfigureButton(panel,keys[i][n],x,-5,100,100,() => Choose(i,option));
            Label(panel.transform,choices[i][n],x,-78,176,40,19);
        }
        var back = ConfigureButton(panel,"returnButton",0,-130,152,42,statues[i].ClosePanel);
        back.image.color = new Color(.47f,.27f,.1f);
        Label(back.transform,"Back",0,0,140,40,18);
    }

    static Button ConfigureButton(GameObject panel,string key,int x,int y,int w,int h,UnityAction click)
    {
        var button = panel.transform.Find(key).GetComponent<Button>();
        button.gameObject.SetActive(true);
        Layout((RectTransform)button.transform,x,y,w,h);
        button.enabled = button.interactable = true;
        button.image.enabled = button.image.raycastTarget = true;
        button.image.preserveAspect = true;
        button.transform.SetAsLastSibling();
        // Replace inherited close-only calls and stale prefab targets.
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(click);
        return button;
    }

    bool Allow(int index)
    {
        if (solved) return false;
        if (index != answered) { Notify("Visit " + guardians[answered] + " next."); return false; }
        headings[index].text = guardians[index];
        return true;
    }

    void Choose(int index,int option)
    {
        if (solved || index != answered) return;
        string symbol = choices[index][option].Replace(" ","");
        if (!manager.Matches(index,symbol))
        {
            headings[index].text = "Try again   /   " + guardians[index];
            return;
        }
        statues[index].ClosePanel();
        answered++;
        until = 0;
        manager.SelectSymbol(index,symbol);
    }

    void PrepareRelic(int i)
    {
        var root = relics[i];
        foreach (Transform child in root.transform) child.gameObject.SetActive(false);
        root.SetActive(true);
        var model = Instantiate(models[i],root.transform,false);
        model.SetActive(true);
        model.transform.localPosition = Vector3.zero;
        foreach (var c in model.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        var parts = model.GetComponentsInChildren<Renderer>();
        var bounds = parts[0].bounds;
        foreach (var r in parts) bounds.Encapsulate(r.bounds);
        float scale = .8f / Mathf.Max(.001f,bounds.size.x,bounds.size.y,bounds.size.z);
        model.transform.localScale *= scale;
        model.transform.position -= (bounds.center-root.transform.position)*scale;
        root.AddComponent<BoxCollider>().size = Vector3.one * 1.02f;
        Bind(root,() => Collect(i));
        root.SetActive(false);
    }

    void Collect(int i)
    {
        if (!solved || held[i]) return;
        held[i] = true;
        collected++;
        relics[i].SetActive(false);
        until = 0;
    }

    void Place()
    {
        if (opened || lastUse == Time.frameCount) return;
        lastUse = Time.frameCount;
        if (collected < 3) { Notify("The seal requires all three relics."); return; }
        var order = progress.GetDiscoveredSequence();
        if (order == null) { Notify("Wait for the guardians to rise."); return; }
        var relic = relics[placed];
        var front = Vector3.ProjectOnPlane(player.transform.position-door.bounds.center,Vector3.up).normalized;
        var across = Vector3.Cross(Vector3.up,front);
        var center = door.bounds.center;
        Vector3 surface = door.ClosestPoint(center + front*5f);
        relic.transform.position = surface + front*.48f + across*((placed-1)*.94f);
        relic.transform.SetParent(door.transform,true);
        relic.GetComponent<BoxCollider>().enabled = false;
        relic.SetActive(true);
        sequence.SelectSequenceSymbol(order[placed++]);
        if (!opened) until = 0;
    }

    void Notify(string value) { message = value; until = Time.time + 2.5f; }

    string Direction(Vector3 position)
    {
        Vector3 offset = position - player.transform.position;
        offset.y = 0;
        float angle = Vector3.SignedAngle(player.transform.forward,offset,Vector3.up);
        string side = Mathf.Abs(angle) < 12 ? "Ahead" : angle < 0 ? "Left" : "Right";
        return $"{side}  {offset.magnitude:0} m";
    }

    void LateUpdate()
    {
        if (!player) return;
        bool show = !player.PanelOpen && Time.timeScale > 0 && (!opened || Time.time < until);
        status.transform.parent.gameObject.SetActive(show);
        sight.gameObject.SetActive(show && !opened);
        if (!show) return;
        string use = Application.isMobilePlatform ? "Use" : "E";
        if (Time.time < until) status.text = message;
        else if (!solved) status.text = $"{answered+1}/3   {guardians[answered]}   /   {Direction(statues[answered].transform.position)}   /   {use} to interact";
        else if (collected < 3) status.text = $"Relics {collected}/3   /   Aim at a relic and press {use}";
        else status.text = $"Gate   /   {Direction(door.bounds.center)}   /   {use} to place   ({placed}/3)";
    }
}

